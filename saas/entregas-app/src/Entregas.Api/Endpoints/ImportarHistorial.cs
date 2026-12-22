using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using Entregas.Api.Datos;
using Microsoft.EntityFrameworkCore;
using static Entregas.Api.Respuestas;

namespace Entregas.Api.Endpoints;

/// <summary>
/// Importa la planilla que la empresa ya tiene (Excel, CSV o pegado): clientes y visitas viejas.
/// Así, el primer día, cuando llama un cliente de hace dos años aparece con su equipo y lo que se le hizo.
///
/// Las planillas reales vienen sucias, así que:
/// - las columnas se reconocen por el nombre del encabezado (con sinónimos: "cel", "domicilio", "artefacto"...);
/// - el mismo cliente escrito de varias formas se une por teléfono (últimos 8 dígitos) o por nombre sin tildes;
/// - las fechas se aceptan en cualquier formato común, y también como número de Excel;
/// - las columnas que no se reconocen no se pierden: van a la observación de la visita;
/// - si se importa dos veces la misma planilla, no se duplica nada.
///
/// Primero se llama sin confirmar (vista previa: no guarda nada) y después con confirmar=true.
/// </summary>
public static class ImportarHistorial
{
    const int MaxFilas = 20_000;
    const long MaxBytes = 5_000_000;

    enum Campo { Ignorar, Cliente, Telefono, Direccion, Barrio, Equipo, Fecha, Problema, Trabajo, Tecnico, Garantia, Notas }

    // El orden importa: "fecha garantía" es garantía (no fecha) y "nombre técnico" es técnico (no cliente).
    static readonly (Campo Campo, string[] Palabras)[] Sinonimos =
    [
        (Campo.Garantia, ["garantia", "vence garantia", "garantia hasta"]),
        (Campo.Tecnico, ["tecnico", "realizo", "realizado por", "operario", "atendio"]),
        (Campo.Telefono, ["telefono", "tel", "cel", "celular", "movil", "whatsapp", "contacto", "telefonos"]),
        (Campo.Direccion, ["direccion", "domicilio", "calle", "dir"]),
        (Campo.Barrio, ["barrio", "localidad", "ciudad", "zona", "departamento"]),
        (Campo.Fecha, ["fecha", "dia", "fecha visita", "fecha servicio", "fecha trabajo"]),
        (Campo.Equipo, ["equipo", "artefacto", "aparato", "producto", "modelo", "marca", "estufa", "cocina", "maquina"]),
        (Campo.Problema, ["problema", "falla", "pedido", "motivo", "reclamo", "consulta", "sintoma"]),
        (Campo.Trabajo, ["trabajo", "trabajo realizado", "reparacion", "servicio", "descripcion", "que se hizo", "solucion", "tarea"]),
        (Campo.Notas, ["notas", "nota", "observaciones", "observacion", "obs", "comentarios", "comentario"]),
        (Campo.Cliente, ["cliente", "nombre", "razon social", "nombre y apellido", "apellido y nombre", "nombre cliente"]),
    ];

    public static void MapImportarHistorial(this WebApplication app)
    {
        app.MapPost("/api/importar/historial", async (HttpRequest req, AppDb db, CentralDb central) =>
        {
            if (!req.HasFormContentType) return Error("Formato inválido");
            var emp = await central.Empresas.FirstAsync(x => x.Id == db.EmpresaActual);
            if (!emp.Modulos.Importar) return Error("La importación no está habilitada para esta empresa", 403);
            var form = await req.ReadFormAsync();
            var confirmar = form["confirmar"] == "true";

            List<string[]> filas;
            var archivo = form.Files["archivo"];
            if (archivo is not null)
            {
                if (archivo.Length > MaxBytes) return Error("El archivo es demasiado grande (máximo 5 MB)");
                filas = Path.GetExtension(archivo.FileName).ToLowerInvariant() switch
                {
                    ".xlsx" => LeerExcel(archivo.OpenReadStream()),
                    ".csv" or ".txt" or ".tsv" => LeerTexto(await LeerArchivoTexto(archivo)),
                    _ => throw new ValidacionException("Subí la planilla en Excel (.xlsx) o CSV. Si es .xls viejo, guardala como .xlsx"),
                };
            }
            else
            {
                var texto = form["texto"].ToString();
                if (texto.Length > MaxBytes) return Error("El texto es demasiado grande");
                filas = LeerTexto(texto);
            }

            filas = filas.Where(f => f.Any(c => !string.IsNullOrWhiteSpace(c))).ToList();
            if (filas.Count < 2) return Error("La planilla tiene que tener una fila de encabezados y al menos un cliente");
            if (filas.Count > MaxFilas + 1) return Error($"Máximo {MaxFilas} filas por importación");

            var resultado = await ProcesarAsync(db, filas, emp.Campos);
            if (confirmar) await db.SaveChangesAsync();
            return Results.Ok(resultado with { Confirmado = confirmar });
        }).RequireAuthorization("admin").DisableAntiforgery();
    }

    public record Columna(string Encabezado, string Campo);
    public record Ejemplo(string Cliente, string? Telefono, string? Direccion, string? Equipo, DateOnly? Fecha, string? Trabajo);
    public record Resultado(
        List<Columna> Columnas, int Filas, int ClientesNuevos, int ClientesExistentes, int FilasUnidas,
        int VisitasNuevas, int VisitasRepetidas, List<string> Errores, List<Ejemplo> Ejemplos, bool Confirmado = false);

    static async Task<Resultado> ProcesarAsync(AppDb db, List<string[]> filas, List<CampoExtra> propios)
    {
        var encabezados = filas[0].Select(h => h.Trim()).ToArray();
        // Una columna con el mismo nombre que un campo propio de la empresa (ej: "Monto cobrado") va a ese campo.
        var propioDe = encabezados.Select(h => propios.FirstOrDefault(c => Normalizar.Texto(c.Nombre) == Normalizar.Texto(h))).ToArray();
        var campos = encabezados.Select((h, i) => propioDe[i] is null ? Reconocer(h) : Campo.Ignorar).ToArray();
        // Una columna de cada campo, salvo equipo (marca + modelo) y notas, que se juntan.
        var vistos = new HashSet<Campo>();
        for (var i = 0; i < campos.Length; i++)
            if (campos[i] is not (Campo.Ignorar or Campo.Equipo or Campo.Notas) && !vistos.Add(campos[i]))
                campos[i] = Campo.Ignorar;
        if (!campos.Contains(Campo.Cliente))
            throw new ValidacionException("No encontré la columna del cliente. La primera fila tiene que tener los títulos (ej: Cliente, Teléfono, Dirección, Equipo, Fecha, Trabajo)");

        var columnas = encabezados.Select((h, i) => new Columna(h == "" ? $"Columna {i + 1}" : h,
            propioDe[i] is CampoExtra p ? p.Nombre
            : campos[i] == Campo.Ignorar ? (h == "" ? "Se ignora" : "Va a observaciones") : NombreCampo(campos[i]))).ToList();

        // Lo que ya está cargado, para no duplicar.
        var clientes = await db.Clientes.ToListAsync();
        var porTelefono = new Dictionary<string, Cliente>();
        var porNombre = new Dictionary<string, List<Cliente>>();
        void Indexar(Cliente c)
        {
            if (Normalizar.Telefono(c.Telefono) is string t) porTelefono.TryAdd(t, c);
            var n = Normalizar.Texto(c.Nombre);
            if (!porNombre.TryGetValue(n, out var l)) porNombre[n] = l = [];
            l.Add(c);
        }
        clientes.ForEach(Indexar);

        var existentes = clientes.Count == 0 ? [] : (await db.Entregas.Select(e => new { e.ClienteId, e.Fecha, e.TrabajoRealizado, e.Detalle }).ToListAsync())
            .Select(e => ClaveVisita(e.ClienteId, e.Fecha, e.TrabajoRealizado ?? e.Detalle)).ToHashSet();
        var tecnicos = await db.Usuarios.Where(u => u.Rol == Rol.Chofer).ToListAsync();

        var nuevos = new HashSet<Cliente>();
        var tocados = new HashSet<Cliente>();
        var visitasNuevas = 0;
        var repetidas = 0;
        var unidas = 0;
        var errores = new List<string>();
        var ejemplos = new List<Ejemplo>();
        var hoy = Reloj.Hoy;
        // Los clientes nuevos todavía no tienen Id: para detectar visitas repetidas les damos uno provisorio (negativo).
        var idProvisorio = new Dictionary<Cliente, int>(ReferenceEqualityComparer.Instance);
        int IdDe(Cliente c) => c.Id != 0 ? c.Id : idProvisorio.TryGetValue(c, out var v) ? v : idProvisorio[c] = -(idProvisorio.Count + 1);

        for (var n = 1; n < filas.Count; n++)
        {
            var fila = filas[n];
            string? Valor(Campo c) => Unir(Enumerable.Range(0, campos.Length).Where(i => campos[i] == c).Select(i => i < fila.Length ? fila[i] : ""), c == Campo.Notas ? " · " : " ");
            var linea = n + 1;

            var nombre = Recortar(Valor(Campo.Cliente), Validar.Nombre);
            if (nombre is null) { errores.Add($"Fila {linea}: sin nombre de cliente"); continue; }

            var telefonoCrudo = Recortar(Valor(Campo.Telefono), 30);
            var tel = Normalizar.Telefono(telefonoCrudo);
            var direccion = Unir([Valor(Campo.Direccion), Valor(Campo.Barrio)], ", ");

            // 1) mismo teléfono  2) mismo nombre (si no tiene otro teléfono distinto)  3) cliente nuevo
            Cliente? cliente = tel is not null ? porTelefono.GetValueOrDefault(tel) : null;
            cliente ??= porNombre.GetValueOrDefault(Normalizar.Texto(nombre))?
                .FirstOrDefault(c => tel is null || Normalizar.Telefono(c.Telefono) is null || Normalizar.Telefono(c.Telefono) == tel);

            if (cliente is null)
            {
                cliente = new Cliente { Nombre = nombre, Direccion = Recortar(direccion, Validar.Direccion) ?? "", Telefono = tel is null ? null : telefonoCrudo };
                db.Clientes.Add(cliente);
                nuevos.Add(cliente);
                if (tel is null && telefonoCrudo is not null) cliente.Notas = $"Teléfono en la planilla: {telefonoCrudo}";
                Indexar(cliente);
            }
            else
            {
                if (nuevos.Contains(cliente) || tocados.Contains(cliente)) unidas++;
                tocados.Add(cliente);
                // Completa lo que le faltaba, sin pisar lo que ya tenía.
                if (string.IsNullOrEmpty(cliente.Direccion) && direccion is not null) cliente.Direccion = Recortar(direccion, Validar.Direccion)!;
                if (cliente.Telefono is null && tel is not null)
                {
                    cliente.Telefono = telefonoCrudo;
                    porTelefono.TryAdd(tel, cliente);
                }
            }

            // La visita: solo si la fila dice qué se hizo, qué problema había o qué equipo.
            var equipo = Recortar(Valor(Campo.Equipo), Validar.Equipo);
            var trabajo = Recortar(Valor(Campo.Trabajo), Validar.Trabajo);
            var problema = Recortar(Valor(Campo.Problema), Validar.Detalle);
            var fechaTxt = Valor(Campo.Fecha);
            var fecha = ParsearFecha(fechaTxt);
            if (ejemplos.Count < 5) ejemplos.Add(new Ejemplo(nombre, telefonoCrudo, direccion, equipo, fecha, trabajo));
            if (trabajo is null && problema is null && equipo is null && fechaTxt is null) continue;

            if (fecha is null)
            {
                errores.Add($"Fila {linea} ({nombre}): " + (fechaTxt is null ? "sin fecha, se cargó el cliente pero no la visita" : $"no entiendo la fecha \"{fechaTxt}\", se cargó el cliente pero no la visita"));
                continue;
            }
            if (fecha < new DateOnly(1990, 1, 1) || fecha > hoy.AddDays(1))
            {
                errores.Add($"Fila {linea} ({nombre}): la fecha {fecha:dd/MM/yyyy} no parece correcta, se cargó el cliente pero no la visita");
                continue;
            }

            var detalle = problema ?? "Registrado en la planilla";
            var clave = ClaveVisita(IdDe(cliente), fecha.Value, trabajo ?? detalle);
            if (!existentes.Add(clave)) { repetidas++; continue; }

            var tecnicoTxt = Valor(Campo.Tecnico);
            var tecnico = tecnicoTxt is null ? null : tecnicos.FirstOrDefault(u =>
                Normalizar.Texto(u.Nombre) == Normalizar.Texto(tecnicoTxt) ||
                Normalizar.Texto(u.Nombre).Split(' ')[0] == Normalizar.Texto(tecnicoTxt));

            // Columnas que no se reconocieron + notas + técnico que no está en el sistema → observación.
            var extras = Enumerable.Range(0, campos.Length)
                .Where(i => campos[i] == Campo.Ignorar && propioDe[i] is null && encabezados[i] != "" && i < fila.Length && !string.IsNullOrWhiteSpace(fila[i]))
                .Select(i => $"{encabezados[i]}: {fila[i].Trim()}");
            var observacion = Unir([Valor(Campo.Notas), tecnico is null && tecnicoTxt is not null ? $"Técnico: {tecnicoTxt}" : null, .. extras], " · ");

            var e = new Entrega
            {
                Fecha = fecha.Value,
                Orden = 0,
                Cliente = cliente,
                ChoferId = tecnico?.Id,
                Detalle = detalle,
                Equipo = equipo,
                TrabajoRealizado = trabajo,
                Observacion = Recortar(observacion, Validar.Observacion),
                GarantiaHasta = ParsearGarantia(Valor(Campo.Garantia), fecha.Value),
                Estado = EstadoEntrega.Entregado,
                Historica = true,
                Extras = Enumerable.Range(0, campos.Length)
                    .Where(i => propioDe[i] is not null && i < fila.Length && !string.IsNullOrWhiteSpace(fila[i]))
                    .GroupBy(i => propioDe[i]!.Clave)
                    .ToDictionary(x => x.Key, x => Recortar(fila[x.First()], Configuracion.LargoValor)!),
            };
            db.Entregas.Add(e);
            db.Registrar(e, Acciones.Historial, $"Fila {linea}");
            visitasNuevas++;
        }

        return new Resultado(columnas, filas.Count - 1, nuevos.Count, tocados.Count(c => !nuevos.Contains(c)), unidas,
            visitasNuevas, repetidas, errores.Take(100).ToList(), ejemplos);
    }

    static string ClaveVisita(int clienteId, DateOnly fecha, string? texto) => $"{clienteId}|{fecha.DayNumber}|{Normalizar.Texto(texto)}";

    static Campo Reconocer(string encabezado)
    {
        var h = Normalizar.Texto(encabezado);
        if (h == "") return Campo.Ignorar;
        foreach (var (campo, palabras) in Sinonimos)
            if (palabras.Contains(h)) return campo;
        var palabrasH = h.Split(' ');
        foreach (var (campo, palabras) in Sinonimos)
            if (palabras.Any(p => !p.Contains(' ') && palabrasH.Contains(p))) return campo;
        return Campo.Ignorar;
    }

    static string NombreCampo(Campo c) => c switch
    {
        Campo.Cliente => "Cliente",
        Campo.Telefono => "Teléfono",
        Campo.Direccion => "Dirección",
        Campo.Barrio => "Barrio (se suma a la dirección)",
        Campo.Equipo => "Equipo",
        Campo.Fecha => "Fecha de la visita",
        Campo.Problema => "Problema / pedido",
        Campo.Trabajo => "Trabajo realizado",
        Campo.Tecnico => "Técnico",
        Campo.Garantia => "Garantía",
        Campo.Notas => "Observaciones",
        _ => "",
    };

    static string? Unir(IEnumerable<string?> partes, string sep)
    {
        var s = string.Join(sep, partes.Select(p => p?.Trim()).Where(p => !string.IsNullOrEmpty(p)));
        return s.Length == 0 ? null : s;
    }

    static string? Recortar(string? s, int max)
    {
        s = s?.Trim();
        if (string.IsNullOrEmpty(s)) return null;
        return s.Length <= max ? s : s[..(max - 1)] + "…";
    }

    static readonly string[] Formatos =
    [
        "d/M/yyyy", "d/M/yy", "d-M-yyyy", "d-M-yy", "d.M.yyyy", "yyyy-M-d", "yyyy/M/d",
        "d/M/yyyy H:mm", "d/M/yyyy H:mm:ss", "yyyy-M-d H:mm:ss", "yyyy-M-dTH:mm:ss",
    ];

    public static DateOnly? ParsearFecha(string? s)
    {
        s = s?.Trim();
        if (string.IsNullOrEmpty(s)) return null;
        if (DateTime.TryParseExact(s, Formatos, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)) return DateOnly.FromDateTime(d);
        // Excel a veces manda la fecha como número de serie (días desde 1899-12-30).
        if (double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var serie) && serie is > 20_000 and < 80_000)
            return DateOnly.FromDateTime(DateTime.FromOADate(serie));
        return null;
    }

    /// <summary>"12/05/2025" → esa fecha. "6", "6 meses", "1 año" → meses desde la visita. "No", "" → sin garantía.</summary>
    static DateOnly? ParsearGarantia(string? s, DateOnly fecha)
    {
        if (ParsearFecha(s) is DateOnly d) return d;
        var t = Normalizar.Texto(s);
        var num = new string(t.TakeWhile(char.IsDigit).ToArray());
        if (!int.TryParse(num, out var n) || n is <= 0 or > 60) return null;
        return t.Contains("ano") ? fecha.AddYears(n) : fecha.AddMonths(n);
    }

    static List<string[]> LeerExcel(Stream s)
    {
        try
        {
            using var libro = new XLWorkbook(s);
            var hoja = libro.Worksheets.First();
            var rango = hoja.RangeUsed();
            if (rango is null) return [];
            var cols = rango.ColumnCount();
            return rango.Rows().Take(MaxFilas + 2).Select(r => Enumerable.Range(1, cols).Select(c => TextoCelda(r.Cell(c))).ToArray()).ToList();
        }
        catch (Exception ex) when (ex is not ValidacionException)
        {
            throw new ValidacionException("No pude leer el Excel. Probá guardarlo de nuevo como .xlsx o copiá y pegá las filas");
        }
    }

    static string TextoCelda(IXLCell c)
    {
        if (c.DataType == XLDataType.DateTime) return c.GetDateTime().ToString("yyyy-MM-dd");
        if (c.DataType == XLDataType.Number)
        {
            var n = c.GetDouble();
            // Teléfono guardado como número: 99123456 → "99123456" (sin ".0" ni notación científica).
            return n == Math.Floor(n) ? ((long)n).ToString(CultureInfo.InvariantCulture) : n.ToString(CultureInfo.InvariantCulture);
        }
        return c.GetFormattedString();
    }

    static async Task<string> LeerArchivoTexto(IFormFile f)
    {
        using var ms = new MemoryStream();
        await f.CopyToAsync(ms);
        var bytes = ms.ToArray();
        // UTF-8 si es válido; si no, Windows-1252/Latin-1 (lo que guarda el Excel en español por defecto).
        try { return new UTF8Encoding(false, true).GetString(bytes).TrimStart('\uFEFF'); }
        catch (DecoderFallbackException) { return Encoding.Latin1.GetString(bytes); }
    }

    /// <summary>CSV con comillas ("Pérez, Juan"), separado por tab, punto y coma o coma (lo que tenga la primera línea).</summary>
    public static List<string[]> LeerTexto(string texto)
    {
        texto = texto.Replace("\r\n", "\n").Replace('\r', '\n');
        var primera = texto.Split('\n').FirstOrDefault(l => l.Trim().Length > 0) ?? "";
        var sep = primera.Contains('\t') ? '\t' : primera.Count(c => c == ';') >= primera.Count(c => c == ',') && primera.Contains(';') ? ';' : ',';

        var filas = new List<string[]>();
        var fila = new List<string>();
        var celda = new StringBuilder();
        var comillas = false;
        for (var i = 0; i < texto.Length; i++)
        {
            var c = texto[i];
            if (comillas)
            {
                if (c == '"' && i + 1 < texto.Length && texto[i + 1] == '"') { celda.Append('"'); i++; }
                else if (c == '"') comillas = false;
                else celda.Append(c);
            }
            else if (c == '"' && celda.Length == 0) comillas = true;
            else if (c == sep) { fila.Add(celda.ToString()); celda.Clear(); }
            else if (c == '\n')
            {
                fila.Add(celda.ToString()); celda.Clear();
                filas.Add([.. fila]); fila.Clear();
                if (filas.Count > MaxFilas + 1) break;
            }
            else celda.Append(c);
        }
        if (celda.Length > 0 || fila.Count > 0) { fila.Add(celda.ToString()); filas.Add([.. fila]); }
        return filas;
    }
}
