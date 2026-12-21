using System.Net;
using System.Text.RegularExpressions;

namespace AvisoRespuestas;

/// <summary>
/// La regla: avisar solo si el mail llega en una conversación donde yo mandé algo antes.
/// Así se filtran newsletters, alertas y promociones, y se detecta la respuesta aunque
/// venga de otra casilla (por ejemplo info@ → nombre@gmail.com).
/// </summary>
public static partial class ReglaRespuesta
{
    public const int LargoResumen = 200;

    public static Aviso? Evaluar(MailEntrante mail, IReadOnlyList<MensajeHilo> hilo)
    {
        var yoEscribi = hilo.Any(m => m.Id != mail.Id && m.Etiquetas.Contains("SENT"));
        if (!yoEscribi) return null;

        var de = string.IsNullOrWhiteSpace(mail.De) ? "(remitente desconocido)" : mail.De.Trim();
        var asunto = string.IsNullOrWhiteSpace(mail.Asunto) ? "(sin asunto)" : mail.Asunto.Trim();
        var resumen = Espacios().Replace(WebUtility.HtmlDecode(mail.Resumen ?? ""), " ").Trim();
        if (resumen.Length > LargoResumen) resumen = resumen[..LargoResumen] + "…";
        var rebote = Rebote().IsMatch(de);

        return new Aviso(de, asunto, resumen, rebote, $"https://mail.google.com/mail/u/0/#all/{mail.ThreadId}");
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Espacios();

    [GeneratedRegex("mailer-daemon|postmaster|mail delivery", RegexOptions.IgnoreCase)]
    private static partial Regex Rebote();
}
