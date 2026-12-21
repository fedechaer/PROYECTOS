namespace AvisoRespuestas.Gmail;

/// <summary>Lo mínimo que necesitamos de Gmail (separado para poder probar sin Google).</summary>
public interface IGmailLector
{
    Task<IReadOnlyList<string>> ListarIdsAsync(string consulta, CancellationToken ct);
    Task<MailEntrante> LeerMailAsync(string id, CancellationToken ct);
    Task<IReadOnlyList<MensajeHilo>> LeerHiloAsync(string threadId, CancellationToken ct);
}
