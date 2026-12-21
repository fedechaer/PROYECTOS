using AvisoRespuestas;
using AvisoRespuestas.Gmail;
using AvisoRespuestas.Notificadores;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace AvisoRespuestas.Tests;

public class ProcesadorTests : IDisposable
{
    private readonly string _archivo = Path.Combine(Path.GetTempPath(), $"aviso-{Guid.NewGuid():N}.json");

    public void Dispose()
    {
        if (File.Exists(_archivo)) File.Delete(_archivo);
    }

    private sealed class GmailFalso : IGmailLector
    {
        public List<string> Ids { get; } = []; // del más nuevo al más viejo, como Gmail
        public Dictionary<string, MailEntrante> Mails { get; } = [];
        public Dictionary<string, List<MensajeHilo>> Hilos { get; } = [];

        public void Agregar(string id, string hilo, string de, bool yoEscribiAntes)
        {
            Ids.Insert(0, id);
            Mails[id] = new MailEntrante(id, hilo, de, "Asunto " + id, "texto " + id);
            Hilos[hilo] = yoEscribiAntes ? [new("env-" + id, ["SENT"]), new(id, ["INBOX"])] : [new(id, ["INBOX"])];
        }

        public Task<IReadOnlyList<string>> ListarIdsAsync(string consulta, CancellationToken ct) => Task.FromResult<IReadOnlyList<string>>(Ids.ToList());
        public Task<MailEntrante> LeerMailAsync(string id, CancellationToken ct) => Task.FromResult(Mails[id]);
        public Task<IReadOnlyList<MensajeHilo>> LeerHiloAsync(string threadId, CancellationToken ct) => Task.FromResult<IReadOnlyList<MensajeHilo>>(Hilos[threadId]);
    }

    private sealed class NotificadorFalso : INotificador
    {
        public string Nombre => "Falso";
        public List<Aviso> Enviados { get; } = [];
        public bool Fallar { get; set; }
        public Task EnviarAsync(Aviso aviso, CancellationToken ct)
        {
            if (Fallar) throw new HttpRequestException("sin internet");
            Enviados.Add(aviso);
            return Task.CompletedTask;
        }
    }

    private Procesador Crear(GmailFalso gmail, NotificadorFalso notif) =>
        new(gmail, [notif], new EstadoProcesados(_archivo), Options.Create(new AvisoOptions { ArchivoEstado = _archivo }),
            NullLogger<Procesador>.Instance);

    [Fact]
    public async Task La_primera_vez_no_avisa_lo_viejo()
    {
        var gmail = new GmailFalso();
        gmail.Agregar("viejo1", "h1", "Ana <ana@x.uy>", yoEscribiAntes: true);
        var notif = new NotificadorFalso();

        Assert.Equal(0, await Crear(gmail, notif).RevisarAsync(default));
        Assert.Empty(notif.Enviados);
    }

    [Fact]
    public async Task Avisa_solo_respuestas_nuevas_y_una_sola_vez()
    {
        var gmail = new GmailFalso();
        gmail.Agregar("viejo1", "h1", "Ana <ana@x.uy>", yoEscribiAntes: true);
        var notif = new NotificadorFalso();
        await Crear(gmail, notif).RevisarAsync(default); // inicializa

        gmail.Agregar("nuevo1", "h2", "Juan <juan@x.uy>", yoEscribiAntes: true);
        gmail.Agregar("promo", "h3", "Tienda <promo@x.com>", yoEscribiAntes: false);

        // Simula reinicio del programa: un Procesador nuevo que lee el estado del archivo.
        Assert.Equal(1, await Crear(gmail, notif).RevisarAsync(default));
        Assert.Equal(0, await Crear(gmail, notif).RevisarAsync(default));

        var aviso = Assert.Single(notif.Enviados);
        Assert.Equal("Juan <juan@x.uy>", aviso.De);
    }

    [Fact]
    public async Task Si_falla_el_envio_se_reintenta_en_la_proxima_revision()
    {
        var gmail = new GmailFalso();
        var notif = new NotificadorFalso();
        var procesador = Crear(gmail, notif);
        await procesador.RevisarAsync(default); // inicializa vacío

        gmail.Agregar("nuevo1", "h2", "Juan <juan@x.uy>", yoEscribiAntes: true);
        notif.Fallar = true;
        await Assert.ThrowsAsync<HttpRequestException>(() => procesador.RevisarAsync(default));

        notif.Fallar = false;
        Assert.Equal(1, await procesador.RevisarAsync(default));
        Assert.Single(notif.Enviados);
    }
}
