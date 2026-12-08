using System.Security.Claims;
using Entregas.Api.Datos;
using Microsoft.AspNetCore.Identity;

namespace Entregas.Api;

/// <summary>Empresa y usuario de la request actual (salen de la cookie de sesión).</summary>
public interface ITenant
{
    int EmpresaId { get; }
    int UsuarioId { get; }
}

public class TenantDesdeSesion(IHttpContextAccessor acc) : ITenant
{
    ClaimsPrincipal? Usuario => acc.HttpContext?.User;
    public int EmpresaId => int.TryParse(Usuario?.FindFirstValue("empresa"), out var v) ? v : 0;
    public int UsuarioId => int.TryParse(Usuario?.FindFirstValue(ClaimTypes.NameIdentifier), out var v) ? v : 0;
}

/// <summary>Dónde viven la base SQLite y las fotos/firmas. Hoy disco local; mañana S3 o similar.</summary>
public class Almacen
{
    public Almacen(string carpeta)
    {
        Carpeta = Path.GetFullPath(carpeta);
        Directory.CreateDirectory(Archivos);
    }

    public string Carpeta { get; }
    string Archivos => Path.Combine(Carpeta, "archivos");
    public string CadenaConexion => $"Data Source={Path.Combine(Carpeta, "entregas.db")}";

    static readonly Dictionary<string, string> Extensiones = new()
    {
        ["image/png"] = ".png",
        ["image/jpeg"] = ".jpg",
        ["image/webp"] = ".webp",
    };

    public static bool EsImagenValida(IFormFile f) => f.Length is > 0 and <= 5_000_000 && Extensiones.ContainsKey(f.ContentType);

    public async Task<string> GuardarAsync(int empresaId, string nombreBase, IFormFile archivo)
    {
        var relativo = Path.Combine(empresaId.ToString(), nombreBase + Extensiones[archivo.ContentType]);
        var destino = Path.Combine(Archivos, relativo);
        Directory.CreateDirectory(Path.GetDirectoryName(destino)!);
        await using var s = File.Create(destino);
        await archivo.CopyToAsync(s);
        return relativo;
    }

    public string RutaCompleta(string relativo) => Path.Combine(Archivos, relativo);

    public static string TipoContenido(string relativo) => Path.GetExtension(relativo) switch
    {
        ".png" => "image/png",
        ".webp" => "image/webp",
        _ => "image/jpeg",
    };
}

/// <summary>Fechas y horas en hora de Uruguay, aunque el servidor esté en otra zona.</summary>
public static class Reloj
{
    static readonly TimeZoneInfo Zona = BuscarZona();

    static TimeZoneInfo BuscarZona()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("America/Montevideo"); }
        catch { return TimeZoneInfo.CreateCustomTimeZone("UY", TimeSpan.FromHours(-3), "Uruguay", "Uruguay"); }
    }

    public static DateTime Ahora => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Zona);
    public static DateOnly Hoy => DateOnly.FromDateTime(Ahora);

    public static DateTime AUtc(DateTime local) =>
        TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), Zona);

    public static string? Hora(DateTime? utc) => utc is null
        ? null
        : TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc.Value, DateTimeKind.Utc), Zona).ToString("HH:mm");
}

public static class Claves
{
    static readonly PasswordHasher<Usuario> Hasher = new();
    public static string Hash(Usuario u, string clave) => Hasher.HashPassword(u, clave);
    public static bool Coincide(Usuario u, string? clave) =>
        Hasher.VerifyHashedPassword(u, u.PasswordHash, clave ?? "") != PasswordVerificationResult.Failed;
}

public static class Respuestas
{
    public static IResult Error(string mensaje, int codigo = 400) => Results.Json(new { error = mensaje }, statusCode: codigo);
}

public record EntregaDto(
    int Id, DateOnly Fecha, int Orden,
    int ClienteId, string Cliente, string Direccion, string? Telefono,
    int? ChoferId, string? Chofer, string Detalle, EstadoEntrega Estado,
    string? Observacion, string? Recibio, string? Hora, double? Lat, double? Lng,
    string Token, bool TieneFirma, bool TieneFoto)
{
    public static EntregaDto De(Entrega e) => new(
        e.Id, e.Fecha, e.Orden,
        e.ClienteId, e.Cliente?.Nombre ?? "", e.Cliente?.Direccion ?? "", e.Cliente?.Telefono,
        e.ChoferId, e.Chofer?.Nombre, e.Detalle, e.Estado,
        e.Observacion, e.RecibioNombre, Reloj.Hora(e.CerradaEn), e.Lat, e.Lng,
        e.Token, e.FirmaArchivo != null, e.FotoArchivo != null);
}
