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
        g.MapGet("/entregas/{id:int}/anteriores", async (int id, AppDb db, ITenant t, CentralDb central) =>
        {
            var e = await db.Entregas.FirstOrDefaultAsync(x => x.Id == id && x.ChoferId == t.UsuarioId);
            if (e is null) return Results.NotFound();
            var emp = await central.Empresas.FirstAsync(x => x.Id == db.EmpresaActual);
            if (!emp.Modulos.VerAnteriores) return Results.Ok(new { Notas = (string?)null, visitas = Array.Empty<EntregaDto>() });
            var antes = await db.EntregasCompletas
                .Where(x => x.ClienteId == e.ClienteId && x.Id != id && x.Estado != EstadoEntrega.Pendiente)
                .OrderByDescending(x => x.Fecha).Take(10).ToListAsync();
            var cliente = await db.Clientes.FirstAsync(c => c.Id == e.ClienteId);
            return Results.Ok(new { cliente.Notas, visitas = antes.Select(EntregaDto.De) });
        });

        // multipart/form-data: idCierre, estado, recibio, observacion, lat, lng, firma (png),
        // trabajo, equipo, garantiaMeses, fotos (antes / despues / foto) y campos propios (extra.{clave}).
        // Lo que la empresa tiene apagado en sus módulos se ignora.
        g.MapPost("/entregas/{id:int}/cerrar", async (int id, HttpRequest req, AppDb db, ITenant t, Almacen almacen, CentralDb central) =>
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

            var emp = await central.Empresas.FirstAsync(x => x.Id == db.EmpresaActual);
            var m = emp.Modulos;
            var servicio = emp.Rubro == Rubro.ServicioTecnico;
            var noSeHizo = estado == EstadoEntrega.Rechazado;

            var recibio = Validar.Opcional(form["recibio"], "el nombre de quien recibe", Validar.Nombre);
            var observacion = Validar.Opcional(form["observacion"], "el motivo", Validar.Observacion);
            var firma = m.Firma == ModoFirma.No ? null : form.Files["firma"];
            var fotos = !m.Fotos ? [] : form.Files.GetFiles("antes").Select(f => (Tipo: m.FotosAntes ? TipoFoto.Antes : TipoFoto.Otra, f))
                .Concat(form.Files.GetFiles("despues").Select(f => (Tipo: TipoFoto.Despues, f)))
                .Concat(form.Files.GetFiles("foto").Select(f => (Tipo: TipoFoto.Otra, f)))
                .ToList();
            var trabajo = m.TrabajoRealizado ? Validar.Opcional(form["trabajo"], "el trabajo realizado", Validar.Trabajo) : null;
            var equipo = m.Equipo ? Validar.Opcional(form["equipo"], "el equipo", Validar.Equipo) : null;
            int? garantiaMeses = m.Garantia && int.TryParse(form["garantiaMeses"], out var gm) ? gm : null;
            var extras = Configuracion.LeerExtras(emp.Campos, MomentoCampo.Cierre, k => form[$"extra.{k}"], !noSeHizo, e.Extras);

            if (estado != EstadoEntrega.Entregado && observacion is null) return Error("Contá el motivo o qué faltó");
            if (m.TrabajoRealizado && !noSeHizo && trabajo is null) return Error("Contá qué trabajo se hizo");
            if (m.Firma == ModoFirma.Obligatoria && !noSeHizo && recibio is null) return Error(servicio ? "Falta el nombre de quien firma" : "Falta el nombre de quien recibe");
            if (m.Firma == ModoFirma.Obligatoria && !noSeHizo && firma is null) return Error("Falta la firma");
            if (garantiaMeses is not (null or 0 or 1 or 3 or 6 or 12 or 24)) return Error("Garantía inválida");
            if (fotos.Count > Validar.MaxFotos) return Error($"Máximo {Validar.MaxFotos} fotos por visita");
            if ((firma is not null && !Almacen.EsImagenValida(firma)) || fotos.Any(x => !Almacen.EsImagenValida(x.f)))
                return Error("La firma y las fotos tienen que ser imágenes (PNG, JPG o WebP) de hasta 5 MB");

            if (firma is not null) e.FirmaArchivo = await almacen.GuardarAsync(db.Carpeta, $"{e.Id}-firma", firma);
            foreach (var (tipo, archivo) in fotos)
                e.Fotos.Add(new Foto
                {
                    EmpresaId = e.EmpresaId,
                    Tipo = tipo,
                    Archivo = await almacen.GuardarAsync(db.Carpeta, $"{e.Id}-{tipo.ToString().ToLower()}", archivo),
                });

            if (m.Gps && double.TryParse(form["lat"], NumberStyles.Float, CultureInfo.InvariantCulture, out var lat) &&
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
            e.Extras = extras;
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
