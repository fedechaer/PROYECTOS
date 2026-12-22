using System.Security.Claims;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Entregas.Api;
using Entregas.Api.Datos;
using Entregas.Api.Endpoints;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Datos locales (configurable en appsettings: Datos:Carpeta): una base central + una base y carpeta por empresa.
builder.Services.AddSingleton(sp =>
{
    var env = sp.GetRequiredService<IWebHostEnvironment>();
    var carpeta = sp.GetRequiredService<IConfiguration>()["Datos:Carpeta"] ?? "datos";
    return new Almacen(Path.Combine(env.ContentRootPath, carpeta));
});
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ITenant, TenantDesdeSesion>();
builder.Services.AddDbContextFactory<CentralDb>((sp, o) => o.UseSqlite(sp.GetRequiredService<Almacen>().CadenaCentral));
builder.Services.AddSingleton<FabricaDb>();
// La base de la empresa del usuario logueado.
builder.Services.AddScoped(sp => sp.GetRequiredService<FabricaDb>().Abrir(sp.GetRequiredService<ITenant>()));
builder.Services.AddHostedService<Respaldos>();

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
        // Si al chofer lo dan de baja, o la empresa se suspende, la sesión deja de valer en la próxima request.
        o.Events.OnValidatePrincipal = async c =>
        {
            var ok = await Sesiones.SigueValidaAsync(c.Principal, c.HttpContext.RequestServices);
            if (!ok)
            {
                c.RejectPrincipal();
                await c.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            }
        };
    });

builder.Services.AddAuthorizationBuilder()
    .AddPolicy("admin", p => p.RequireRole(nameof(Rol.Admin)))
    .AddPolicy("chofer", p => p.RequireRole(nameof(Rol.Chofer)))
    .AddPolicy("super", p => p.RequireRole(nameof(Rol.Super)));

// Límite de intentos en login/registro/cambio de clave, por IP (configurable en Seguridad:IntentosPorMinuto).
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy("login", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "local",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = ctx.RequestServices.GetRequiredService<IConfiguration>().GetValue("Seguridad:IntentosPorMinuto", 10),
            Window = TimeSpan.FromMinutes(1),
        }));
    o.OnRejected = (c, ct) => new ValueTask(c.HttpContext.Response.WriteAsJsonAsync(
        new { error = "Demasiados intentos. Esperá un minuto y probá de nuevo." }, ct));
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var central = scope.ServiceProvider.GetRequiredService<CentralDb>();
    central.Database.Migrate();
    await Semilla.SuperAdminDesdeConfigAsync(central, app.Configuration);
    if (app.Configuration.GetValue("Demo:Sembrar", true))
        await Semilla.EjecutarAsync(central, scope.ServiceProvider.GetRequiredService<FabricaDb>());
}

// Cualquier ValidacionException se devuelve como 400 con el mensaje para el usuario.
app.Use(async (ctx, next) =>
{
    try { await next(); }
    catch (ValidacionException ex) when (!ctx.Response.HasStarted)
    {
        ctx.Response.StatusCode = StatusCodes.Status400BadRequest;
        await ctx.Response.WriteAsJsonAsync(new { error = ex.Message });
    }
});

app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapAuth();
app.MapAdmin();
app.MapChofer();
app.MapComprobantes();
app.MapEmpresa();
app.MapImportarHistorial();
app.MapSuper();

app.Run();

public partial class Program;
