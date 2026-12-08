using System.Security.Claims;
using Entregas.Api.Datos;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using static Entregas.Api.Respuestas;

namespace Entregas.Api.Endpoints;

public static class AuthEndpoints
{
    public record LoginReq(string? Email, string? Password);
    public record RegistroReq(string? Empresa, string? Nombre, string? Email, string? Password);

    public static void MapAuth(this WebApplication app)
    {
        var g = app.MapGroup("/api/auth");

        g.MapPost("/login", async (LoginReq r, AppDb db, HttpContext http) =>
        {
            var email = (r.Email ?? "").Trim().ToLowerInvariant();
            var u = await db.Usuarios.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Email == email && x.Activo);
            if (u is null || !Claves.Coincide(u, r.Password))
                return Error("Email o contraseña incorrectos", 401);
            await EntrarAsync(http, u);
            return Results.Ok(await PerfilAsync(db, u));
        });

        // Alta self-service de una empresa nueva (cada empresa ve solo sus datos).
        g.MapPost("/registro", async (RegistroReq r, AppDb db, HttpContext http) =>
        {
            var empresa = r.Empresa?.Trim();
            var nombre = r.Nombre?.Trim();
            var email = (r.Email ?? "").Trim().ToLowerInvariant();
            if (string.IsNullOrEmpty(empresa) || string.IsNullOrEmpty(nombre))
                return Error("Completá el nombre de la empresa y el tuyo");
            if (!email.Contains('@')) return Error("Email inválido");
            if ((r.Password ?? "").Length < 6) return Error("La contraseña tiene que tener al menos 6 caracteres");
            if (await db.Usuarios.IgnoreQueryFilters().AnyAsync(x => x.Email == email))
                return Error("Ya existe un usuario con ese email", 409);

            var emp = new Empresa { Nombre = empresa };
            db.Empresas.Add(emp);
            await db.SaveChangesAsync();

            var u = new Usuario { EmpresaId = emp.Id, Nombre = nombre, Email = email, Rol = Rol.Admin };
            u.PasswordHash = Claves.Hash(u, r.Password!);
            db.Usuarios.Add(u);
            await db.SaveChangesAsync();

            await EntrarAsync(http, u);
            return Results.Ok(await PerfilAsync(db, u));
        });

        g.MapPost("/logout", async (HttpContext http) =>
        {
            await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Results.NoContent();
        });

        g.MapGet("/yo", async (AppDb db, ITenant t) =>
        {
            var u = await db.Usuarios.FirstAsync(x => x.Id == t.UsuarioId);
            return Results.Ok(await PerfilAsync(db, u));
        }).RequireAuthorization();
    }

    static async Task<object> PerfilAsync(AppDb db, Usuario u)
    {
        var empresa = await db.Empresas.Where(e => e.Id == u.EmpresaId).Select(e => e.Nombre).FirstAsync();
        return new { u.Id, u.Nombre, u.Email, Rol = u.Rol.ToString(), Empresa = empresa };
    }

    static Task EntrarAsync(HttpContext http, Usuario u)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, u.Id.ToString()),
            new(ClaimTypes.Name, u.Nombre),
            new(ClaimTypes.Role, u.Rol.ToString()),
            new("empresa", u.EmpresaId.ToString()),
        };
        var identidad = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        return http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identidad));
    }
}
