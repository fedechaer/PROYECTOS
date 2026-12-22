using ClosedXML.Excel;
using Entregas.Api.Datos;
using Microsoft.EntityFrameworkCore;
using static Entregas.Api.Respuestas;

namespace Entregas.Api.Endpoints;

public record MarcaDto(string Nombre, Rubro Rubro, string Color, string Fuente, bool TieneLogo, string Encabezado, string Bordes)
{
    public static MarcaDto De(Empresa e) => new(e.Nombre, e.Rubro, e.Color, e.Fuente, e.LogoArchivo != null, e.Encabezado, e.Bordes);
}

/// <summary>
/// Configuración de la empresa (rubro y marca), ficha de cliente con su historial, fotos y exportación a Excel.
/// </summary>
public static class EmpresaEndpoints
{
    public record EmpresaReq(string? Nombre, Rubro? Rubro, string? Color, string? Fuente, string? Encabezado = null, string? Bordes = null);

    public static void MapEmpresa(this WebApplication app)
    {
        var usuario = app.MapGroup("/api").RequireAuthorization();
        var admin = app.MapGroup("/api").RequireAuthorization("admin");

        // ---------- Marca ----------
        usuario.MapGet("/empresa", async (AppDb db) =>
            Results.Ok(MarcaDto.De(await db.Empresas.FirstAsync(e => e.Id == db.EmpresaActual))));

        usuario.MapGet("/empresa/logo", async (AppDb db, Almacen almacen) =>
            ComprobanteEndpoints.Archivo(almacen, await db.Empresas.Where(e => e.Id == db.EmpresaActual).Select(e => e.LogoArchivo).FirstAsync()));

        admin.MapPut("/empresa", async (EmpresaReq r, AppDb db) =>
        {
            var e = await db.Empresas.FirstAsync(x => x.Id == db.EmpresaActual);
            e.Nombre = Validar.Requerido(r.Nombre, "el nombre de la empresa", Validar.Nombre);
            if (r.Rubro is Rubro rubro) e.Rubro = rubro;
            e.Color = Marca.Color(r.Color ?? e.Color);
            e.Fuente = Marca.Fuente(r.Fuente ?? e.Fuente);
            e.Encabezado = Marca.Opcion(r.Encabezado ?? e.Encabezado, Marca.Encabezados, "Estilo de encabezado");
            e.Bordes = Marca.Opcion(r.Bordes ?? e.Bordes, Marca.Bordes, "Estilo de bordes");
            await db.SaveChangesAsync();
            return Results.Ok(MarcaDto.De(e));
        });

        admin.MapPost("/empresa/logo", async (HttpRequest req, AppDb db, Almacen almacen) =>
        {
            if (!req.HasFormContentType) return Error("Formato inválido");
            var archivo = (await req.ReadFormAsync()).Files["logo"];
            if (archivo is null || !Almacen.EsImagenValida(archivo) || archivo.Length > 1_000_000)
                return Error("El logo tiene que ser una imagen PNG, JPG o WebP de hasta 1 MB");
            var e = await db.Empresas.FirstAsync(x => x.Id == db.EmpresaActual);
            e.LogoArchivo = await almacen.GuardarAsync(e.Id, "logo", archivo);
            await db.SaveChangesAsync();
            return Results.Ok(MarcaDto.De(e));
        }).DisableAntiforgery();

        admin.MapDelete("/empresa/logo", async (AppDb db) =>
        {
            var e = await db.Empresas.FirstAsync(x => x.Id == db.EmpresaActual);
            e.LogoArchivo = null;
            await db.SaveChangesAsync();
            return Results.Ok(MarcaDto.De(e));
        });

        // ---------- Fotos (panel) ----------
        admin.MapGet("/fotos/{id:int}", async (int id, AppDb db, Almacen almacen) =>
            ComprobanteEndpoints.Archivo(almacen, await db.Fotos.Where(f => f.Id == id).Select(f => f.Archivo).FirstOrDefaultAsync()));

        // ---------- Ficha del cliente ----------
        admin.MapGet("/clientes/{id:int}/historial", async (int id, AppDb db) =>
        {
            var c = await db.Clientes.FirstOrDefaultAsync(x => x.Id == id);
            if (c is null) return Results.NotFound();
            var visitas = await db.EntregasCompletas.Where(e => e.ClienteId == id)
                .OrderByDescending(e => e.Fecha).ThenByDescending(e => e.Id).ToListAsync();
            var hoy = Reloj.Hoy;
            return Results.Ok(new
            {
                c.Id, c.Nombre, c.Direccion, c.Telefono, c.Notas,
                equipos = visitas.Where(v => v.Equipo != null).Select(v => v.Equipo!).Distinct(StringComparer.OrdinalIgnoreCase),
                garantiaVigente = visitas.Where(v => v.GarantiaHasta >= hoy).Select(v => (DateOnly?)v.GarantiaHasta).Max(),
                visitas = visitas.Select(EntregaDto.De),
            });
        });

        // ---------- Exportar todo a Excel ----------
        // Sirve para el reporte del mes y para devolverle los datos a la empresa si deja de usar el sistema.
        admin.MapGet("/exportar", async (DateOnly? desde, DateOnly? hasta, AppDb db) =>
        {
            var emp = await db.Empresas.FirstAsync(e => e.Id == db.EmpresaActual);
            var servicio = emp.Rubro == Rubro.ServicioTecnico;
            var q = db.EntregasCompletas;
            if (desde is DateOnly d) q = q.Where(e => e.Fecha >= d);
            if (hasta is DateOnly h) q = q.Where(e => e.Fecha <= h);
            var visitas = await q.OrderBy(e => e.Fecha).ThenBy(e => e.Orden).ToListAsync();
            var clientes = await db.Clientes.OrderBy(c => c.Nombre).ToListAsync();

            using var libro = new XLWorkbook();
            var hv = libro.Worksheets.Add(servicio ? "Visitas" : "Entregas");
            string[] cols = servicio
                ? ["Fecha", "Hora", "Cliente", "Teléfono", "Dirección", "Equipo", "Problema", "Trabajo realizado", "Técnico", "Estado", "Observación", "Firmó", "Garantía hasta", "Fotos", "Comprobante"]
                : ["Fecha", "Hora", "Cliente", "Teléfono", "Dirección", "Detalle", "Chofer", "Estado", "Observación", "Recibió", "Fotos", "Comprobante"];
            Encabezado(hv, cols);
            var fila = 2;
            foreach (var v in visitas)
            {
                var link = v.Estado == EstadoEntrega.Pendiente ? "" : $"/comprobante.html?t={v.Token}";
                object?[] valores = servicio
                    ? [v.Fecha.ToDateTime(TimeOnly.MinValue), Reloj.Hora(v.CerradaEn), v.Cliente?.Nombre, v.Cliente?.Telefono, v.Cliente?.Direccion,
                       v.Equipo, v.Detalle, v.TrabajoRealizado, v.Chofer?.Nombre, Estado(v.Estado, servicio), v.Observacion, v.RecibioNombre,
                       v.GarantiaHasta?.ToDateTime(TimeOnly.MinValue), v.Fotos.Count(f => f.Vigente), link]
                    : [v.Fecha.ToDateTime(TimeOnly.MinValue), Reloj.Hora(v.CerradaEn), v.Cliente?.Nombre, v.Cliente?.Telefono, v.Cliente?.Direccion,
                       v.Detalle, v.Chofer?.Nombre, Estado(v.Estado, servicio), v.Observacion, v.RecibioNombre, v.Fotos.Count(f => f.Vigente), link];
                for (var i = 0; i < valores.Length; i++) Celda(hv.Cell(fila, i + 1), valores[i]);
                fila++;
            }
            Terminar(hv);

            var hc = libro.Worksheets.Add("Clientes");
            Encabezado(hc, ["Cliente", "Teléfono", "Dirección", "Notas", servicio ? "Visitas" : "Entregas", "Última"]);
            var porCliente = await db.Entregas.GroupBy(e => e.ClienteId)
                .Select(x => new { x.Key, Cantidad = x.Count(), Ultima = x.Max(e => e.Fecha) }).ToDictionaryAsync(x => x.Key);
            fila = 2;
            foreach (var c in clientes)
            {
                var r = porCliente.GetValueOrDefault(c.Id);
                object?[] valores = [c.Nombre, c.Telefono, c.Direccion, c.Notas, r?.Cantidad ?? 0, r?.Ultima.ToDateTime(TimeOnly.MinValue)];
                for (var i = 0; i < valores.Length; i++) Celda(hc.Cell(fila, i + 1), valores[i]);
                fila++;
            }
            Terminar(hc);

            var ms = new MemoryStream();
            libro.SaveAs(ms);
            var nombre = $"{(servicio ? "visitas" : "entregas")}-{Reloj.Hoy:yyyy-MM-dd}.xlsx";
            return Results.File(ms.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", nombre);
        });
    }

    static string Estado(EstadoEntrega e, bool servicio) => (e, servicio) switch
    {
        (EstadoEntrega.Entregado, true) => "Terminado",
        (EstadoEntrega.Parcial, true) => "Queda pendiente",
        (EstadoEntrega.Rechazado, true) => "No se pudo",
        _ => e.ToString(),
    };

    static void Encabezado(IXLWorksheet h, string[] cols)
    {
        for (var i = 0; i < cols.Length; i++) h.Cell(1, i + 1).Value = cols[i];
        var r = h.Row(1);
        r.Style.Font.Bold = true;
        r.Style.Fill.BackgroundColor = XLColor.FromHtml("#e6f4f1");
    }

    static void Celda(IXLCell c, object? v)
    {
        switch (v)
        {
            case null: break;
            case DateTime d: c.Value = d; c.Style.DateFormat.Format = "dd/mm/yyyy"; break;
            case int n: c.Value = n; break;
            // Siempre como texto (nunca fórmula): un "=..." escrito por un usuario queda como texto.
            default: c.Value = v.ToString(); break;
        }
    }

    static void Terminar(IXLWorksheet h)
    {
        h.SheetView.FreezeRows(1);
        if (h.LastRowUsed() is { } ultima && ultima.RowNumber() > 1) h.Range(1, 1, ultima.RowNumber(), h.LastColumnUsed()!.ColumnNumber()).SetAutoFilter();
        h.Columns().AdjustToContents(1, 200, 8, 60);
    }
}
