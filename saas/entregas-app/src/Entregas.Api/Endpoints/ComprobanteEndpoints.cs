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
            var emp = await db.Empresas.FirstAsync(x => x.Id == e.EmpresaId);
            var d = EntregaDto.De(e);
            return Results.Ok(new
            {
                empresa = emp.Nombre,
                marca = MarcaDto.De(emp),
                d.Id, d.Fecha, d.Cliente, d.Direccion, d.Detalle, d.Estado, d.Observacion,
                d.Recibio, d.Chofer, d.Hora, d.Lat, d.Lng, d.TieneFirma, d.TieneFoto, d.Corregida,
                d.Equipo, d.Trabajo, d.GarantiaHasta, d.Fotos,
            });
        });

        g.MapGet("/{token}/firma", async (string token, AppDb db, Almacen almacen) =>
            Archivo(almacen, (await BuscarAsync(db, token))?.FirmaArchivo));

        g.MapGet("/{token}/fotos/{id:int}", async (string token, int id, AppDb db, Almacen almacen) =>
            Archivo(almacen, (await BuscarAsync(db, token))?.Fotos.FirstOrDefault(f => f.Id == id && f.Vigente)?.Archivo));

        g.MapGet("/{token}/logo", async (string token, AppDb db, Almacen almacen) =>
        {
            var e = await BuscarAsync(db, token);
            if (e is null) return Results.NotFound();
            return Archivo(almacen, await db.Empresas.Where(x => x.Id == e.EmpresaId).Select(x => x.LogoArchivo).FirstAsync());
        });
    }

    public static IResult Archivo(Almacen almacen, string? relativo)
    {
        if (relativo is null) return Results.NotFound();
        var ruta = almacen.RutaCompleta(relativo);
        return File.Exists(ruta) ? Results.File(ruta, Almacen.TipoContenido(relativo)) : Results.NotFound();
    }

    static Task<Entrega?> BuscarAsync(AppDb db, string token) =>
        db.Entregas.IgnoreQueryFilters().Include(x => x.Cliente).Include(x => x.Chofer).Include(x => x.Fotos)
            .FirstOrDefaultAsync(x => x.Token == token && x.Estado != EstadoEntrega.Pendiente);
}
