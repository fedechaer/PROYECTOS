using System.IO.Compression;
using Entregas.Api.Datos;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Entregas.Api;

/// <summary>
/// Respaldo diario de cada base (central y una por empresa) en datos/respaldos/{carpeta}/AAAA-MM-DD.db.
/// Se guardan los últimos Respaldos:Dias (14 por defecto). Para tenerlos fuera del servidor, sincronizar la
/// carpeta datos/respaldos (y datos/empresas/*/archivos) con la nube, por ejemplo con rclone.
/// </summary>
public class Respaldos(Almacen almacen, IDbContextFactory<CentralDb> central, IConfiguration cfg, ILogger<Respaldos> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        if (!cfg.GetValue("Respaldos:Activo", true)) return;
        var hora = cfg.GetValue("Respaldos:Hora", 3);
        while (!ct.IsCancellationRequested)
        {
            var ahora = Reloj.Ahora;
            var proximo = ahora.Date.AddHours(hora);
            if (proximo <= ahora) proximo = proximo.AddDays(1);
            try { await Task.Delay(proximo - ahora, ct); } catch (TaskCanceledException) { return; }
            try { await RespaldarTodoAsync(); }
            catch (Exception ex) { log.LogError(ex, "Falló el respaldo diario"); }
        }
    }

    public async Task RespaldarTodoAsync()
    {
        var dias = cfg.GetValue("Respaldos:Dias", 14);
        var fecha = Reloj.Hoy.ToString("yyyy-MM-dd");
        Copiar(Path.Combine(almacen.Raiz, "central.db"), Path.Combine(almacen.CarpetaRespaldos("_central"), $"{fecha}.db"));
        await using var c = await central.CreateDbContextAsync();
        foreach (var e in await c.Empresas.Select(e => new { e.Carpeta, e.Ambiente }).ToListAsync())
        {
            var clave = Almacen.Clave(e.Carpeta, e.Ambiente); // la base que está usando hoy
            var origen = almacen.BaseEmpresa(clave);
            if (File.Exists(origen)) Copiar(origen, Path.Combine(almacen.CarpetaRespaldos(clave), $"{fecha}.db"));
        }
        // Borra los viejos (de producción y de prueba).
        foreach (var raiz in new[] { almacen.Raiz, almacen.RaizPrueba }.Distinct().Select(r => Path.Combine(r, "respaldos")).Where(Directory.Exists))
            foreach (var f in Directory.EnumerateFiles(raiz, "*.db", SearchOption.AllDirectories)
                         .Where(f => File.GetCreationTimeUtc(f) < DateTime.UtcNow.AddDays(-dias)))
                File.Delete(f);
        log.LogInformation("Respaldo diario listo ({Fecha})", fecha);
    }

    /// <summary>Copia consistente de una base SQLite aunque se esté usando.</summary>
    public static void Copiar(string origen, string destino)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(destino)!);
        if (File.Exists(destino)) File.Delete(destino);
        using var o = new SqliteConnection($"Data Source={origen};Mode=ReadOnly;Pooling=False");
        using var d = new SqliteConnection($"Data Source={destino};Pooling=False");
        o.Open();
        d.Open();
        o.BackupDatabase(d);
    }

    /// <summary>ZIP con todo lo de una empresa (su base y sus archivos): para entregarle los datos o guardarlo aparte.</summary>
    public static byte[] ZipDeEmpresa(Almacen almacen, string carpeta)
    {
        var temp = Path.Combine(Path.GetTempPath(), $"respaldo-{Guid.NewGuid():N}.db");
        try
        {
            Copiar(almacen.BaseEmpresa(carpeta), temp);
            using var ms = new MemoryStream();
            using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, true))
            {
                zip.CreateEntryFromFile(temp, "datos.db");
                var archivos = Path.Combine(almacen.CarpetaEmpresa(carpeta), "archivos");
                if (Directory.Exists(archivos))
                    foreach (var f in Directory.EnumerateFiles(archivos))
                        zip.CreateEntryFromFile(f, $"archivos/{Path.GetFileName(f)}");
            }
            return ms.ToArray();
        }
        finally { File.Delete(temp); }
    }
}
