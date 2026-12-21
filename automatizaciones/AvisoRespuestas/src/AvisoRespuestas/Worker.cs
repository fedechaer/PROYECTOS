using Microsoft.Extensions.Options;

namespace AvisoRespuestas;

public sealed class Worker(Procesador procesador, IOptions<AvisoOptions> opciones, ILogger<Worker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var intervalo = TimeSpan.FromSeconds(Math.Max(15, opciones.Value.IntervaloSegundos));
        log.LogInformation("Revisando Gmail cada {Segundos} s.", intervalo.TotalSeconds);
        using var timer = new PeriodicTimer(intervalo);
        do
        {
            try
            {
                await procesador.RevisarAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                // Un error (sin internet, token vencido, Telegram caído) no frena el servicio: reintenta en la próxima vuelta.
                log.LogError(ex, "Falló la revisión; se reintenta en {Segundos} s.", intervalo.TotalSeconds);
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
