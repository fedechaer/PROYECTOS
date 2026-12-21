using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;

namespace AvisoRespuestas.Notificadores;

public sealed class WhatsAppOptions
{
    public string Token { get; set; } = "";
    public string PhoneNumberId { get; set; } = "";
    /// <summary>Tu celular en formato internacional sin "+" ni espacios, por ejemplo 59899123456.</summary>
    public string Destino { get; set; } = "";
    /// <summary>Plantilla aprobada en Meta. Cuerpo sugerido: "Tenés un mail nuevo de {{1}}. Asunto: {{2}}".</summary>
    public string Plantilla { get; set; } = "aviso_mail";
    public string Idioma { get; set; } = "es";
    public string VersionApi { get; set; } = "v21.0";
    public bool Configurado =>
        !string.IsNullOrWhiteSpace(Token) && !string.IsNullOrWhiteSpace(PhoneNumberId) && !string.IsNullOrWhiteSpace(Destino);
}

/// <summary>
/// Aviso por la API oficial de WhatsApp (Meta). Como el mensaje lo inicia el sistema,
/// Meta exige una plantilla aprobada (categoría Utilidad), con costo por mensaje.
/// </summary>
public sealed partial class WhatsAppNotificador(HttpClient http, IOptions<WhatsAppOptions> opciones) : INotificador
{
    public string Nombre => "WhatsApp";

    public async Task EnviarAsync(Aviso aviso, CancellationToken ct)
    {
        var o = opciones.Value;
        var de = aviso.EsRebote ? "Rebote: " + aviso.De : aviso.De;
        var cuerpo = new
        {
            messaging_product = "whatsapp",
            to = o.Destino,
            type = "template",
            template = new
            {
                name = o.Plantilla,
                language = new { code = o.Idioma },
                components = new[]
                {
                    new
                    {
                        type = "body",
                        parameters = new[]
                        {
                            new { type = "text", text = ParaPlantilla(de) },
                            new { type = "text", text = ParaPlantilla(aviso.Asunto) },
                        },
                    },
                },
            },
        };

        using var pedido = new HttpRequestMessage(HttpMethod.Post,
            $"https://graph.facebook.com/{o.VersionApi}/{o.PhoneNumberId}/messages")
        {
            Content = JsonContent.Create(cuerpo),
        };
        pedido.Headers.Authorization = new AuthenticationHeaderValue("Bearer", o.Token);
        var r = await http.SendAsync(pedido, ct);
        if (!r.IsSuccessStatusCode)
            throw new HttpRequestException($"WhatsApp respondió {(int)r.StatusCode}: {await r.Content.ReadAsStringAsync(ct)}");
    }

    /// <summary>Meta rechaza parámetros de plantilla con saltos de línea, tabs o muchos espacios seguidos.</summary>
    public static string ParaPlantilla(string texto)
    {
        var limpio = Blancos().Replace(texto ?? "", " ").Trim();
        if (limpio.Length == 0) limpio = "-";
        return limpio.Length > 200 ? limpio[..200] + "…" : limpio;
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Blancos();
}
