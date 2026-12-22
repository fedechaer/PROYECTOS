using System.Globalization;
using Entregas.Api.Datos;
using Entregas.Api.Endpoints;

namespace Entregas.Api;

/// <summary>Reglas de la configuración a medida de cada empresa: campos propios y vocabulario.</summary>
public static class Configuracion
{
    public const int MaxCampos = 20, LargoValor = 300;

    /// <summary>Palabras que cada empresa puede renombrar (ej: "visita" → "orden de trabajo").</summary>
    public static readonly string[] ClavesVocabulario =
        ["entrega", "entregas", "chofer", "choferes", "agenda", "detalle", "comprobante", "Entregado", "Parcial", "Rechazado"];

    static readonly Dictionary<(Rubro, EstadoEntrega), string> Estados = new()
    {
        [(Rubro.ServicioTecnico, EstadoEntrega.Entregado)] = "Terminado",
        [(Rubro.ServicioTecnico, EstadoEntrega.Parcial)] = "Queda pendiente",
        [(Rubro.ServicioTecnico, EstadoEntrega.Rechazado)] = "No se pudo",
    };

    /// <summary>Cómo llama la empresa a un estado (para el Excel).</summary>
    public static string Estado(Empresa emp, EstadoEntrega e) =>
        emp.Vocabulario.TryGetValue(e.ToString(), out var v) ? v
        : Estados.TryGetValue((emp.Rubro, e), out var d) ? d : e.ToString();

    public static string Palabra(Empresa emp, string clave, string reparto, string servicio) =>
        emp.Vocabulario.TryGetValue(clave, out var v) ? v : emp.Rubro == Rubro.ServicioTecnico ? servicio : reparto;

    /// <summary>
    /// Lee y valida los campos propios de un momento (alta o cierre). Devuelve los valores ya normalizados
    /// (números con punto, Sí/No, la opción tal cual está escrita en la lista, fechas AAAA-MM-DD).
    /// </summary>
    public static Dictionary<string, string> LeerExtras(IEnumerable<CampoExtra> campos, MomentoCampo momento,
        Func<string, string?> leer, bool exigirObligatorios, Dictionary<string, string>? previos = null)
    {
        var r = new Dictionary<string, string>(previos ?? []);
        foreach (var c in campos.Where(c => c.Momento == momento))
        {
            var v = leer(c.Clave)?.Trim();
            if (string.IsNullOrEmpty(v))
            {
                r.Remove(c.Clave);
                if (c.Obligatorio && exigirObligatorios) throw new ValidacionException($"Falta: {c.Nombre}");
                continue;
            }
            if (v.Length > LargoValor) throw new ValidacionException($"{c.Nombre}: máximo {LargoValor} caracteres");
            r[c.Clave] = c.Tipo switch
            {
                TipoCampo.Numero => decimal.TryParse(v.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var n)
                    ? n.ToString(CultureInfo.InvariantCulture) : throw new ValidacionException($"{c.Nombre}: tiene que ser un número"),
                TipoCampo.SiNo => Normalizar.Texto(v) switch
                {
                    "si" or "true" or "1" or "s" => "Sí",
                    "no" or "false" or "0" or "n" => "No",
                    _ => throw new ValidacionException($"{c.Nombre}: Sí o No"),
                },
                TipoCampo.Lista => c.Opciones.FirstOrDefault(o => Normalizar.Texto(o) == Normalizar.Texto(v))
                    ?? throw new ValidacionException($"{c.Nombre}: elegí una de las opciones"),
                TipoCampo.Fecha => ImportarHistorial.ParsearFecha(v)?.ToString("yyyy-MM-dd")
                    ?? throw new ValidacionException($"{c.Nombre}: fecha inválida"),
                _ => v,
            };
        }
        return r;
    }

    /// <summary>Valida la lista de campos que arma el súper administrador y les pone una clave fija.</summary>
    public static List<CampoExtra> ValidarCampos(List<CampoExtra>? campos, List<CampoExtra> anteriores)
    {
        campos ??= [];
        if (campos.Count > MaxCampos) throw new ValidacionException($"Máximo {MaxCampos} campos propios");
        var claves = new HashSet<string>();
        foreach (var c in campos)
        {
            c.Nombre = Validar.Requerido(c.Nombre, "el nombre del campo", 60);
            // La clave no cambia aunque se renombre el campo (así no se pierden los valores ya cargados).
            if (string.IsNullOrWhiteSpace(c.Clave) || !anteriores.Any(a => a.Clave == c.Clave))
                c.Clave = Almacen.NombreCarpeta(c.Nombre).Replace('-', '_');
            var baseClave = c.Clave;
            for (var i = 2; !claves.Add(c.Clave); i++) c.Clave = $"{baseClave}_{i}";
            c.Opciones = (c.Opciones ?? []).Select(o => o.Trim()).Where(o => o.Length > 0).Distinct().Take(30).ToList();
            if (c.Tipo == TipoCampo.Lista && c.Opciones.Count == 0) throw new ValidacionException($"{c.Nombre}: la lista necesita opciones");
            if (c.Tipo != TipoCampo.Lista) c.Opciones = [];
        }
        return campos;
    }

    public static Dictionary<string, string> ValidarVocabulario(Dictionary<string, string>? v)
    {
        var r = new Dictionary<string, string>();
        foreach (var (k, valor) in v ?? [])
        {
            // Se acepta "entregado" o "Entregado" (los clientes JSON suelen pasar las claves a camelCase).
            var clave = ClavesVocabulario.FirstOrDefault(c => c == k) ?? ClavesVocabulario.FirstOrDefault(c => string.Equals(c, k, StringComparison.OrdinalIgnoreCase))
                ?? throw new ValidacionException($"Palabra no configurable: {k}");
            var t = valor?.Trim();
            if (string.IsNullOrEmpty(t)) continue;
            if (t.Length > 40) throw new ValidacionException($"\"{k}\": máximo 40 caracteres");
            r[clave] = t;
        }
        return r;
    }
}
