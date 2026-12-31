using Entregas.Api.Datos;
using Microsoft.EntityFrameworkCore;
using static Entregas.Api.Respuestas;

namespace Entregas.Api.Endpoints;

/// <summary>
/// Panel del súper administrador (quien vende y mantiene el sistema): alta de empresas y su configuración a medida
/// (rubro, módulos, campos propios, vocabulario, marca), suspender, entrar como soporte y bajar sus datos.
/// </summary>
public static class SuperEndpoints
{
    public record NuevaEmpresaReq(string? Nombre, Rubro? Rubro, string? AdminNombre, string? AdminEmail, string? AdminClave);
    public record ConfigReq(
        string? Nombre, Rubro? Rubro, bool? Activa,
        string? Color, string? Fuente, string? Encabezado, string? Bordes,
        Modulos? Modulos, List<CampoExtra>? Campos, Dictionary<string, string>? Vocabulario, DateOnly? PruebaHasta = null);
    public record ProduccionReq(Conservar? Conservar);

    public static void MapSuper(this WebApplication app)
    {
        var g = app.MapGroup("/api/super").RequireAuthorization("super");

        g.MapGet("/empresas", async (CentralDb central, FabricaDb fabrica) =>
        {
            var empresas = await central.Empresas.OrderBy(e => e.Nombre).ToListAsync();
            var lista = new List<object>();
            foreach (var e in empresas)
            {
                using var db = fabrica.Abrir(e.Id);
                var ultima = await db.Entregas.Where(x => x.CerradaEn != null).MaxAsync(x => (DateTime?)x.CerradaEn);
                lista.Add(new
                {
                    e.Id, e.Nombre, e.Carpeta, e.Rubro, e.Activa, e.Color, e.CreadaEn, e.Ambiente, e.PruebaHasta,
                    pruebaVencida = e.Ambiente == Ambiente.Prueba && e.PruebaHasta < Reloj.Hoy,
                    usuarios = await db.Usuarios.CountAsync(u => u.Activo),
                    clientes = await db.Clientes.CountAsync(),
                    visitas = await db.Entregas.CountAsync(),
                    ultimaActividad = ultima is null ? null : (DateOnly?)DateOnly.FromDateTime(Reloj.ALocal(ultima.Value)),
                });
            }
            return Results.Ok(lista);
        });

        g.MapPost("/empresas", async (NuevaEmpresaReq r, CentralDb central, FabricaDb fabrica) =>
        {
            var nombre = Validar.Requerido(r.Nombre, "el nombre de la empresa", Validar.Nombre);
            var adminNombre = Validar.Requerido(r.AdminNombre, "el nombre del administrador", Validar.Nombre);
            var email = Validar.Email(r.AdminEmail);
            var clave = Validar.Clave(r.AdminClave);
            if (await central.EmailUsadoAsync(email)) return Error("Ya existe un usuario con ese email", 409);
            var (emp, _) = await Empresas.CrearAsync(central, fabrica, nombre, r.Rubro ?? Rubro.ServicioTecnico, adminNombre, email, clave);
            return Results.Created($"/api/super/empresas/{emp.Id}", Detalle(emp));
        });

        g.MapGet("/empresas/{id:int}", async (int id, CentralDb central) =>
            await central.Empresas.FirstOrDefaultAsync(e => e.Id == id) is { } e ? Results.Ok(Detalle(e)) : Results.NotFound());

        g.MapPut("/empresas/{id:int}", async (int id, ConfigReq r, CentralDb central) =>
        {
            var e = await central.Empresas.FirstOrDefaultAsync(x => x.Id == id);
            if (e is null) return Results.NotFound();
            EmpresaEndpoints.AplicarMarca(e, r.Nombre ?? e.Nombre, r.Color, r.Fuente, r.Encabezado, r.Bordes);
            if (r.Rubro is Rubro rubro && rubro != e.Rubro)
            {
                e.Rubro = rubro;
                if (r.Modulos is null) e.Modulos = Modulos.PorDefecto(rubro); // al cambiar de rubro, módulos típicos del rubro
            }
            if (r.Activa is bool activa) e.Activa = activa;
            if (r.PruebaHasta is DateOnly hasta)
            {
                if (e.Ambiente != Ambiente.Prueba) return Error("La empresa ya está en producción");
                if (hasta < Reloj.Hoy.AddDays(-1) || hasta > Reloj.Hoy.AddDays(180)) return Error("Fecha de fin de prueba inválida");
                e.PruebaHasta = hasta; // extender (o acortar) la prueba
            }
            if (r.Modulos is not null) e.Modulos = r.Modulos;
            if (r.Campos is not null) e.Campos = Configuracion.ValidarCampos(r.Campos, e.Campos);
            if (r.Vocabulario is not null) e.Vocabulario = Configuracion.ValidarVocabulario(r.Vocabulario);
            await central.SaveChangesAsync();
            return Results.Ok(Detalle(e));
        });

        g.MapPost("/empresas/{id:int}/logo", async (int id, HttpRequest req, CentralDb central, Almacen almacen) =>
            await central.Empresas.FirstOrDefaultAsync(x => x.Id == id) is { } e
                ? await EmpresaEndpoints.SubirLogoAsync(req, e, central, almacen)
                : Results.NotFound()).DisableAntiforgery();

        // Entrar al panel de la empresa como soporte (para configurarla o ver lo que ve el cliente).
        g.MapPost("/empresas/{id:int}/entrar", async (int id, HttpContext http, CentralDb central, ITenant t) =>
        {
            if (!await central.Empresas.AnyAsync(e => e.Id == id)) return Results.NotFound();
            await Sesiones.EntrarAsync(http, t.UsuarioId, $"{t.Nombre} (soporte)", Rol.Admin, id, soporteDe: t.UsuarioId);
            return Results.NoContent();
        });

        // Todo lo de una empresa en un ZIP (base + fotos): para entregarle sus datos o guardarlo fuera del servidor.
        g.MapGet("/empresas/{id:int}/respaldo", async (int id, CentralDb central, Almacen almacen, FabricaDb fabrica) =>
        {
            var e = await central.Empresas.FirstOrDefaultAsync(x => x.Id == id);
            if (e is null) return Results.NotFound();
            using (fabrica.Abrir(id)) { } // se asegura de que la base exista
            return Results.File(Respaldos.ZipDeEmpresa(almacen, fabrica.Carpeta(id)), "application/zip", $"{e.Carpeta}-{Reloj.Hoy:yyyy-MM-dd}.zip");
        });

        // Terminó la prueba y la empresa sigue: desde ahora usa la base de producción.
        g.MapPost("/empresas/{id:int}/produccion", async (int id, ProduccionReq r, CentralDb central, Ambientes ambientes) =>
        {
            var e = await central.Empresas.FirstOrDefaultAsync(x => x.Id == id);
            if (e is null) return Results.NotFound();
            var error = await ambientes.PasarAProduccionAsync(central, e, r.Conservar ?? Conservar.Base);
            return error is null ? Results.Ok(Detalle(e)) : Error(error, 409);
        });

        // Volver del modo soporte al panel de súper administrador.
        app.MapPost("/api/super/volver", async (HttpContext http, CentralDb central) =>
        {
            if (!int.TryParse(http.User.FindFirst(Sesiones.Soporte)?.Value, out var sid)) return Results.Forbid();
            var sa = await central.SuperAdmins.FirstOrDefaultAsync(x => x.Id == sid);
            if (sa is null) return Results.Forbid();
            await Sesiones.EntrarAsync(http, sa.Id, sa.Nombre, Rol.Super, 0);
            return Results.NoContent();
        }).RequireAuthorization();
    }

    static object Detalle(Empresa e) => new
    {
        e.Id, e.Nombre, e.Carpeta, e.Rubro, e.Activa, e.Color, e.Fuente, e.Encabezado, e.Bordes,
        TieneLogo = e.LogoArchivo != null, e.Modulos, e.Campos, e.Vocabulario, e.Ambiente, e.PruebaHasta,
    };
}
