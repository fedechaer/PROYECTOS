using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Entregas.Api.Datos;
using Microsoft.EntityFrameworkCore;
using static Entregas.Api.Respuestas;

namespace Entregas.Api.Endpoints;

/// <summary>
/// Prospectos (gestión de la venta): las empresas a las que se les escribió, en qué estado está cada una y los
/// seguimientos. La app NO manda correos: arma el mail en tu Gmail para que lo revises y lo mandes vos, y después
/// lo marcás como enviado. Se importa y exporta con el mismo formato que saas/ventas/prospectos.csv.
/// </summary>
public static partial class ProspectosEndpoints
{
    public static readonly string[] Estados =
        ["borrador", "contactado", "respondio", "propuesta_enviada", "en_prueba", "cliente", "descartado", "email_invalido", "no_contactar"];
    static readonly string[] Columnas =
        ["empresa", "segmento", "zona", "fuente", "canal", "contacto_publico", "calificacion", "motivo", "estado", "ultimo_contacto", "proximo_paso", "mensaje_borrador"];
    public const string AsuntoPorDefecto = "Consulta sobre el registro de los trabajos";
    /// <summary>Días hasta el seguimiento después de mandar el primer mail.</summary>
    public const int DiasSeguimiento = 7;

    public record ProspectoReq(string? Empresa, string? Segmento, string? Zona, string? Fuente, string? Canal, string? Contacto,
        int? Calificacion, string? Motivo, string? Estado, DateOnly? UltimoContacto, DateOnly? Seguimiento, string? ProximoPaso,
        string? Asunto, string? Mensaje, string? Notas);

    public static void MapProspectos(this WebApplication app)
    {
        var g = app.MapGroup("/api/gestion/prospectos").RequireAuthorization("super");

        g.MapGet("/", async (CentralDb central) =>
        {
            var lista = await central.Prospectos.AsNoTracking().OrderByDescending(p => p.ActualizadoEn).ToListAsync();
            return Results.Ok(lista.Select(Dto));
        });

        g.MapGet("/{id:int}", async (int id, CentralDb central) =>
            await central.Prospectos.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id) is { } p ? Results.Ok(Dto(p)) : Results.NotFound());

        g.MapPost("/", async (ProspectoReq r, CentralDb central) =>
        {
            var p = new Prospecto();
            Aplicar(p, r);
            p.Clave = ClaveDe(p.Contacto, p.Empresa);
            if (await central.Prospectos.AnyAsync(x => x.Clave == p.Clave)) return Error("Ya hay un prospecto con ese contacto", 409);
            p.EditadoEnGestion = true;
            central.Prospectos.Add(p);
            await central.SaveChangesAsync();
            return Results.Created($"/api/gestion/prospectos/{p.Id}", Dto(p));
        });

        g.MapPut("/{id:int}", async (int id, ProspectoReq r, CentralDb central) =>
        {
            var p = await central.Prospectos.FirstOrDefaultAsync(x => x.Id == id);
            if (p is null) return Results.NotFound();
            Aplicar(p, r);
            var clave = ClaveDe(p.Contacto, p.Empresa);
            if (clave != p.Clave && await central.Prospectos.AnyAsync(x => x.Clave == clave)) return Error("Ya hay un prospecto con ese contacto", 409);
            p.Clave = clave;
            p.EditadoEnGestion = true;
            p.ActualizadoEn = DateTime.UtcNow;
            await central.SaveChangesAsync();
            return Results.Ok(Dto(p));
        });

        // Lo mandaste desde tu Gmail. Primer mail: queda contactado, con seguimiento en una semana. Seguimiento: no se insiste más.
        g.MapPost("/{id:int}/enviado", async (int id, CentralDb central) =>
        {
            var p = await central.Prospectos.FirstOrDefaultAsync(x => x.Id == id);
            if (p is null) return Results.NotFound();
            if (p.Estado is "no_contactar" or "email_invalido" or "descartado")
                return Error("A este prospecto no se le escribe más", 409);
            var hoy = Reloj.Hoy;
            var primero = p.Estado == "borrador";
            if (primero) p.Estado = "contactado";
            p.UltimoContacto = hoy;
            p.Seguimiento = primero ? hoy.AddDays(DiasSeguimiento) : null;
            p.ProximoPaso = primero ? $"Seguimiento {p.Seguimiento:yyyy-MM-dd}" : $"Seguimiento enviado {hoy:yyyy-MM-dd}. Si no responde, no insistir";
            p.EditadoEnGestion = true;
            p.ActualizadoEn = DateTime.UtcNow;
            await central.SaveChangesAsync();
            return Results.Ok(Dto(p));
        });

        g.MapDelete("/{id:int}", async (int id, CentralDb central) =>
            await central.Prospectos.Where(p => p.Id == id).ExecuteDeleteAsync() == 0 ? Results.NotFound() : Results.NoContent());

        // Importar la planilla (mismo formato que saas/ventas/prospectos.csv). No duplica: actualiza por contacto.
        g.MapPost("/importar", async (IFormFile archivo, CentralDb central) =>
        {
            if (archivo.Length is 0 or > 5_000_000) return Error("Archivo vacío o muy grande (máx 5 MB)");
            using var lector = new StreamReader(archivo.OpenReadStream(), Encoding.UTF8);
            var filas = LeerCsv(await lector.ReadToEndAsync());
            if (filas.Count == 0) return Error("La planilla está vacía");
            var cab = filas[0].Select(c => c.Trim().TrimStart('\uFEFF').ToLowerInvariant()).ToList();
            var idx = Columnas.ToDictionary(c => c, c => cab.IndexOf(c));
            if (idx["empresa"] < 0 || idx["estado"] < 0) return Error("No reconozco la planilla: faltan las columnas empresa y estado");
            string? Col(List<string> f, string c) => idx[c] >= 0 && idx[c] < f.Count && !string.IsNullOrWhiteSpace(f[idx[c]]) ? f[idx[c]].Trim() : null;

            var existentes = await central.Prospectos.ToDictionaryAsync(p => p.Clave);
            int nuevos = 0, actualizados = 0, conservados = 0, salteados = 0;
            foreach (var f in filas.Skip(1))
            {
                var empresa = Col(f, "empresa");
                if (empresa is null) { salteados++; continue; }
                var estado = Col(f, "estado")?.ToLowerInvariant() ?? "borrador";
                if (!Estados.Contains(estado)) estado = "borrador";
                var ultimo = Fecha(Col(f, "ultimo_contacto"));
                var proximo = Col(f, "proximo_paso");
                var clave = ClaveDe(Col(f, "contacto_publico"), empresa);
                if (!existentes.TryGetValue(clave, out var p))
                {
                    p = new Prospecto { Clave = clave };
                    central.Prospectos.Add(p);
                    existentes[clave] = p;
                    nuevos++;
                }
                else actualizados++;
                // Una celda vacía no borra lo que ya había.
                p.Empresa = Corto(empresa, 150)!;
                p.Segmento = Corto(Col(f, "segmento"), 100) ?? p.Segmento;
                p.Zona = Corto(Col(f, "zona"), 150) ?? p.Zona;
                p.Fuente = Corto(Col(f, "fuente"), 300) ?? p.Fuente;
                p.Canal = Corto(Col(f, "canal"), 50) ?? p.Canal;
                p.Contacto = Corto(Col(f, "contacto_publico"), 150) ?? p.Contacto;
                p.Calificacion = int.TryParse(Col(f, "calificacion"), out var cal) ? cal : p.Calificacion;
                p.Motivo = Corto(Col(f, "motivo"), 1000) ?? p.Motivo;
                p.Mensaje = Corto(Col(f, "mensaje_borrador"), 4000) ?? p.Mensaje;
                // "No contactar" es para siempre. Y si lo cambiaste en la web y la planilla no trae nada más nuevo, gana la web.
                var gana = p.Estado != "no_contactar"
                    && !(p.EditadoEnGestion && (ultimo is null || (p.UltimoContacto is DateOnly u && ultimo <= u)));
                if (gana)
                {
                    p.Estado = estado;
                    p.UltimoContacto = ultimo;
                    p.ProximoPaso = Corto(proximo, 500);
                    p.Seguimiento = Seguimiento(proximo, estado);
                    p.EditadoEnGestion = false;
                }
                else conservados++;
                p.ActualizadoEn = DateTime.UtcNow;
            }
            await central.SaveChangesAsync();
            return Results.Ok(new { nuevos, actualizados, conservados, salteados });
        }).DisableAntiforgery();

        // Exportar en el formato de la planilla (para reemplazar saas/ventas/prospectos.csv si trabajaste acá).
        g.MapGet("/exportar", async (CentralDb central) =>
        {
            var lista = await central.Prospectos.AsNoTracking().OrderBy(p => p.Id).ToListAsync();
            var sb = new StringBuilder();
            sb.Append(string.Join(';', Columnas)).Append('\n');
            foreach (var p in lista)
                sb.Append(string.Join(';', new[]
                {
                    p.Empresa, p.Segmento, p.Zona, p.Fuente, p.Canal, p.Contacto, p.Calificacion?.ToString(CultureInfo.InvariantCulture),
                    p.Motivo, p.Estado, p.UltimoContacto?.ToString("yyyy-MM-dd"), p.ProximoPaso, p.Mensaje,
                }.Select(Celda))).Append('\n');
            return Results.File(Encoding.UTF8.GetBytes(sb.ToString()), "text/csv; charset=utf-8", "prospectos.csv");
        });
    }

    static object Dto(Prospecto p)
    {
        var hoy = Reloj.Hoy;
        return new
        {
            p.Id, p.Empresa, p.Segmento, p.Zona, p.Fuente, p.Canal, p.Contacto, p.Calificacion, p.Motivo, p.Estado,
            p.UltimoContacto, p.Seguimiento, p.ProximoPaso, asunto = p.Asunto ?? AsuntoPorDefecto, p.Mensaje, p.Notas, p.EmpresaId,
            esEmail = p.Contacto?.Contains('@') == true,
            seguimientoVencido = p.Seguimiento is DateOnly s && s <= hoy && p.Estado is "contactado" or "respondio" or "propuesta_enviada",
            diasSinRespuesta = p.UltimoContacto is DateOnly u ? hoy.DayNumber - u.DayNumber : (int?)null,
        };
    }

    static void Aplicar(Prospecto p, ProspectoReq r)
    {
        p.Empresa = Validar.Requerido(r.Empresa, "el nombre de la empresa", 150);
        p.Segmento = Validar.Opcional(r.Segmento, "el rubro", 100);
        p.Zona = Validar.Opcional(r.Zona, "la zona", 150);
        p.Fuente = Validar.Opcional(r.Fuente, "la fuente", 300);
        p.Canal = Validar.Opcional(r.Canal, "el canal", 50);
        var contacto = Validar.Opcional(r.Contacto, "el contacto", 150);
        p.Contacto = contacto is not null && contacto.Contains('@') ? Validar.Email(contacto) : contacto;
        p.Calificacion = r.Calificacion is null or (>= 1 and <= 3) ? r.Calificacion : throw new ValidacionException("La calificación va de 1 a 3");
        p.Motivo = Validar.Opcional(r.Motivo, "el motivo", 1000);
        var estado = (r.Estado ?? p.Estado).Trim().ToLowerInvariant();
        if (!Estados.Contains(estado)) throw new ValidacionException("Estado inválido");
        if (p.Estado == "no_contactar" && estado != "no_contactar")
            throw new ValidacionException("Pidió que no lo contactemos: queda así para siempre");
        p.Estado = estado;
        p.UltimoContacto = r.UltimoContacto;
        p.Seguimiento = r.Seguimiento;
        p.ProximoPaso = Validar.Opcional(r.ProximoPaso, "el próximo paso", 500);
        p.Asunto = Validar.Opcional(r.Asunto, "el asunto", 200);
        p.Mensaje = Validar.Opcional(r.Mensaje, "el mensaje", 4000);
        p.Notas = Validar.Opcional(r.Notas, "las notas", 2000);
    }

    static string ClaveDe(string? contacto, string empresa) =>
        (string.IsNullOrWhiteSpace(contacto) ? "empresa:" + empresa : contacto).Trim().ToLowerInvariant();

    static string? Corto(string? s, int max) => s is null ? null : s.Length <= max ? s : s[..max];

    static DateOnly? Fecha(string? s) =>
        DateOnly.TryParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;

    /// <summary>La fecha de seguimiento sale del texto del próximo paso ("Seguimiento 2027-01-07", "seguimiento el 2027-01-08"…).</summary>
    public static DateOnly? Seguimiento(string? proximo, string estado)
    {
        if (proximo is null || estado is not ("contactado" or "respondio" or "propuesta_enviada")) return null;
        if (proximo.Contains("NO mandar seguimiento", StringComparison.OrdinalIgnoreCase)) return null;
        var m = FechaIso().Match(proximo);
        return m.Success ? Fecha(m.Value) : null;
    }

    [GeneratedRegex(@"20\d\d-\d\d-\d\d")]
    private static partial Regex FechaIso();

    static string Celda(string? s)
    {
        s ??= "";
        return s.IndexOfAny([';', '"', '\n', '\r']) >= 0 ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;
    }

    /// <summary>CSV separado por ";" con comillas (como lo escribe Excel o Python).</summary>
    public static List<List<string>> LeerCsv(string texto)
    {
        var filas = new List<List<string>>();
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
            else if (c == '"') comillas = true;
            else if (c == ';') { fila.Add(celda.ToString()); celda.Clear(); }
            else if (c is '\n' or '\r')
            {
                if (c == '\r' && i + 1 < texto.Length && texto[i + 1] == '\n') i++;
                fila.Add(celda.ToString()); celda.Clear();
                if (fila.Count > 1 || fila[0].Length > 0) filas.Add(fila);
                fila = [];
            }
            else celda.Append(c);
        }
        if (celda.Length > 0 || fila.Count > 0) { fila.Add(celda.ToString()); filas.Add(fila); }
        return filas;
    }
}
