using System.Net;
using System.Text.Json;
using AvisoRespuestas;
using AvisoRespuestas.Notificadores;
using Microsoft.Extensions.Options;

namespace AvisoRespuestas.Tests;

public class NotificadoresTests
{
    private sealed class HandlerFalso(HttpStatusCode codigo = HttpStatusCode.OK) : HttpMessageHandler
    {
        public HttpRequestMessage? Pedido { get; private set; }
        public string Cuerpo { get; private set; } = "";
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Pedido = request;
            Cuerpo = request.Content is null ? "" : await request.Content.ReadAsStringAsync(ct);
            return new HttpResponseMessage(codigo) { Content = new StringContent("{\"error\":\"x\"}") };
        }
    }

    private static readonly Aviso Ejemplo = new("Juan <juan@x.uy>", "Re:\nConsulta", "Hola", false, "https://mail.google.com/mail/u/0/#all/t1");

    [Fact]
    public async Task Telegram_manda_el_texto_al_chat()
    {
        var h = new HandlerFalso();
        var n = new TelegramNotificador(new HttpClient(h), Options.Create(new TelegramOptions { BotToken = "TOKEN", ChatId = "42" }));

        await n.EnviarAsync(Ejemplo, default);

        Assert.Equal("https://api.telegram.org/botTOKEN/sendMessage", h.Pedido!.RequestUri!.ToString());
        var json = JsonDocument.Parse(h.Cuerpo).RootElement;
        Assert.Equal("42", json.GetProperty("chat_id").GetString());
        Assert.Equal(Ejemplo.Texto, json.GetProperty("text").GetString());
    }

    [Fact]
    public async Task Telegram_con_error_lanza_excepcion_sin_mostrar_el_token()
    {
        var h = new HandlerFalso(HttpStatusCode.Unauthorized);
        var n = new TelegramNotificador(new HttpClient(h), Options.Create(new TelegramOptions { BotToken = "SECRETO", ChatId = "42" }));

        var ex = await Assert.ThrowsAsync<HttpRequestException>(() => n.EnviarAsync(Ejemplo, default));
        Assert.DoesNotContain("SECRETO", ex.Message);
    }

    [Fact]
    public async Task WhatsApp_usa_la_plantilla_con_parametros_limpios()
    {
        var h = new HandlerFalso();
        var n = new WhatsAppNotificador(new HttpClient(h), Options.Create(new WhatsAppOptions
        {
            Token = "TOKEN", PhoneNumberId = "123", Destino = "59899123456",
        }));

        await n.EnviarAsync(Ejemplo, default);

        Assert.Equal("https://graph.facebook.com/v21.0/123/messages", h.Pedido!.RequestUri!.ToString());
        Assert.Equal("Bearer", h.Pedido.Headers.Authorization!.Scheme);
        var json = JsonDocument.Parse(h.Cuerpo).RootElement;
        Assert.Equal("59899123456", json.GetProperty("to").GetString());
        var plantilla = json.GetProperty("template");
        Assert.Equal("aviso_mail", plantilla.GetProperty("name").GetString());
        var parametros = plantilla.GetProperty("components")[0].GetProperty("parameters");
        Assert.Equal("Juan <juan@x.uy>", parametros[0].GetProperty("text").GetString());
        Assert.Equal("Re: Consulta", parametros[1].GetProperty("text").GetString()); // sin salto de línea
    }

    [Theory]
    [InlineData("  a \n\t b  ", "a b")]
    [InlineData("", "-")]
    public void ParaPlantilla_limpia_espacios(string entrada, string esperado) =>
        Assert.Equal(esperado, WhatsAppNotificador.ParaPlantilla(entrada));
}
