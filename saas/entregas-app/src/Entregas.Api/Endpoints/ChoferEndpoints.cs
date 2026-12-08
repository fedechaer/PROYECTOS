using System.Globalization;
using Entregas.Api.Datos;
using Microsoft.EntityFrameworkCore;
using static Entregas.Api.Respuestas;

namespace Entregas.Api.Endpoints;

/// <summary>Lo que usa el chofer desde el celular.</summary>
public static class ChoferEndpoints
{
    public static void MapChofer(this WebApplication app)
    {
        var g = app.MapGroup("/api/chofer").RequireAuthorization("chofer");

        g.MapGet("/entregas", async (DateOnly? fecha, AppDb db, ITenant t) =>
        {
            var f = fecha ?? Reloj.Hoy;
            var lista = await db.Entregas.Include(e => e.Cliente).Include(e => e.Chofer)
                .Where(e => e.Fecha == f && e.ChoferId == t.UsuarioId)
                .OrderBy(e => e.Orden).ToListAsync();
            return Results.Ok(lista.Select(EntregaDto.De));
        });

        // multipart/form-data: estado, recibio, observacion, lat, lng, firma (png), foto (jpg, opcional)
        g.MapPost("/entregas/{id:int}/cerrar", async (int id, HttpRequest req, AppDb db, ITenant t, Almacen almacen) =>
        {
            var e = await db.Entregas.Include(x => x.Cliente).Include(x => x.Chofer)
                .FirstOrDefaultAsync(x => x.Id == id && x.ChoferId == t.UsuarioId);
            if (e is null) return Results.NotFound();
            if (e.Estado != EstadoEntrega.Pendiente) return Error("Esta entrega ya fue cerrada", 409);
            if (!req.HasFormContentType) return Error("Formato inválido");

            var form = await req.ReadFormAsync();
            if (!Enum.TryParse<EstadoEntrega>(form["estado"], true, out var estado) || estado == EstadoEntrega.Pendiente)
                return Error("Estado inválido");

            var recibio = Limpio(form["recibio"]);
            var observacion = Limpio(form["observacion"]);
            var firma = form.Files["firma"];
            var foto = form.Files["foto"];

            if (estado != EstadoEntrega.Entregado && observacion is null) return Error("Contá el motivo o qué faltó");
            if (estado != EstadoEntrega.Rechazado && recibio is null) return Error("Falta el nombre de quien recibe");
            if (estado != EstadoEntrega.Rechazado && firma is null) return Error("Falta la firma");
            if ((firma is not null && !Almacen.EsImagenValida(firma)) || (foto is not null && !Almacen.EsImagenValida(foto)))
                return Error("La firma y la foto tienen que ser imágenes (PNG, JPG o WebP) de hasta 5 MB");

            if (firma is not null) e.FirmaArchivo = await almacen.GuardarAsync(e.EmpresaId, $"{e.Id}-firma", firma);
            if (foto is not null) e.FotoArchivo = await almacen.GuardarAsync(e.EmpresaId, $"{e.Id}-foto", foto);

            if (double.TryParse(form["lat"], NumberStyles.Float, CultureInfo.InvariantCulture, out var lat) &&
                double.TryParse(form["lng"], NumberStyles.Float, CultureInfo.InvariantCulture, out var lng) &&
                Math.Abs(lat) <= 90 && Math.Abs(lng) <= 180)
            {
                e.Lat = lat;
                e.Lng = lng;
            }

            e.Estado = estado;
            e.RecibioNombre = recibio;
            e.Observacion = observacion;
            e.CerradaEn = DateTime.UtcNow;
            await db.SaveChangesAsync();
            return Results.Ok(EntregaDto.De(e));
        }).DisableAntiforgery();
    }

    static string? Limpio(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}
