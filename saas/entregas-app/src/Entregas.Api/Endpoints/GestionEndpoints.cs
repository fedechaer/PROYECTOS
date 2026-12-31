using Entregas.Api.Datos;
using Microsoft.EntityFrameworkCore;
using static Entregas.Api.Respuestas;

namespace Entregas.Api.Endpoints;

/// <summary>
/// Web de gestión del súper administrador (gestion.html): todas las empresas en una grilla con su estado
/// (prueba / producción), cuánto hace que están, si pagaron, cuánto deben y si tienen consultas sin responder.
/// Los pagos se anotan a mano: el sistema no cobra online.
/// </summary>
public static class GestionEndpoints
{
    public record FichaReq(string? ContactoNombre, string? ContactoTelefono, string? ContactoEmail,
        decimal? Mensualidad, string? Moneda, string? NotasGestion);
    public record PagoReq(DateOnly? Fecha, decimal? Monto, string? Moneda, ConceptoPago? Concepto, string? Periodo, string? Nota);
    public record RespuestaReq(string? Respuesta);
    public record MensajeReq(string? Texto);

    static readonly string[] Monedas = ["USD", "UYU"];

    public static void MapGestion(this WebApplication app)
    {
        var g = app.MapGroup("/api/gestion").RequireAuthorization("super");

        g.MapGet("/empresas", async (CentralDb central, FabricaDb fabrica) =>
        {
            var empresas = await central.Empresas.AsNoTracking().OrderBy(e => e.Nombre).ToListAsync();
            var pagos = (await central.Pagos.AsNoTracking().ToListAsync()).ToLookup(p => p.EmpresaId);
            var pendientes = (await central.Mensajes.Where(m => m.Respuesta == null).GroupBy(m => m.EmpresaId)
                .Select(x => new { x.Key, n = x.Count() }).ToListAsync()).ToDictionary(x => x.Key, x => x.n);
            var desde30 = DateTime.UtcNow.AddDays(-30);
            var filas = new List<object>();
            foreach (var e in empresas)
            {
                using var db = fabrica.Abrir(e.Id);
                var ultima = await db.Entregas.Where(x => x.CerradaEn != null).MaxAsync(x => (DateTime?)x.CerradaEn);
                var cerradas30 = await db.Entregas.CountAsync(x => x.CerradaEn >= desde30);
                filas.Add(Fila(e, pagos[e.Id].ToList(), pendientes.GetValueOrDefault(e.Id),
                    await db.Usuarios.CountAsync(u => u.Activo), await db.Clientes.CountAsync(), cerradas30, ultima));
            }
            return Results.Ok(filas);
        });

        g.MapGet("/empresas/{id:int}", async (int id, CentralDb central) =>
        {
            var e = await central.Empresas.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
            if (e is null) return Results.NotFound();
            var pagos = await central.Pagos.AsNoTracking().Where(p => p.EmpresaId == id).ToListAsync();
            var mensajes = await central.Mensajes.AsNoTracking().Where(m => m.EmpresaId == id).OrderByDescending(m => m.Fecha).ToListAsync();
            return Results.Ok(new
            {
                e.Id, e.Nombre, e.Rubro, e.Activa, e.Ambiente, e.PruebaHasta, e.EnProduccionDesde, e.CreadaEn,
                e.ContactoNombre, e.ContactoTelefono, e.ContactoEmail, e.Mensualidad, e.Moneda, e.NotasGestion,
                cuenta = Cuenta(e, pagos),
                pagos = pagos.OrderByDescending(p => p.Fecha).ThenByDescending(p => p.Id)
                    .Select(p => new { p.Id, p.Fecha, p.Monto, p.Moneda, p.Concepto, p.Periodo, p.Nota }),
                mensajes = mensajes.Select(m => new { m.Id, m.De, m.Texto, m.Fecha, m.Respuesta, m.RespondidoEn }),
            });
        });

        g.MapPut("/empresas/{id:int}", async (int id, FichaReq r, CentralDb central) =>
        {
            var e = await central.Empresas.FirstOrDefaultAsync(x => x.Id == id);
            if (e is null) return Results.NotFound();
            e.ContactoNombre = Validar.Opcional(r.ContactoNombre, "el nombre del contacto", Validar.Nombre);
            e.ContactoTelefono = Validar.Telefono(r.ContactoTelefono);
            e.ContactoEmail = string.IsNullOrWhiteSpace(r.ContactoEmail) ? null : Validar.Email(r.ContactoEmail);
            e.NotasGestion = Validar.Opcional(r.NotasGestion, "las notas", 2000);
            if (r.Mensualidad is decimal m) e.Mensualidad = m is >= 0 and <= 100_000 ? m : throw new ValidacionException("Mensualidad inválida");
            if (r.Moneda is not null) e.Moneda = Monedas.Contains(r.Moneda) ? r.Moneda : throw new ValidacionException("Moneda inválida");
            await central.SaveChangesAsync();
            return Results.NoContent();
        });

        g.MapPost("/empresas/{id:int}/pagos", async (int id, PagoReq r, CentralDb central) =>
        {
            var e = await central.Empresas.FirstOrDefaultAsync(x => x.Id == id);
            if (e is null) return Results.NotFound();
            if (r.Monto is not (> 0 and <= 1_000_000)) return Error("Falta el monto");
            var concepto = r.Concepto ?? ConceptoPago.Mensualidad;
            var fecha = Validar.Fecha(r.Fecha);
            string? periodo = null;
            if (concepto == ConceptoPago.Mensualidad)
            {
                periodo = string.IsNullOrWhiteSpace(r.Periodo) ? fecha.ToString("yyyy-MM") : r.Periodo.Trim();
                if (!DateOnly.TryParseExact(periodo + "-01", "yyyy-MM-dd", out _)) return Error("Mes inválido (AAAA-MM)");
            }
            var p = new Pago
            {
                EmpresaId = id, Fecha = fecha, Monto = r.Monto.Value, Concepto = concepto, Periodo = periodo,
                Moneda = r.Moneda is null ? e.Moneda : Monedas.Contains(r.Moneda) ? r.Moneda : throw new ValidacionException("Moneda inválida"),
                Nota = Validar.Opcional(r.Nota, "la nota", 300),
            };
            central.Pagos.Add(p);
            await central.SaveChangesAsync();
            return Results.Created($"/api/gestion/pagos/{p.Id}", new { p.Id });
        });

        g.MapDelete("/pagos/{id:int}", async (int id, CentralDb central) =>
        {
            var n = await central.Pagos.Where(p => p.Id == id).ExecuteDeleteAsync();
            return n == 0 ? Results.NotFound() : Results.NoContent();
        });

        // Consultas de todas las empresas (las sin responder primero).
        g.MapGet("/mensajes", async (CentralDb central) =>
        {
            var nombres = await central.Empresas.ToDictionaryAsync(e => e.Id, e => e.Nombre);
            var lista = await central.Mensajes.AsNoTracking().OrderByDescending(m => m.Fecha).Take(200).ToListAsync();
            return Results.Ok(lista.OrderBy(m => m.Respuesta != null).Select(m => new
            {
                m.Id, m.EmpresaId, empresa = nombres.GetValueOrDefault(m.EmpresaId), m.De, m.Texto, m.Fecha, m.Respuesta, m.RespondidoEn,
            }));
        });

        g.MapPost("/mensajes/{id:int}/responder", async (int id, RespuestaReq r, CentralDb central) =>
        {
            var m = await central.Mensajes.FirstOrDefaultAsync(x => x.Id == id);
            if (m is null) return Results.NotFound();
            m.Respuesta = Validar.Requerido(r.Respuesta, "la respuesta", 2000);
            m.RespondidoEn = DateTime.UtcNow;
            m.Leido = false;
            await central.SaveChangesAsync();
            return Results.NoContent();
        });

        // ---------- Lado de la empresa: "Ayuda" en el panel de la oficina ----------
        var soporte = app.MapGroup("/api/soporte").RequireAuthorization("admin");

        soporte.MapGet("/", async (ITenant t, CentralDb central) =>
        {
            var lista = await central.Mensajes.Where(m => m.EmpresaId == t.EmpresaId).OrderByDescending(m => m.Fecha).Take(50).ToListAsync();
            var dto = lista.Select(m => new { m.Id, m.De, m.Texto, m.Fecha, m.Respuesta, m.RespondidoEn, nueva = m.Respuesta != null && !m.Leido }).ToList();
            foreach (var m in lista.Where(m => m.Respuesta != null)) m.Leido = true;
            await central.SaveChangesAsync();
            return Results.Ok(dto);
        });

        soporte.MapGet("/novedades", async (ITenant t, CentralDb central) =>
            Results.Ok(new { respuestas = await central.Mensajes.CountAsync(m => m.EmpresaId == t.EmpresaId && m.Respuesta != null && !m.Leido) }));

        soporte.MapPost("/", async (MensajeReq r, ITenant t, CentralDb central) =>
        {
            var texto = Validar.Requerido(r.Texto, "el mensaje", 2000);
            var desdeHora = DateTime.UtcNow.AddHours(-1);
            if (await central.Mensajes.CountAsync(m => m.EmpresaId == t.EmpresaId && m.Fecha >= desdeHora) >= 10)
                return Error("Mandaste muchos mensajes seguidos. Probá de nuevo en un rato.", 429);
            central.Mensajes.Add(new Mensaje { EmpresaId = t.EmpresaId, De = t.Nombre, Texto = texto });
            await central.SaveChangesAsync();
            return Results.NoContent();
        });
    }

    /// <summary>Estado de la cuenta: desde cuándo es cliente, si pagó este mes y cuántas mensualidades debe.</summary>
    public static object Cuenta(Empresa e, List<Pago> pagos)
    {
        var hoy = Reloj.Hoy;
        var pagados = pagos.Where(p => p.Concepto == ConceptoPago.Mensualidad && p.Periodo != null).Select(p => p.Periodo!).ToHashSet();
        var ultimo = pagos.OrderByDescending(p => p.Fecha).ThenByDescending(p => p.Id).FirstOrDefault();
        var mesActual = hoy.ToString("yyyy-MM");
        var adeudados = new List<string>();
        if (e.Ambiente == Ambiente.Produccion && e.EnProduccionDesde is DateOnly desde)
            for (var m = new DateOnly(desde.Year, desde.Month, 1); m <= hoy; m = m.AddMonths(1))
                if (!pagados.Contains(m.ToString("yyyy-MM"))) adeudados.Add(m.ToString("yyyy-MM"));
        return new
        {
            clienteDesde = e.EnProduccionDesde,
            mesesCliente = e.EnProduccionDesde is DateOnly d ? (hoy.Year - d.Year) * 12 + hoy.Month - d.Month : (int?)null,
            mesActualPagado = pagados.Contains(mesActual),
            adeudados,
            instalacionPaga = pagos.Any(p => p.Concepto == ConceptoPago.Instalacion),
            ultimoPago = ultimo is null ? null : new { ultimo.Fecha, ultimo.Monto, ultimo.Moneda, ultimo.Concepto },
            totalCobrado = pagos.GroupBy(p => p.Moneda).ToDictionary(x => x.Key, x => x.Sum(p => p.Monto)),
        };
    }

    static object Fila(Empresa e, List<Pago> pagos, int sinResponder, int usuarios, int clientes, int cerradas30, DateTime? ultima)
    {
        var hoy = Reloj.Hoy;
        return new
        {
            e.Id, e.Nombre, e.Rubro, e.Activa, e.Ambiente, e.PruebaHasta, e.Color, e.Mensualidad, e.Moneda,
            e.ContactoNombre, e.ContactoTelefono,
            creada = DateOnly.FromDateTime(Reloj.ALocal(e.CreadaEn)),
            diasDesdeAlta = hoy.DayNumber - DateOnly.FromDateTime(Reloj.ALocal(e.CreadaEn)).DayNumber,
            diasPrueba = e.Ambiente == Ambiente.Prueba && e.PruebaHasta is DateOnly h ? h.DayNumber - hoy.DayNumber : (int?)null,
            cuenta = Cuenta(e, pagos),
            sinResponder, usuarios, clientes, cerradas30,
            ultimaActividad = ultima is null ? null : (DateOnly?)DateOnly.FromDateTime(Reloj.ALocal(ultima.Value)),
        };
    }
}
