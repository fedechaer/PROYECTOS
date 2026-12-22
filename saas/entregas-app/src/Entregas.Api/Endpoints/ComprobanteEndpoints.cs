using Entregas.Api.Datos;
using Microsoft.EntityFrameworkCore;

namespace Entregas.Api.Endpoints;

/// <summary>
/// Comprobante público: lo ve el cliente final desde el link de WhatsApp, sin loguearse.
/// El link lleva "{empresa}-{token}": el número dice qué base abrir y el token (32 caracteres aleatorios) es lo
/// que no se puede adivinar.
/// </summary>
public static class ComprobanteEndpoints
{
    public static void MapComprobantes(this WebApplication app)
    {
        var g = app.MapGroup("/api/comprobantes");

        g.MapGet("/{token}", async (string token, FabricaDb fabrica, CentralDb central) =>
        {
            var (emp, db, e) = await BuscarAsync(fabrica, central, token);
            using (db)
            {
                if (e is null || emp is null) return Results.NotFound();
                var d = EntregaDto.De(e);
                var extras = emp.Campos.Where(c => c.EnComprobante && d.Extras.ContainsKey(c.Clave))
                    .Select(c => new { c.Nombre, Valor = d.Extras[c.Clave] });
                return Results.Ok(new
                {
                    empresa = emp.Nombre,
                    marca = MarcaDto.De(emp),
                    d.Id, d.Fecha, d.Cliente, d.Direccion, d.Detalle, d.Estado, d.Observacion,
                    d.Recibio, d.Chofer, d.Hora, d.Lat, d.Lng, d.TieneFirma, d.TieneFoto, d.Corregida,
                    d.Equipo, d.Trabajo, d.GarantiaHasta, d.Fotos, extras,
                });
            }
        });

        g.MapGet("/{token}/firma", async (string token, FabricaDb fabrica, CentralDb central, Almacen almacen) =>
        {
            var (emp, db, e) = await BuscarAsync(fabrica, central, token);
            using (db) return Archivo(almacen, emp?.Carpeta, e?.FirmaArchivo);
        });

        g.MapGet("/{token}/fotos/{id:int}", async (string token, int id, FabricaDb fabrica, CentralDb central, Almacen almacen) =>
        {
            var (emp, db, e) = await BuscarAsync(fabrica, central, token);
            using (db) return Archivo(almacen, emp?.Carpeta, e?.Fotos.FirstOrDefault(f => f.Id == id && f.Vigente)?.Archivo);
        });

        g.MapGet("/{token}/logo", async (string token, FabricaDb fabrica, CentralDb central, Almacen almacen) =>
        {
            var (emp, db, e) = await BuscarAsync(fabrica, central, token);
            using (db) return Archivo(almacen, emp?.Carpeta, e is null ? null : emp?.LogoArchivo);
        });
    }

    public static IResult Archivo(Almacen almacen, string? carpeta, string? relativo)
    {
        if (carpeta is null || relativo is null) return Results.NotFound();
        var ruta = almacen.RutaCompleta(carpeta, relativo);
        return File.Exists(ruta) ? Results.File(ruta, Almacen.TipoContenido(relativo)) : Results.NotFound();
    }

    static async Task<(Empresa?, AppDb?, Entrega?)> BuscarAsync(FabricaDb fabrica, CentralDb central, string token)
    {
        var partes = token.Split('-', 2);
        if (partes.Length != 2 || !int.TryParse(partes[0], out var empresaId)) return (null, null, null);
        var emp = await central.Empresas.FirstOrDefaultAsync(x => x.Id == empresaId && x.Activa);
        if (emp is null) return (null, null, null);
        var db = fabrica.Abrir(empresaId);
        var e = await db.EntregasCompletas
            .FirstOrDefaultAsync(x => x.Token == partes[1] && x.Estado != EstadoEntrega.Pendiente);
        return (emp, db, e);
    }
}
