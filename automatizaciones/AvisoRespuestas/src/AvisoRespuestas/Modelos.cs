namespace AvisoRespuestas;

/// <summary>Mail que llegó a la bandeja de entrada.</summary>
public sealed record MailEntrante(string Id, string ThreadId, string De, string Asunto, string Resumen);

/// <summary>Un mensaje de la conversación (hilo) con sus etiquetas de Gmail (INBOX, SENT, ...).</summary>
public sealed record MensajeHilo(string Id, IReadOnlyCollection<string> Etiquetas);

/// <summary>El aviso que se manda al celular.</summary>
public sealed record Aviso(string De, string Asunto, string Resumen, bool EsRebote, string Link)
{
    public string Texto =>
        (EsRebote ? "⚠️ Rebotó un mail tuyo" : $"📩 Te respondió {De}") +
        $"\nAsunto: {Asunto}" +
        (string.IsNullOrWhiteSpace(Resumen) ? "" : $"\n\"{Resumen}\"") +
        $"\n{Link}";
}
