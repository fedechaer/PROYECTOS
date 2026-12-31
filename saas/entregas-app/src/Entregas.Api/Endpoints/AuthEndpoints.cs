using System.Security.Claims;
using Entregas.Api.Datos;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using static Entregas.Api.Respuestas;

namespace Entregas.Api.Endpoints;

/// <summary>Sesión con cookie. El email dice a qué empresa pertenece la cuenta (índice en la base central).</summary>
public static class AuthEndpoints
{
    public record LoginReq(string? Email, string? Password);
    public record RegistroReq(string? Empresa, string? Nombre, string? Email, string? Password, Rubro? Rubro = null);
    public record CambioClaveReq(string? Actual, string? Nueva);

    public static void MapAuth(this WebApplication app)
    {
        var g = app.MapGroup("/api/auth");

        g.MapPost("/login", async (LoginReq r, CentralDb central, FabricaDb fabrica, HttpContext http) =>
        {
            var email = (r.Email ?? "").Trim().ToLowerInvariant();

            // El súper administrador solo entra por la dirección de gestión (si está configurada).
            var sa = Gestion.EsHostGestion(http) ? await central.SuperAdmins.FirstOrDefaultAsync(x => x.Email == email) : null;
            if (sa is not null)
            {
                if (!Claves.Coincide(sa.PasswordHash, r.Password)) return Error("Email o contraseña incorrectos", 401);
                await Sesiones.EntrarAsync(http, sa.Id, sa.Nombre, Rol.Super, 0);
                return Results.Ok(new { sa.Id, sa.Nombre, sa.Email, Rol = nameof(Rol.Super) });
            }

            var cuenta = await central.Cuentas.FirstOrDefaultAsync(c => c.Email == email);
            if (cuenta is null) return Error("Email o contraseña incorrectos", 401);
            var emp = await central.Empresas.FirstAsync(e => e.Id == cuenta.EmpresaId);
            using var db = fabrica.Abrir(emp.Id);
            var u = await db.Usuarios.FirstOrDefaultAsync(x => x.Id == cuenta.UsuarioId && x.Activo);
            if (u is null || !Claves.Coincide(u, r.Password)) return Error("Email o contraseña incorrectos", 401);
            if (!emp.Activa) return Error("La cuenta de la empresa está suspendida. Comunicate con soporte.", 403);
            await Sesiones.EntrarAsync(http, u.Id, u.Nombre, u.Rol, u.EmpresaId);
            return Results.Ok(Perfil(u, emp));
        }).RequireRateLimiting("login");

        // Alta self-service de una empresa nueva (queda con su propia base y la configuración por defecto del rubro).
        g.MapPost("/registro", async (RegistroReq r, CentralDb central, FabricaDb fabrica, HttpContext http, IConfiguration cfg) =>
        {
            if (!cfg.GetValue("Registro:Abierto", true)) return Error("El alta de empresas la hace soporte", 403);
            var empresa = Validar.Requerido(r.Empresa, "el nombre de la empresa", Validar.Nombre);
            var nombre = Validar.Requerido(r.Nombre, "tu nombre", Validar.Nombre);
            var email = Validar.Email(r.Email);
            var clave = Validar.Clave(r.Password);
            if (await central.EmailUsadoAsync(email)) return Error("Ya existe un usuario con ese email", 409);

            var (emp, u) = await Empresas.CrearAsync(central, fabrica, empresa, r.Rubro ?? Rubro.Reparto, nombre, email, clave);
            await Sesiones.EntrarAsync(http, u.Id, u.Nombre, u.Rol, emp.Id);
            return Results.Ok(Perfil(u, emp));
        }).RequireRateLimiting("login");

        g.MapPost("/logout", async (HttpContext http) =>
        {
            await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Results.NoContent();
        });

        g.MapGet("/yo", async (HttpContext http, CentralDb central, IServiceProvider sp, ITenant t) =>
        {
            var rol = http.User.FindFirstValue(ClaimTypes.Role);
            if (rol == nameof(Rol.Super))
                return Results.Ok(new { Id = t.UsuarioId, Nombre = t.Nombre, Rol = rol });
            var emp = await central.Empresas.FirstAsync(e => e.Id == t.EmpresaId);
            // Súper administrador mirando el panel de una empresa (soporte): no es un usuario de esa base.
            if (Sesiones.EsSoporte(http.User))
                return Results.Ok(new { Id = 0, Nombre = t.Nombre, Email = "", Rol = nameof(Rol.Admin), Empresa = emp.Nombre, Marca = MarcaDto.De(emp), Soporte = true });
            var db = sp.GetRequiredService<AppDb>();
            var u = await db.Usuarios.FirstAsync(x => x.Id == t.UsuarioId);
            return Results.Ok(Perfil(u, emp));
        }).RequireAuthorization();

        // Cualquier usuario (dueño, chofer o súper) cambia su propia contraseña.
        g.MapPost("/clave", async (CambioClaveReq r, HttpContext http, CentralDb central, IServiceProvider sp, ITenant t) =>
        {
            if (Sesiones.EsSoporte(http.User)) return Error("Desde soporte no se cambia la contraseña de la empresa");
            if (http.User.IsInRole(nameof(Rol.Super)))
            {
                var sa = await central.SuperAdmins.FirstAsync(x => x.Id == t.UsuarioId);
                if (!Claves.Coincide(sa.PasswordHash, r.Actual)) return Error("La contraseña actual no es correcta");
                sa.PasswordHash = Claves.Hash(sa, Validar.Clave(r.Nueva));
                await central.SaveChangesAsync();
                return Results.NoContent();
            }
            var db = sp.GetRequiredService<AppDb>();
            var u = await db.Usuarios.FirstAsync(x => x.Id == t.UsuarioId);
            if (!Claves.Coincide(u, r.Actual)) return Error("La contraseña actual no es correcta");
            u.PasswordHash = Claves.Hash(u, Validar.Clave(r.Nueva));
            await db.SaveChangesAsync();
            return Results.NoContent();
        }).RequireAuthorization().RequireRateLimiting("login");
    }

    static object Perfil(Usuario u, Empresa emp) =>
        new { u.Id, u.Nombre, u.Email, Rol = u.Rol.ToString(), Empresa = emp.Nombre, Marca = MarcaDto.De(emp) };
}

public static class Sesiones
{
    /// <summary>Claim que marca que quien está en el panel de una empresa es el súper administrador (soporte).</summary>
    public const string Soporte = "soporte";

    public static bool EsSoporte(ClaimsPrincipal u) => u.HasClaim(c => c.Type == Soporte);

    public static Task EntrarAsync(HttpContext http, int usuarioId, string nombre, Rol rol, int empresaId, int? soporteDe = null)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, usuarioId.ToString()),
            new(ClaimTypes.Name, nombre),
            new(ClaimTypes.Role, rol.ToString()),
            new("empresa", empresaId.ToString()),
        };
        if (soporteDe is int s) claims.Add(new(Soporte, s.ToString()));
        var identidad = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        return http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identidad));
    }

    /// <summary>En cada request: ¿el usuario sigue activo y la empresa sigue habilitada?</summary>
    public static async Task<bool> SigueValidaAsync(ClaimsPrincipal? p, IServiceProvider sp)
    {
        if (p is null || !int.TryParse(p.FindFirstValue(ClaimTypes.NameIdentifier), out var id)) return false;
        var central = sp.GetRequiredService<CentralDb>();
        if (p.IsInRole(nameof(Rol.Super))) return await central.SuperAdmins.AnyAsync(a => a.Id == id);
        if (!int.TryParse(p.FindFirstValue("empresa"), out var empresaId)) return false;
        if (int.TryParse(p.FindFirstValue(Soporte), out var sa))
            return await central.SuperAdmins.AnyAsync(a => a.Id == sa) && await central.Empresas.AnyAsync(e => e.Id == empresaId);
        if (!await central.Empresas.AnyAsync(e => e.Id == empresaId && e.Activa)) return false;
        using var db = sp.GetRequiredService<FabricaDb>().Abrir(empresaId);
        return await db.Usuarios.AnyAsync(u => u.Id == id && u.Activo);
    }
}

/// <summary>Alta de empresas: registro self-service y panel de súper administrador.</summary>
public static class Empresas
{
    /// <summary>Semanas gratis: toda empresa nueva arranca en el ambiente de prueba por estos días.</summary>
    public const int DiasPrueba = 28;

    public static async Task<(Empresa, Usuario)> CrearAsync(CentralDb central, FabricaDb fabrica, string nombre, Rubro rubro,
        string adminNombre, string adminEmail, string adminClave)
    {
        var baseCarpeta = Almacen.NombreCarpeta(nombre);
        var carpeta = baseCarpeta;
        for (var i = 2; await central.Empresas.AnyAsync(e => e.Carpeta == carpeta); i++) carpeta = $"{baseCarpeta}-{i}";

        var emp = new Empresa { Nombre = nombre, Carpeta = carpeta, Rubro = rubro, Ambiente = Ambiente.Prueba, PruebaHasta = Reloj.Hoy.AddDays(DiasPrueba) };
        emp.Modulos = Modulos.PorDefecto(rubro);
        central.Empresas.Add(emp);
        await central.SaveChangesAsync();

        var u = await AgregarUsuarioAsync(central, fabrica, emp.Id, adminNombre, adminEmail, adminClave, Rol.Admin);
        return (emp, u);
    }

    /// <summary>Crea el usuario en la base de la empresa y lo anota en el índice de logins.</summary>
    public static async Task<Usuario> AgregarUsuarioAsync(CentralDb central, FabricaDb fabrica, int empresaId,
        string nombre, string email, string clave, Rol rol)
    {
        using var db = fabrica.Abrir(empresaId);
        var u = new Usuario { Nombre = nombre, Email = email, Rol = rol };
        u.PasswordHash = Claves.Hash(u, clave);
        db.Usuarios.Add(u);
        await db.SaveChangesAsync();
        central.Cuentas.Add(new Cuenta { Email = email, EmpresaId = empresaId, UsuarioId = u.Id });
        await central.SaveChangesAsync();
        return u;
    }
}
