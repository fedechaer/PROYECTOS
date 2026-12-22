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
            var lista = await db.EntregasCompletas
                .Where(e => e.Fecha == f && e.ChoferId == t.UsuarioId)
                .OrderBy(e => e.Orden).ToListAsync();
            return Results.Ok(lista.Select(EntregaDto.De));
        });

        // Visitas anteriores del mismo cliente: el técnico ve qué se le hizo antes y si está en garantía.
        g.MapGet("/entregas/{id:int}/anteriores", async (int id, AppDb db, ITenant t) =>
        {
            var e = await db.Entregas.FirstOrDefaultAsync(x => x.Id == id && x.ChoferId == t.UsuarioId);
            if (e is null) return Results.NotFound();
            var antes = await db.EntregasCompletas
                .Where(x => x.ClienteId == e.ClienteId && x.Id != id && x.Estado != EstadoEntrega.Pendiente)
                .OrderByDescending(x => x.Fecha).Take(10).ToListAsync();
            var cliente = await db.Clientes.FirstAsync(c => c.Id == e.ClienteId);
            return Results.Ok(new { cliente.Notas, visitas = antes.Select(EntregaDto.De) });
        });

        // multipart/form-data: idCierre, estado, recibio, observacion, lat, lng, firma (png),
        // trabajo, equipo, garantiaMeses (servicio técnico) y fotos: antes / despues / foto (varias, opcionales)
        g.MapPost("/entregas/{id:int}/cerrar", async (int id, HttpRequest req, AppDb db, ITenant t, Almacen almacen) =>
        {
            var e = await db.EntregasCompletas
                .FirstOrDefaultAsync(x => x.Id == id && x.ChoferId == t.UsuarioId);
            if (e is null) return Results.NotFound();
            if (!req.HasFormContentType) return Error("Formato inválido");

            var form = await req.ReadFormAsync();
            var idCierre = Validar.Opcional(form["idCierre"], "el id de cierre", 64);

            if (e.Estado != EstadoEntrega.Pendiente)
            {
                // El celular reintentó algo que ya había llegado (mala señal): respondemos OK sin tocar nada.
                if (idCierre is not null && idCierre == e.IdCierre) return Results.Ok(EntregaDto.De(e));
                return Error("Esta entrega ya fue cerrada", 409);
            }

            if (!Enum.TryParse<EstadoEntrega>(form["estado"], true, out var estado) || estado == EstadoEntrega.Pendiente)
                return Error("Estado inválido");

            var recibio = Validar.Opcional(form["recibio"], "el nombre de quien recibe", Validar.Nombre);
            var observacion = Validar.Opcional(form["observacion"], "el motivo", Validar.Observacion);
            var firma = form.Files["firma"];
            var fotos = form.Files.GetFiles("antes").Select(f => (TipoFoto.Antes, f))
                .Concat(form.Files.GetFiles("despues").Select(f => (TipoFoto.Despues, f)))
                .Concat(form.Files.GetFiles("foto").Select(f => (TipoFoto.Otra, f)))
                .ToList();

            var rubro = await db.Empresas.Where(x => x.Id == e.EmpresaId).Select(x => x.Rubro).FirstAsync();
            var trabajo = Validar.Opcional(form["trabajo"], "el trabajo realizado", Validar.Trabajo);
            var equipo = Validar.Opcional(form["equipo"], "el equipo", Validar.Equipo);
            int? garantiaMeses = int.TryParse(form["garantiaMeses"], out var gm) ? gm : null;

            var servicio = rubro == Rubro.ServicioTecnico;
            if (estado != EstadoEntrega.Entregado && observacion is null) return Error("Contá el motivo o qué faltó");
            if (servicio && estado != EstadoEntrega.Rechazado && trabajo is null) return Error("Contá qué trabajo se hizo");
            if (estado != EstadoEntrega.Rechazado && recibio is null) return Error(servicio ? "Falta el nombre de quien firma" : "Falta el nombre de quien recibe");
            if (estado != EstadoEntrega.Rechazado && firma is null) return Error("Falta la firma");
            if (garantiaMeses is not (null or 0 or 1 or 3 or 6 or 12 or 24)) return Error("Garantía inválida");
            if (fotos.Count > Validar.MaxFotos) return Error($"Máximo {Validar.MaxFotos} fotos por visita");
            if ((firma is not null && !Almacen.EsImagenValida(firma)) || fotos.Any(x => !Almacen.EsImagenValida(x.f)))
                return Error("La firma y las fotos tienen que ser imágenes (PNG, JPG o WebP) de hasta 5 MB");

            if (firma is not null) e.FirmaArchivo = await almacen.GuardarAsync(e.EmpresaId, $"{e.Id}-firma", firma);
            foreach (var (tipo, archivo) in fotos)
                e.Fotos.Add(new Foto
                {
                    EmpresaId = e.EmpresaId,
                    Tipo = tipo,
                    Archivo = await almacen.GuardarAsync(e.EmpresaId, $"{e.Id}-{tipo.ToString().ToLower()}", archivo),
                });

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
            e.TrabajoRealizado = trabajo;
            if (equipo is not null) e.Equipo = equipo;
            e.GarantiaHasta = garantiaMeses is > 0 && estado != EstadoEntrega.Rechazado ? Reloj.Hoy.AddMonths(garantiaMeses.Value) : null;
            e.CerradaEn = DateTime.UtcNow;
            e.IdCierre = idCierre;
            db.Registrar(e, Acciones.Cerrada, estado + (observacion is null ? "" : $": {observacion}")
                + (trabajo is null ? "" : $" · trabajo: {trabajo}") + (recibio is null ? "" : $" · recibió {recibio}")
                + (fotos.Count == 0 ? "" : $" · {fotos.Count} foto(s)"));
            await db.SaveChangesAsync();
            return Results.Ok(EntregaDto.De(e));
        }).DisableAntiforgery();
    }
}
