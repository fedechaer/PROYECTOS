using System.Security.Claims;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Entregas.Api;
using Entregas.Api.Datos;
using Entregas.Api.Endpoints;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Datos locales: una base central + una base y carpeta por empresa. Datos:Carpeta es producción y
// Datos:CarpetaPrueba la de las empresas en prueba (por defecto datos/prueba; puede ser otro disco).
builder.Services.AddSingleton(sp =>
{
    var env = sp.GetRequiredService<IWebHostEnvironment>();
    var cfg = sp.GetRequiredService<IConfiguration>();
    var carpeta = cfg["Datos:Carpeta"] ?? "datos";
    var prueba = cfg["Datos:CarpetaPrueba"];
    return new Almacen(Path.Combine(env.ContentRootPath, carpeta),
        string.IsNullOrWhiteSpace(prueba) ? null : Path.Combine(env.ContentRootPath, prueba));
});
builder.Services.AddHttpContextAccessor();

// Las claves que firman la cookie de sesión se guardan junto a los datos: así un reinicio o una actualización
// no deja afuera a todos los usuarios.
builder.Services.AddDataProtection()
    .SetApplicationName("Entregas")
    .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(
        builder.Environment.ContentRootPath, builder.Configuration["Datos:Carpeta"] ?? "datos", "claves")));

// En el servidor la app está detrás de Caddy (HTTPS): tomar la IP real del cliente (límite de intentos) y saber
// que la conexión original fue https (cookie Secure). Solo se confía en el proxy local.
builder.Services.Configure<ForwardedHeadersOptions>(o =>
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto);
builder.Services.AddSingleton<Ambientes>();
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
    // Demo a medida de un prospecto (el archivo vive fuera del repositorio): --Demo:Archivo=ruta.json
    if (app.Configuration["Demo:Archivo"] is { Length: > 0 } demo)
        await DemoPersonalizada.CargarAsync(central, scope.ServiceProvider.GetRequiredService<FabricaDb>(), demo,
            app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("Demo"));
}

app.UseForwardedHeaders();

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

// Web de gestión aparte: con Gestion:Host (ej: admin.midominio.uy) lo del súper administrador solo responde en esa
// dirección, y en la dirección de las empresas no existe. Sin configurar (en la PC) responde en cualquiera.
app.Use(async (ctx, next) =>
{
    var p = ctx.Request.Path;
    var esGestion = p.StartsWithSegments("/api/super") || p.StartsWithSegments("/api/gestion")
                    || p.StartsWithSegments("/gestion.html") || p.StartsWithSegments("/super.html")
                    || p.StartsWithSegments("/prospectos.html");
    if (esGestion && !Gestion.EsHostGestion(ctx)) { ctx.Response.StatusCode = StatusCodes.Status404NotFound; return; }
        await next();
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
app.MapGestion();
app.MapProspectos();

// Para chequear que la app está viva (lo usa el script de actualización antes de dar por buena una versión).
app.MapGet("/salud", async (CentralDb central) =>
    await central.Database.CanConnectAsync() ? Results.Ok(new { ok = true }) : Results.StatusCode(503));

app.Run();

public partial class Program;
