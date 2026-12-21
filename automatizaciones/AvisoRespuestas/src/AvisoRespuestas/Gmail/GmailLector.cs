using Google.Apis.Auth.OAuth2;
using Google.Apis.Gmail.v1;
using Google.Apis.Services;
using Google.Apis.Util.Store;
using Microsoft.Extensions.Options;

namespace AvisoRespuestas.Gmail;

public sealed class GmailOptions
{
    /// <summary>Ruta al JSON del cliente OAuth "App de escritorio" (descargado de Google Cloud). Fuera del repo.</summary>
    public string CredencialesPath { get; set; } = "";

    /// <summary>Carpeta donde se guarda el token después de iniciar sesión la primera vez.</summary>
    public string CarpetaToken { get; set; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AvisoRespuestas", "token");
}

/// <summary>Lee Gmail con permiso de SOLO LECTURA (gmail.readonly).</summary>
public sealed class GmailLector(IOptions<GmailOptions> opciones) : IGmailLector, IDisposable
{
    private readonly SemaphoreSlim _init = new(1, 1);
    private GmailService? _servicio;

    private async Task<GmailService> ServicioAsync(CancellationToken ct)
    {
        if (_servicio is not null) return _servicio;
        await _init.WaitAsync(ct);
        try
        {
            if (_servicio is not null) return _servicio;
            var o = opciones.Value;
            if (string.IsNullOrWhiteSpace(o.CredencialesPath) || !File.Exists(o.CredencialesPath))
                throw new InvalidOperationException(
                    "Falta el archivo de credenciales de Google. Configurá Gmail:CredencialesPath (ver README).");

            var secretos = (await GoogleClientSecrets.FromFileAsync(o.CredencialesPath, ct)).Secrets;
            // La primera vez abre el navegador para iniciar sesión; después usa el token guardado.
            var credencial = await GoogleWebAuthorizationBroker.AuthorizeAsync(
                secretos, [GmailService.Scope.GmailReadonly], "yo", ct, new FileDataStore(o.CarpetaToken, true));

            _servicio = new GmailService(new BaseClientService.Initializer
            {
                HttpClientInitializer = credencial,
                ApplicationName = "AvisoRespuestas",
            });
            return _servicio;
        }
        finally { _init.Release(); }
    }

    public async Task<IReadOnlyList<string>> ListarIdsAsync(string consulta, CancellationToken ct)
    {
        var s = await ServicioAsync(ct);
        var pedido = s.Users.Messages.List("me");
        pedido.Q = consulta;
        pedido.MaxResults = 50;
        var r = await pedido.ExecuteAsync(ct);
        return r.Messages?.Select(m => m.Id).ToList() ?? [];
    }

    public async Task<MailEntrante> LeerMailAsync(string id, CancellationToken ct)
    {
        var s = await ServicioAsync(ct);
        var pedido = s.Users.Messages.Get("me", id);
        pedido.Format = UsersResource.MessagesResource.GetRequest.FormatEnum.Metadata;
        pedido.MetadataHeaders = new Google.Apis.Util.Repeatable<string>(["From", "Subject"]);
        var m = await pedido.ExecuteAsync(ct);
        string Encabezado(string nombre) =>
            m.Payload?.Headers?.FirstOrDefault(h => h.Name.Equals(nombre, StringComparison.OrdinalIgnoreCase))?.Value ?? "";
        return new MailEntrante(m.Id, m.ThreadId, Encabezado("From"), Encabezado("Subject"), m.Snippet ?? "");
    }

    public async Task<IReadOnlyList<MensajeHilo>> LeerHiloAsync(string threadId, CancellationToken ct)
    {
        var s = await ServicioAsync(ct);
        var pedido = s.Users.Threads.Get("me", threadId);
        pedido.Format = UsersResource.ThreadsResource.GetRequest.FormatEnum.Minimal;
        var h = await pedido.ExecuteAsync(ct);
        return h.Messages?.Select(m => new MensajeHilo(m.Id, (IReadOnlyCollection<string>?)m.LabelIds?.ToList() ?? [])).ToList() ?? [];
    }

    public void Dispose()
    {
        _servicio?.Dispose();
        _init.Dispose();
    }
}
