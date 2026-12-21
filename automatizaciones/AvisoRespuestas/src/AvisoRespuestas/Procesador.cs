using AvisoRespuestas.Gmail;
using AvisoRespuestas.Notificadores;
using Microsoft.Extensions.Options;

namespace AvisoRespuestas;

public sealed class AvisoOptions
{
    public int IntervaloSegundos { get; set; } = 60;
    /// <summary>Mails de la bandeja de entrada que no mandé yo, de los últimos 2 días.</summary>
    public string Consulta { get; set; } = "in:inbox -from:me newer_than:2d";
    public string ArchivoEstado { get; set; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AvisoRespuestas", "procesados.json");
}

/// <summary>Una revisión: lista mails nuevos, aplica la regla y avisa.</summary>
public sealed class Procesador(
    IGmailLector gmail,
    IEnumerable<INotificador> notificadores,
    EstadoProcesados estado,
    IOptions<AvisoOptions> opciones,
    ILogger<Procesador> log)
{
    public async Task<int> RevisarAsync(CancellationToken ct)
    {
        var ids = await gmail.ListarIdsAsync(opciones.Value.Consulta, ct);

        // Primera vez: marcar lo que ya está en la bandeja, para no mandarte 50 avisos viejos de golpe.
        if (!estado.Inicializado)
        {
            foreach (var id in ids) estado.Marcar(id);
            estado.MarcarInicializado();
            estado.Guardar();
            log.LogInformation("Primera revisión: {Cantidad} mails existentes marcados como vistos (sin aviso).", ids.Count);
            return 0;
        }

        var avisos = 0;
        // Gmail devuelve del más nuevo al más viejo: los procesamos en orden de llegada.
        foreach (var id in ids.Reverse())
        {
            if (estado.YaProcesado(id)) continue;

            var mail = await gmail.LeerMailAsync(id, ct);
            var hilo = await gmail.LeerHiloAsync(mail.ThreadId, ct);
            var aviso = ReglaRespuesta.Evaluar(mail, hilo);

            if (aviso is not null)
            {
                // Si falla el envío, se corta acá y NO se marca: se reintenta en la próxima revisión.
                foreach (var n in notificadores) await n.EnviarAsync(aviso, ct);
                avisos++;
                log.LogInformation("Aviso enviado: {De} / {Asunto}", aviso.De, aviso.Asunto);
            }

            estado.Marcar(id);
            estado.Guardar();
        }
        return avisos;
    }
}
