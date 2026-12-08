using System.Security.Claims;
using System.Text.Json.Serialization;
using Entregas.Api;
using Entregas.Api.Datos;
using Entregas.Api.Endpoints;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Datos locales: base SQLite + carpeta de archivos (configurable en appsettings: Datos:Carpeta)
builder.Services.AddSingleton(sp =>
{
    var env = sp.GetRequiredService<IWebHostEnvironment>();
    var carpeta = sp.GetRequiredService<IConfiguration>()["Datos:Carpeta"] ?? "datos";
    return new Almacen(Path.Combine(env.ContentRootPath, carpeta));
});
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ITenant, TenantDesdeSesion>();
builder.Services.AddDbContext<AppDb>((sp, o) => o.UseSqlite(sp.GetRequiredService<Almacen>().CadenaConexion));

builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.Cookie.Name = "entregas";
        o.Cookie.HttpOnly = true;
        o.Cookie.SameSite = SameSiteMode.Strict;
        o.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        o.ExpireTimeSpan = TimeSpan.FromDays(7);
        o.SlidingExpiration = true;
        // Es una API: devolvemos 401/403 en vez de redirigir.
        o.Events.OnRedirectToLogin = c => { c.Response.StatusCode = 401; return Task.CompletedTask; };
        o.Events.OnRedirectToAccessDenied = c => { c.Response.StatusCode = 403; return Task.CompletedTask; };
        // Si al chofer lo dan de baja, su sesión deja de valer en la próxima request.
        o.Events.OnValidatePrincipal = async c =>
        {
            var db = c.HttpContext.RequestServices.GetRequiredService<AppDb>();
            var ok = int.TryParse(c.Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
                     && await db.Usuarios.IgnoreQueryFilters().AnyAsync(u => u.Id == id && u.Activo);
            if (!ok)
            {
                c.RejectPrincipal();
                await c.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            }
        };
    });

builder.Services.AddAuthorizationBuilder()
    .AddPolicy("admin", p => p.RequireRole(nameof(Rol.Admin)))
    .AddPolicy("chofer", p => p.RequireRole(nameof(Rol.Chofer)));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDb>();
    db.Database.EnsureCreated();
    if (app.Configuration.GetValue("Demo:Sembrar", true))
        await Semilla.EjecutarAsync(db);
}

app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();

app.MapAuth();
app.MapAdmin();
app.MapChofer();
app.MapComprobantes();

app.Run();

public partial class Program;
