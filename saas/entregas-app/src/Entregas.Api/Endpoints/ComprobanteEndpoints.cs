using Entregas.Api.Datos;
using Microsoft.EntityFrameworkCore;

namespace Entregas.Api.Endpoints;

/// <summary>
/// Comprobante público: lo ve el cliente final desde el link de WhatsApp, sin loguearse.
/// Se accede solo con el token (32 caracteres aleatorios), nunca con el id.
/// </summary>
public static class ComprobanteEndpoints
{
    public static void MapComprobantes(this WebApplication app)
    {
        var g = app.MapGroup("/api/comprobantes");

        g.MapGet("/{token}", async (string token, AppDb db) =>
        {
            var e = await BuscarAsync(db, token);
            if (e is null) return Results.NotFound();
            var empresa = await db.Empresas.Where(x => x.Id == e.EmpresaId).Select(x => x.Nombre).FirstAsync();
            var d = EntregaDto.De(e);
            return Results.Ok(new
            {
                empresa,
                d.Id, d.Fecha, d.Cliente, d.Direccion, d.Detalle, d.Estado, d.Observacion,
                d.Recibio, d.Chofer, d.Hora, d.Lat, d.Lng, d.TieneFirma, d.TieneFoto, d.Corregida,
            });
        });

        g.MapGet("/{token}/{tipo:regex(^(firma|foto)$)}", async (string token, string tipo, AppDb db, Almacen almacen) =>
        {
            var e = await BuscarAsync(db, token);
            var archivo = tipo == "firma" ? e?.FirmaArchivo : e?.FotoArchivo;
            if (archivo is null) return Results.NotFound();
            var ruta = almacen.RutaCompleta(archivo);
            return File.Exists(ruta) ? Results.File(ruta, Almacen.TipoContenido(archivo)) : Results.NotFound();
        });
    }

    static Task<Entrega?> BuscarAsync(AppDb db, string token) =>
        db.Entregas.IgnoreQueryFilters().Include(x => x.Cliente).Include(x => x.Chofer)
            .FirstOrDefaultAsync(x => x.Token == token && x.Estado != EstadoEntrega.Pendiente);
}
