using System.Globalization;
using System.Security.Claims;
using System.Text;
using System.Text.RegularExpressions;
using Entregas.Api.Datos;
using Microsoft.AspNetCore.Identity;

namespace Entregas.Api;

/// <summary>Empresa y usuario de la request actual (salen de la cookie de sesión).</summary>
public interface ITenant
{
    int EmpresaId { get; }
    int UsuarioId { get; }
    string Nombre { get; }
}

public class TenantDesdeSesion(IHttpContextAccessor acc) : ITenant
{
    ClaimsPrincipal? Usuario => acc.HttpContext?.User;
    public int EmpresaId => int.TryParse(Usuario?.FindFirstValue("empresa"), out var v) ? v : 0;
    public int UsuarioId => int.TryParse(Usuario?.FindFirstValue(ClaimTypes.NameIdentifier), out var v) ? v : 0;
    public string Nombre => Usuario?.FindFirstValue(ClaimTypes.Name) ?? "Sistema";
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

    /// <summary>Guarda con nombre único: si una entrega se reabre y se vuelve a cerrar, la firma anterior no se pisa.</summary>
    public async Task<string> GuardarAsync(int empresaId, string nombreBase, IFormFile archivo)
    {
        var nombre = $"{nombreBase}-{Guid.NewGuid().ToString("N")[..8]}{Extensiones[archivo.ContentType]}";
        var relativo = Path.Combine(empresaId.ToString(), nombre);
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

    public static DateTime ALocal(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Zona);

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

/// <summary>Dato inválido que manda el usuario: se responde 400 con el mensaje (ver middleware en Program.cs).</summary>
public class ValidacionException(string mensaje) : Exception(mensaje);

/// <summary>Validaciones comunes. Cada una devuelve el valor limpio o tira ValidacionException.</summary>
public static partial class Validar
{
    public const int Nombre = 100, Direccion = 200, Detalle = 300, Observacion = 500, Equipo = 150, Trabajo = 1000, Notas = 500;
    public const int MaxFotos = 8;

    public static string Requerido(string? valor, string campo, int max)
    {
        valor = valor?.Trim();
        if (string.IsNullOrEmpty(valor)) throw new ValidacionException($"Falta {campo}");
        return Largo(valor, campo, max);
    }

    public static string? Opcional(string? valor, string campo, int max)
    {
        valor = valor?.Trim();
        return string.IsNullOrEmpty(valor) ? null : Largo(valor, campo, max);
    }

    static string Largo(string valor, string campo, int max) => valor.Length <= max
        ? valor
        : throw new ValidacionException($"{char.ToUpper(campo[0])}{campo[1..]} no puede superar los {max} caracteres");

    public static string Email(string? valor)
    {
        var e = (valor ?? "").Trim().ToLowerInvariant();
        if (e.Length > 150 || !RegexEmail().IsMatch(e)) throw new ValidacionException("Email inválido");
        return e;
    }

    public static string Clave(string? valor) => (valor ?? "").Length is >= 6 and <= 100
        ? valor!
        : throw new ValidacionException("La contraseña tiene que tener entre 6 y 100 caracteres");

    /// <summary>Teléfono uruguayo: celular 09X XXX XXX, fijo 2XXX XXXX / 4XXX XXXX, o con 598 adelante.</summary>
    public static string? Telefono(string? valor)
    {
        valor = valor?.Trim();
        if (string.IsNullOrEmpty(valor)) return null;
        var d = new string(valor.Where(char.IsDigit).ToArray());
        if (d.StartsWith("598")) d = "0" + d[3..];
        if (d.Length == 8 && d[0] is '2' or '4') d = "0" + d; // fijo sin el 0 → lo dejamos igual de largo que un celular
        var ok = d.Length == 9 && d[0] == '0' && d[1] is '9' or '2' or '4';
        if (!ok || valor.Length > 30) throw new ValidacionException("Teléfono inválido (ej: 099 123 456 o 2600 1234)");
        return valor;
    }

    public static DateOnly Fecha(DateOnly? fecha)
    {
        var f = fecha ?? Reloj.Hoy;
        if (Math.Abs(f.DayNumber - Reloj.Hoy.DayNumber) > 366)
            throw new ValidacionException("La fecha tiene que estar dentro del último año o del próximo");
        return f;
    }

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex RegexEmail();
}

/// <summary>Para comparar datos que vienen escritos de mil formas (planillas viejas).</summary>
public static class Normalizar
{
    /// <summary>"María  RODRÍGUEZ " → "maria rodriguez"</summary>
    public static string Texto(string? s)
    {
        var d = (s ?? "").Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(d.Length);
        var espacio = false;
        foreach (var c in d)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            if (char.IsWhiteSpace(c) || c is '.' or ',') { espacio = sb.Length > 0; continue; }
            if (espacio) { sb.Append(' '); espacio = false; }
            sb.Append(c);
        }
        return sb.ToString();
    }

    /// <summary>Últimos 8 dígitos: "099 123 456", "+598 99123456" y "99123456" dan lo mismo.</summary>
    public static string? Telefono(string? s)
    {
        var d = new string((s ?? "").Where(char.IsDigit).ToArray());
        return d.Length < 8 ? null : d[^8..];
    }
}

/// <summary>Colores y tipografías permitidos para personalizar cada empresa.</summary>
public static partial class Marca
{
    public const string ColorPorDefecto = "#0f6e5c";
    public const string FuentePorDefecto = "Sistema";

    /// <summary>Nombre → si hay que cargarla de Google Fonts. "Sistema" usa la del celular/PC.</summary>
    public static readonly string[] Fuentes = ["Sistema", "Inter", "Roboto", "Open Sans", "Lato", "Montserrat", "Poppins", "Nunito", "Merriweather"];

    public static readonly string[] Encabezados = ["Oscuro", "Color", "Claro"];
    public static readonly string[] Bordes = ["Redondeados", "Rectos"];

    public static string Opcion(string? valor, string[] opciones, string campo) =>
        opciones.FirstOrDefault(f => f.Equals(valor?.Trim(), StringComparison.OrdinalIgnoreCase))
        ?? throw new ValidacionException($"{campo} no disponible");

    public static string Color(string? valor)
    {
        var c = (valor ?? "").Trim().ToLowerInvariant();
        return RegexColor().IsMatch(c) ? c : throw new ValidacionException("El color tiene que ser tipo #0f6e5c");
    }

    public static string Fuente(string? valor) =>
        Fuentes.FirstOrDefault(f => f.Equals(valor?.Trim(), StringComparison.OrdinalIgnoreCase))
        ?? throw new ValidacionException("Tipografía no disponible");

    [GeneratedRegex("^#[0-9a-f]{6}$")]
    private static partial Regex RegexColor();
}

public static class Respuestas
{
    public static IResult Error(string mensaje, int codigo = 400) => Results.Json(new { error = mensaje }, statusCode: codigo);
}

public record FotoDto(int Id, TipoFoto Tipo);

public record EntregaDto(
    int Id, DateOnly Fecha, int Orden,
    int ClienteId, string Cliente, string Direccion, string? Telefono,
    int? ChoferId, string? Chofer, string Detalle, EstadoEntrega Estado,
    string? Observacion, string? Recibio, string? Hora, double? Lat, double? Lng,
    string Token, bool TieneFirma, bool TieneFoto, bool Corregida,
    string? Equipo, string? Trabajo, DateOnly? GarantiaHasta, bool Historica, IEnumerable<FotoDto> Fotos)
{
    /// <summary>Para que salgan las fotos, la consulta tiene que incluir e.Fotos.</summary>
    public static EntregaDto De(Entrega e)
    {
        var fotos = e.Fotos.Where(f => f.Vigente).OrderBy(f => f.Tipo).ThenBy(f => f.Id).Select(f => new FotoDto(f.Id, f.Tipo)).ToList();
        return new(
            e.Id, e.Fecha, e.Orden,
            e.ClienteId, e.Cliente?.Nombre ?? "", e.Cliente?.Direccion ?? "", e.Cliente?.Telefono,
            e.ChoferId, e.Chofer?.Nombre, e.Detalle, e.Estado,
            e.Observacion, e.RecibioNombre, Reloj.Hora(e.CerradaEn), e.Lat, e.Lng,
            e.Token, e.FirmaArchivo != null, fotos.Count > 0, e.Corregida,
            e.Equipo, e.TrabajoRealizado, e.GarantiaHasta, e.Historica, fotos);
    }
}

public static class Acciones
{
    public const string Creada = "Creada";
    public const string Importada = "Importada";
    public const string Asignada = "Chofer asignado";
    public const string Editada = "Editada";
    public const string Ordenada = "Orden cambiado";
    public const string Cerrada = "Cerrada";
    public const string Reabierta = "Reabierta";
    public const string Historial = "Importada de la planilla";
}
