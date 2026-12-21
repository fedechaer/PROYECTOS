using System.Net.Http.Json;
using Microsoft.Extensions.Options;

namespace AvisoRespuestas.Notificadores;

public sealed class TelegramOptions
{
    public string BotToken { get; set; } = "";
    public string ChatId { get; set; } = "";
    public bool Configurado => !string.IsNullOrWhiteSpace(BotToken) && !string.IsNullOrWhiteSpace(ChatId);
}

/// <summary>Aviso gratis por Telegram (API de bots).</summary>
public sealed class TelegramNotificador(HttpClient http, IOptions<TelegramOptions> opciones) : INotificador
{
    public string Nombre => "Telegram";

    public async Task EnviarAsync(Aviso aviso, CancellationToken ct)
    {
        var o = opciones.Value;
        var r = await http.PostAsJsonAsync(
            $"https://api.telegram.org/bot{o.BotToken}/sendMessage",
            new { chat_id = o.ChatId, text = aviso.Texto, disable_web_page_preview = true }, ct);
        if (!r.IsSuccessStatusCode)
            throw new HttpRequestException($"Telegram respondió {(int)r.StatusCode}: {await r.Content.ReadAsStringAsync(ct)}");
    }
}
