namespace AvisoRespuestas.Notificadores;

public interface INotificador
{
    string Nombre { get; }
    Task EnviarAsync(Aviso aviso, CancellationToken ct);
}

/// <summary>Se usa si no configuraste Telegram ni WhatsApp: el aviso sale solo en el log.</summary>
public sealed class ConsolaNotificador(ILogger<ConsolaNotificador> log) : INotificador
{
    public string Nombre => "Consola";
    public Task EnviarAsync(Aviso aviso, CancellationToken ct)
    {
        log.LogInformation("AVISO\n{Texto}", aviso.Texto);
        return Task.CompletedTask;
    }
}
