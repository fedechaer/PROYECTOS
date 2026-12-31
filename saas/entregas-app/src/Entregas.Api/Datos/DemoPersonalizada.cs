using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace Entregas.Api.Datos;

/// <summary>
/// Demo a medida para mostrarle a un prospecto "su" sistema: marca, vocabulario, campos propios, clientes de
/// ejemplo con historial y la agenda de hoy, todo leído de un archivo JSON.
///
/// Se usa así: <c>dotnet run --Demo:Archivo=ruta/al/archivo.json</c>. El archivo de cada prospecto se guarda
/// FUERA del repositorio (es información comercial); en <c>ejemplos/demo-personalizada-ejemplo.json</c> hay uno
/// con datos inventados para ver el formato. Si la empresa ya existe (mismo nombre), no se toca.
/// Todos los usuarios entran con la contraseña de las demos (<see cref="Semilla.ClaveDemo"/>).
/// </summary>
public static class DemoPersonalizada
{
    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true, Converters = { new JsonStringEnumConverter() } };

    public class Archivo
    {
        public EmpresaDemo Empresa { get; set; } = new();
        public List<UsuarioDemo> Usuarios { get; set; } = [];
        public List<ClienteDemo> Clientes { get; set; } = [];
        /// <summary>Trabajos ya hechos (como si vinieran de la planilla que usan hoy).</summary>
        public List<TrabajoDemo> Historial { get; set; } = [];
        /// <summary>La agenda de hoy: lo que se ve al abrir la demo.</summary>
        public List<TrabajoDemo> Hoy { get; set; } = [];
    }

    public class EmpresaDemo
    {
        public string Nombre { get; set; } = "";
        public Rubro Rubro { get; set; } = Rubro.ServicioTecnico;
        public string? Color { get; set; }
        public string? Fuente { get; set; }
        public string? Encabezado { get; set; }
        public string? Bordes { get; set; }
        public Dictionary<string, string> Vocabulario { get; set; } = [];
        public List<CampoExtra> Campos { get; set; } = [];
        public Modulos? Modulos { get; set; }
    }

    public class UsuarioDemo
    {
        public string Nombre { get; set; } = "";
        public string Email { get; set; } = "";
        /// <summary>Admin (oficina) o Chofer (técnico / instalador).</summary>
        public Rol Rol { get; set; } = Rol.Chofer;
    }

    public class ClienteDemo
    {
        public string Nombre { get; set; } = "";
        public string Direccion { get; set; } = "";
        public string? Telefono { get; set; }
        public string? Notas { get; set; }
    }

    public class TrabajoDemo
    {
        /// <summary>Nombre del cliente (tiene que estar en la lista de clientes).</summary>
        public string Cliente { get; set; } = "";
        /// <summary>Email del técnico / instalador.</summary>
        public string? Tecnico { get; set; }
        /// <summary>Solo historial: hace cuántos días fue.</summary>
        public int DiasAtras { get; set; }
        public string Detalle { get; set; } = "";
        public string? Equipo { get; set; }
        /// <summary>Lo que se hizo. En la agenda de hoy, si viene, el trabajo aparece ya terminado.</summary>
        public string? Trabajo { get; set; }
        public string? Recibio { get; set; }
        public int? GarantiaMeses { get; set; }
        /// <summary>Valores de los campos propios (clave → valor).</summary>
        public Dictionary<string, string> Extras { get; set; } = [];
    }

    public static Archivo Leer(string ruta) =>
        JsonSerializer.Deserialize<Archivo>(File.ReadAllText(ruta), Json)
        ?? throw new InvalidOperationException($"No se pudo leer la demo {ruta}");

    public static async Task CargarAsync(CentralDb central, FabricaDb fabrica, string ruta, ILogger log)
    {
        var a = Leer(ruta);
        if (string.IsNullOrWhiteSpace(a.Empresa.Nombre)) throw new InvalidOperationException("La demo no tiene empresa.nombre");
        if (await central.Empresas.AnyAsync(e => e.Nombre == a.Empresa.Nombre))
        {
            log.LogInformation("Demo {Empresa}: ya existe, no se toca", a.Empresa.Nombre);
            return;
        }
        foreach (var u in a.Usuarios)
        {
            u.Email = u.Email.Trim().ToLowerInvariant();
            if (await central.EmailUsadoAsync(u.Email)) throw new InvalidOperationException($"Demo: el email {u.Email} ya lo usa otra empresa");
        }

        var ed = a.Empresa;
        var emp = new Empresa
        {
            Nombre = ed.Nombre,
            Rubro = ed.Rubro,
            Color = ed.Color is null ? Marca.ColorPorDefecto : Marca.Color(ed.Color),
            Fuente = ed.Fuente is null ? Marca.FuentePorDefecto : Marca.Opcion(ed.Fuente, Marca.Fuentes, "Tipografía"),
            Encabezado = ed.Encabezado is null ? "Oscuro" : Marca.Opcion(ed.Encabezado, Marca.Encabezados, "Encabezado"),
            Bordes = ed.Bordes is null ? "Redondeados" : Marca.Opcion(ed.Bordes, Marca.Bordes, "Esquinas"),
            Carpeta = Almacen.NombreCarpeta(ed.Nombre),
            // La demo de un prospecto es su prueba: si la toma, se pasa a producción desde el panel.
            Ambiente = Ambiente.Prueba,
            PruebaHasta = Reloj.Hoy.AddDays(Endpoints.Empresas.DiasPrueba),
        };
        emp.Modulos = ed.Modulos ?? Modulos.PorDefecto(ed.Rubro);
        emp.Campos = Configuracion.ValidarCampos(ed.Campos, []);
        emp.Vocabulario = Configuracion.ValidarVocabulario(ed.Vocabulario);
        central.Empresas.Add(emp);
        await central.SaveChangesAsync();

        using var db = fabrica.Abrir(emp.Id);
        var usuarios = a.Usuarios.Select(u =>
        {
            var x = new Usuario { EmpresaId = emp.Id, Nombre = u.Nombre, Email = u.Email, Rol = u.Rol == Rol.Super ? Rol.Admin : u.Rol };
            x.PasswordHash = Claves.Hash(x, Semilla.ClaveDemo);
            return x;
        }).ToList();
        db.Usuarios.AddRange(usuarios);
        var clientes = a.Clientes.Select(c => new Cliente { EmpresaId = emp.Id, Nombre = c.Nombre, Direccion = c.Direccion, Telefono = c.Telefono, Notas = c.Notas }).ToList();
        db.Clientes.AddRange(clientes);
        await db.SaveChangesAsync();

        Cliente ClienteDe(TrabajoDemo t) => clientes.FirstOrDefault(c => c.Nombre == t.Cliente)
            ?? throw new InvalidOperationException($"Demo: el cliente \"{t.Cliente}\" no está en la lista de clientes");
        int? TecnicoDe(TrabajoDemo t) => t.Tecnico is null ? null
            : (usuarios.FirstOrDefault(u => u.Email == t.Tecnico.Trim().ToLowerInvariant())
               ?? throw new InvalidOperationException($"Demo: el técnico {t.Tecnico} no está en la lista de usuarios")).Id;

        var hoy = Reloj.Hoy;
        foreach (var t in a.Historial)
        {
            var fecha = hoy.AddDays(-Math.Max(1, t.DiasAtras));
            var cli = ClienteDe(t);
            db.Entregas.Add(new Entrega
            {
                EmpresaId = emp.Id, Fecha = fecha, ClienteId = cli.Id, ChoferId = TecnicoDe(t), Detalle = t.Detalle,
                Equipo = t.Equipo, TrabajoRealizado = t.Trabajo ?? t.Detalle, Estado = EstadoEntrega.Entregado,
                RecibioNombre = t.Recibio ?? cli.Nombre.Split(' ')[0], Historica = true, Extras = t.Extras,
                GarantiaHasta = t.GarantiaMeses is > 0 ? fecha.AddMonths(t.GarantiaMeses.Value) : null,
                CerradaEn = Reloj.AUtc(fecha.ToDateTime(new TimeOnly(11, 0))),
            });
        }
        for (var i = 0; i < a.Hoy.Count; i++)
        {
            var t = a.Hoy[i];
            var e = new Entrega
            {
                EmpresaId = emp.Id, Fecha = hoy, Orden = i + 1, ClienteId = ClienteDe(t).Id, ChoferId = TecnicoDe(t),
                Detalle = t.Detalle, Equipo = t.Equipo, Extras = t.Extras,
            };
            if (!string.IsNullOrWhiteSpace(t.Trabajo))
            {
                e.Estado = EstadoEntrega.Entregado;
                e.TrabajoRealizado = t.Trabajo;
                e.RecibioNombre = t.Recibio;
                e.GarantiaHasta = t.GarantiaMeses is > 0 ? hoy.AddMonths(t.GarantiaMeses.Value) : null;
                e.CerradaEn = Reloj.AUtc(hoy.ToDateTime(new TimeOnly(9, 30 + i % 3 * 10)));
            }
            db.Entregas.Add(e);
        }
        await db.SaveChangesAsync();

        foreach (var u in usuarios)
            central.Cuentas.Add(new Cuenta { Email = u.Email, EmpresaId = emp.Id, UsuarioId = u.Id });
        await central.SaveChangesAsync();
        log.LogInformation("Demo {Empresa} cargada: {Usuarios} usuarios, {Clientes} clientes", emp.Nombre, usuarios.Count, clientes.Count);
    }
}
