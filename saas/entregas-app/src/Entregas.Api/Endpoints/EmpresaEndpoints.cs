using ClosedXML.Excel;
using Entregas.Api.Datos;
using Microsoft.EntityFrameworkCore;
using static Entregas.Api.Respuestas;

namespace Entregas.Api.Endpoints;

/// <summary>Todo lo que las pantallas necesitan para verse y comportarse como esa empresa.</summary>
public record MarcaDto(string Nombre, Rubro Rubro, string Color, string Fuente, bool TieneLogo, string Encabezado, string Bordes,
    Modulos Modulos, List<CampoExtra> Campos, Dictionary<string, string> Vocabulario, Ambiente Ambiente, DateOnly? PruebaHasta)
{
    public static MarcaDto De(Empresa e) => new(e.Nombre, e.Rubro, e.Color, e.Fuente, e.LogoArchivo != null, e.Encabezado, e.Bordes,
        e.Modulos, e.Campos, e.Vocabulario, e.Ambiente, e.PruebaHasta);
}

/// <summary>
/// Marca de la empresa, ficha de cliente con su historial, fotos y exportación a Excel.
/// (Rubro, módulos, campos propios y vocabulario los configura el súper administrador: ver SuperEndpoints.)
/// </summary>
public static class EmpresaEndpoints
{
    public record EmpresaReq(string? Nombre, string? Color, string? Fuente, string? Encabezado = null, string? Bordes = null);

    public static void MapEmpresa(this WebApplication app)
    {
        var usuario = app.MapGroup("/api").RequireAuthorization();
        var admin = app.MapGroup("/api").RequireAuthorization("admin");

        // ---------- Marca ----------
        usuario.MapGet("/empresa", async (ITenant t, CentralDb central) =>
            Results.Ok(MarcaDto.De(await central.Empresas.FirstAsync(e => e.Id == t.EmpresaId))));

        usuario.MapGet("/empresa/logo", async (ITenant t, CentralDb central, Almacen almacen) =>
        {
            var e = await central.Empresas.FirstAsync(x => x.Id == t.EmpresaId);
            return ComprobanteEndpoints.Archivo(almacen, e.Carpeta, e.LogoArchivo);
        });

        admin.MapPut("/empresa", async (EmpresaReq r, ITenant t, CentralDb central) =>
        {
            var e = await central.Empresas.FirstAsync(x => x.Id == t.EmpresaId);
            AplicarMarca(e, r.Nombre, r.Color, r.Fuente, r.Encabezado, r.Bordes);
            await central.SaveChangesAsync();
            return Results.Ok(MarcaDto.De(e));
        });

        admin.MapPost("/empresa/logo", async (HttpRequest req, ITenant t, CentralDb central, Almacen almacen) =>
            await SubirLogoAsync(req, await central.Empresas.FirstAsync(x => x.Id == t.EmpresaId), central, almacen))
            .DisableAntiforgery();

        admin.MapDelete("/empresa/logo", async (ITenant t, CentralDb central) =>
        {
            var e = await central.Empresas.FirstAsync(x => x.Id == t.EmpresaId);
            e.LogoArchivo = null;
            await central.SaveChangesAsync();
            return Results.Ok(MarcaDto.De(e));
        });

        // ---------- Fotos (panel) ----------
        admin.MapGet("/fotos/{id:int}", async (int id, AppDb db, Almacen almacen) =>
            ComprobanteEndpoints.Archivo(almacen, db.Carpeta, await db.Fotos.Where(f => f.Id == id).Select(f => f.Archivo).FirstOrDefaultAsync()));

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
        admin.MapGet("/exportar", async (DateOnly? desde, DateOnly? hasta, AppDb db, CentralDb central) =>
        {
            var emp = await central.Empresas.FirstAsync(e => e.Id == db.EmpresaActual);
            var m = emp.Modulos;
            if (!m.ExportarExcel) return Error("La exportación a Excel no está habilitada para esta empresa", 403);
            var servicio = emp.Rubro == Rubro.ServicioTecnico;
            var q = db.EntregasCompletas;
            if (desde is DateOnly d) q = q.Where(e => e.Fecha >= d);
            if (hasta is DateOnly h) q = q.Where(e => e.Fecha <= h);
            var visitas = await q.OrderBy(e => e.Fecha).ThenBy(e => e.Orden).ToListAsync();
            var clientes = await db.Clientes.OrderBy(c => c.Nombre).ToListAsync();

            string Mayus(string s) => s.Length == 0 ? s : char.ToUpper(s[0]) + s[1..];
            var plural = Configuracion.Palabra(emp, "entregas", "entregas", "visitas");

            // Columnas según los módulos y campos propios de la empresa.
            var cols = new List<(string Titulo, Func<Entrega, object?> Valor)>
            {
                ("Fecha", v => v.Fecha.ToDateTime(TimeOnly.MinValue)),
                ("Hora", v => Reloj.Hora(v.CerradaEn)),
                ("Cliente", v => v.Cliente?.Nombre),
                ("Teléfono", v => v.Cliente?.Telefono),
                ("Dirección", v => v.Cliente?.Direccion),
            };
            if (m.Equipo) cols.Add(("Equipo", v => v.Equipo));
            cols.Add((Mayus(Configuracion.Palabra(emp, "detalle", "detalle", "problema")), v => v.Detalle));
            if (m.TrabajoRealizado) cols.Add(("Trabajo realizado", v => v.TrabajoRealizado));
            cols.Add((Mayus(Configuracion.Palabra(emp, "chofer", "chofer", "técnico")), v => v.Chofer?.Nombre));
            cols.Add(("Estado", v => Configuracion.Estado(emp, v.Estado)));
            cols.Add(("Observación", v => v.Observacion));
            if (m.Firma != ModoFirma.No) cols.Add((servicio ? "Firmó" : "Recibió", v => v.RecibioNombre));
            if (m.Garantia) cols.Add(("Garantía hasta", v => v.GarantiaHasta?.ToDateTime(TimeOnly.MinValue)));
            if (m.Fotos) cols.Add(("Fotos", v => v.Fotos.Count(f => f.Vigente)));
            foreach (var c in emp.Campos)
                cols.Add((c.Nombre, v => v.Extras.TryGetValue(c.Clave, out var x)
                    ? c.Tipo == TipoCampo.Numero && decimal.TryParse(x, System.Globalization.CultureInfo.InvariantCulture, out var n) ? n : x
                    : null));
            cols.Add(("Comprobante", v => v.Estado == EstadoEntrega.Pendiente || v.Historica ? "" : $"/comprobante.html?t={v.EmpresaId}-{v.Token}"));

            using var libro = new XLWorkbook();
            var hv = libro.Worksheets.Add(Mayus(plural));
            Encabezado(hv, cols.Select(c => c.Titulo).ToArray());
            var fila = 2;
            foreach (var v in visitas)
            {
                for (var i = 0; i < cols.Count; i++) Celda(hv.Cell(fila, i + 1), cols[i].Valor(v));
                fila++;
            }
            Terminar(hv);

            var hc = libro.Worksheets.Add("Clientes");
            Encabezado(hc, ["Cliente", "Teléfono", "Dirección", "Notas", Mayus(plural), "Última"]);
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
            var nombre = $"{Almacen.NombreCarpeta(plural)}-{Reloj.Hoy:yyyy-MM-dd}.xlsx";
            return Results.File(ms.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", nombre);
        });
    }

    public static void AplicarMarca(Empresa e, string? nombre, string? color, string? fuente, string? encabezado, string? bordes)
    {
        e.Nombre = Validar.Requerido(nombre, "el nombre de la empresa", Validar.Nombre);
        e.Color = Marca.Color(color ?? e.Color);
        e.Fuente = Marca.Fuente(fuente ?? e.Fuente);
        e.Encabezado = Marca.Opcion(encabezado ?? e.Encabezado, Marca.Encabezados, "Estilo de encabezado");
        e.Bordes = Marca.Opcion(bordes ?? e.Bordes, Marca.Bordes, "Estilo de bordes");
    }

    public static async Task<IResult> SubirLogoAsync(HttpRequest req, Empresa e, CentralDb central, Almacen almacen)
    {
        if (!req.HasFormContentType) return Error("Formato inválido");
        var archivo = (await req.ReadFormAsync()).Files["logo"];
        if (archivo is null || !Almacen.EsImagenValida(archivo) || archivo.Length > 1_000_000)
            return Error("El logo tiene que ser una imagen PNG, JPG o WebP de hasta 1 MB");
        e.LogoArchivo = await almacen.GuardarAsync(e.Carpeta, "logo", archivo);
        await central.SaveChangesAsync();
        return Results.Ok(MarcaDto.De(e));
    }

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
            case decimal n: c.Value = n; break;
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
