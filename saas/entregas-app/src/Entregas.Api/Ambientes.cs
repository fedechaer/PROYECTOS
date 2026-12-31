using Entregas.Api.Datos;
using Microsoft.EntityFrameworkCore;

namespace Entregas.Api;

/// <summary>
/// Qué se lleva una empresa de la base de prueba a la de producción.
/// Base (lo normal): usuarios, clientes y el historial importado de su planilla; lo que cargaron probando se queda en prueba.
/// Todo: también las visitas/entregas hechas en la prueba, con sus fotos y firmas.
/// Usuarios: solo los usuarios (arrancan de cero con clientes e historial).
/// </summary>
public enum Conservar { Base, Todo, Usuarios }

/// <summary>
/// Pasar una empresa de prueba a producción. La base de prueba NO se borra (queda para consultar o como respaldo).
/// Se copia el archivo entero y después se limpia lo que no corresponde: así los usuarios conservan su Id y el
/// índice de logins de la base central sigue sirviendo sin tocarlo.
/// </summary>
public class Ambientes(Almacen almacen, FabricaDb fabrica, ILogger<Ambientes> log)
{
    public async Task<string?> PasarAProduccionAsync(CentralDb central, Empresa e, Conservar conservar)
    {
        if (e.Ambiente == Ambiente.Produccion) return "La empresa ya está en producción";

        var clavePrueba = Almacen.Clave(e.Carpeta, Ambiente.Prueba);
        var claveProd = Almacen.Clave(e.Carpeta, Ambiente.Produccion);
        using (fabrica.AbrirClave(e.Id, clavePrueba)) { } // que exista y esté al día

        var origen = almacen.BaseEmpresa(clavePrueba);
        var destino = almacen.BaseEmpresa(claveProd);
        if (File.Exists(destino))
        {
            // Nunca se pisa una base con datos: queda al lado con la fecha.
            var aparte = Path.Combine(Path.GetDirectoryName(destino)!, $"datos-anterior-{Reloj.Ahora:yyyyMMdd-HHmmss}.db");
            File.Move(destino, aparte);
            log.LogWarning("{Empresa}: ya había una base de producción, quedó como {Archivo}", e.Carpeta, Path.GetFileName(aparte));
        }
        Respaldos.Copiar(origen, destino);

        using (var db = fabrica.AbrirClave(e.Id, claveProd))
        {
            switch (conservar)
            {
                case Conservar.Todo:
                    CopiarArchivos(almacen.CarpetaEmpresa(clavePrueba), almacen.CarpetaEmpresa(claveProd));
                    break;
                case Conservar.Base:
                    var probadas = db.Entregas.Where(x => !x.Historica).Select(x => x.Id);
                    await db.Movimientos.Where(m => probadas.Contains(m.EntregaId)).ExecuteDeleteAsync();
                    await db.Fotos.Where(f => probadas.Contains(f.EntregaId)).ExecuteDeleteAsync();
                    await db.Entregas.Where(x => !x.Historica).ExecuteDeleteAsync();
                    break;
                case Conservar.Usuarios:
                    await db.Movimientos.ExecuteDeleteAsync();
                    await db.Fotos.ExecuteDeleteAsync();
                    await db.Entregas.ExecuteDeleteAsync();
                    await db.Clientes.ExecuteDeleteAsync();
                    break;
            }
            await db.Database.ExecuteSqlRawAsync("VACUUM");
        }

        e.Ambiente = Ambiente.Produccion;
        e.PruebaHasta = null;
        e.EnProduccionDesde = Reloj.Hoy;
        await central.SaveChangesAsync();
        fabrica.Olvidar(e.Id);
        log.LogInformation("{Empresa} pasó a producción ({Conservar})", e.Carpeta, conservar);
        return null;
    }

    static void CopiarArchivos(string desde, string hasta)
    {
        var origen = Path.Combine(desde, "archivos");
        if (!Directory.Exists(origen)) return;
        var destino = Path.Combine(hasta, "archivos");
        Directory.CreateDirectory(destino);
        foreach (var f in Directory.EnumerateFiles(origen))
        {
            var d = Path.Combine(destino, Path.GetFileName(f));
            if (!File.Exists(d)) File.Copy(f, d); // el logo y lo que ya estuviera en producción no se pisa
        }
    }
}
