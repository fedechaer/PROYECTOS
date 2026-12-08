using Entregas.Api.Datos;
using Microsoft.EntityFrameworkCore;
using static Entregas.Api.Respuestas;

namespace Entregas.Api.Endpoints;

/// <summary>Lo que usa el dueño / despachante desde el panel web.</summary>
public static class AdminEndpoints
{
    public record NuevaEntregaReq(DateOnly? Fecha, int? ClienteId, string? Cliente, string? Direccion, string? Telefono, string? Detalle, int? ChoferId);
    public record EditarEntregaReq(int? ChoferId, string? Detalle);
    public record ImportarReq(DateOnly? Fecha, string? Texto);
    public record ChoferReq(string? Nombre, string? Email, string? Password);
    public record ActivoReq(bool Activo);
    public record ClienteReq(string? Nombre, string? Direccion, string? Telefono);

    public static void MapAdmin(this WebApplication app)
    {
        var g = app.MapGroup("/api").RequireAuthorization("admin");

        // ---------- Entregas ----------
        g.MapGet("/entregas", async (DateOnly? fecha, AppDb db) =>
        {
            var f = fecha ?? Reloj.Hoy;
            var lista = await db.Entregas.Include(e => e.Cliente).Include(e => e.Chofer)
                .Where(e => e.Fecha == f).OrderBy(e => e.Orden).ToListAsync();
            return Results.Ok(lista.Select(EntregaDto.De));
        });

        g.MapPost("/entregas", async (NuevaEntregaReq r, AppDb db) =>
        {
            if (string.IsNullOrWhiteSpace(r.Detalle)) return Error("Falta el detalle de la mercadería");
            if (r.ChoferId is int cid && !await EsChoferActivo(db, cid)) return Error("Chofer inválido");

            var cliente = await ResolverClienteAsync(db, r.ClienteId, r.Cliente, r.Direccion, r.Telefono);
            if (cliente is null) return Error("Falta el cliente (nombre y dirección)");

            var f = r.Fecha ?? Reloj.Hoy;
            var e = new Entrega
            {
                Fecha = f,
                Orden = await SiguienteOrdenAsync(db, f),
                Cliente = cliente,
                ChoferId = r.ChoferId,
                Detalle = r.Detalle.Trim(),
            };
            db.Entregas.Add(e);
            await db.SaveChangesAsync();
            await db.Entry(e).Reference(x => x.Chofer).LoadAsync();
            return Results.Created($"/api/entregas/{e.Id}", EntregaDto.De(e));
        });

        g.MapPut("/entregas/{id:int}", async (int id, EditarEntregaReq r, AppDb db) =>
        {
            var e = await db.Entregas.Include(x => x.Cliente).FirstOrDefaultAsync(x => x.Id == id);
            if (e is null) return Results.NotFound();
            if (e.Estado != EstadoEntrega.Pendiente) return Error("La entrega ya está cerrada", 409);
            if (r.ChoferId is int cid && !await EsChoferActivo(db, cid)) return Error("Chofer inválido");

            e.ChoferId = r.ChoferId;
            if (!string.IsNullOrWhiteSpace(r.Detalle)) e.Detalle = r.Detalle.Trim();
            await db.SaveChangesAsync();
            await db.Entry(e).Reference(x => x.Chofer).LoadAsync();
            return Results.Ok(EntregaDto.De(e));
        });

        g.MapDelete("/entregas/{id:int}", async (int id, AppDb db) =>
        {
            var e = await db.Entregas.FirstOrDefaultAsync(x => x.Id == id);
            if (e is null) return Results.NotFound();
            if (e.Estado != EstadoEntrega.Pendiente) return Error("No se puede borrar una entrega cerrada", 409);
            db.Entregas.Remove(e);
            await db.SaveChangesAsync();
            return Results.NoContent();
        });

        // Pegar desde Excel o subir un CSV: cliente;dirección;detalle;chofer
        g.MapPost("/entregas/importar", async (ImportarReq r, AppDb db) =>
        {
            var f = r.Fecha ?? Reloj.Hoy;
            var choferes = await db.Usuarios.Where(u => u.Rol == Rol.Chofer && u.Activo).ToListAsync();
            var orden = await SiguienteOrdenAsync(db, f);
            var creadas = 0;
            var errores = new List<string>();
            var lineas = (r.Texto ?? "").Replace("\r", "").Split('\n');

            for (var i = 0; i < lineas.Length; i++)
            {
                var linea = lineas[i].Trim();
                if (linea.Length == 0) continue;
                var sep = linea.Contains('\t') ? '\t' : linea.Contains(';') ? ';' : ',';
                var c = linea.Split(sep).Select(x => x.Trim().Trim('"').Trim()).ToArray();
                if (creadas == 0 && errores.Count == 0 && c[0].Equals("cliente", StringComparison.OrdinalIgnoreCase))
                    continue; // encabezado

                if (c.Length < 3 || c[0] == "" || c[1] == "" || c[2] == "")
                {
                    errores.Add($"Línea {i + 1}: faltan datos (cliente; dirección; detalle; chofer)");
                    continue;
                }

                Usuario? chofer = null;
                if (c.Length > 3 && c[3] != "")
                {
                    chofer = choferes.FirstOrDefault(u =>
                        u.Nombre.Equals(c[3], StringComparison.OrdinalIgnoreCase) ||
                        u.Email.Equals(c[3], StringComparison.OrdinalIgnoreCase));
                    if (chofer is null)
                    {
                        errores.Add($"Línea {i + 1}: no existe el chofer \"{c[3]}\"");
                        continue;
                    }
                }

                var cliente = await ResolverClienteAsync(db, null, c[0], c[1], null);
                db.Entregas.Add(new Entrega { Fecha = f, Orden = orden++, Cliente = cliente!, ChoferId = chofer?.Id, Detalle = c[2] });
                creadas++;
            }

            await db.SaveChangesAsync();
            return Results.Ok(new { creadas, errores });
        });

        // ---------- Tablero ----------
        g.MapGet("/tablero", async (DateOnly? fecha, AppDb db) =>
        {
            var f = fecha ?? Reloj.Hoy;
            var dia = await db.Entregas.Include(e => e.Cliente).Include(e => e.Chofer)
                .Where(e => e.Fecha == f).ToListAsync();
            int Cuantas(EstadoEntrega s) => dia.Count(e => e.Estado == s);
            static bool Problema(EstadoEntrega s) => s is EstadoEntrega.Parcial or EstadoEntrega.Rechazado;

            var desde = f.AddDays(-6);
            var semana = await db.Entregas.Where(e => e.Fecha >= desde && e.Fecha <= f)
                .Select(e => new { e.Fecha, e.Estado }).ToListAsync();

            return Results.Ok(new
            {
                fecha = f,
                total = dia.Count,
                pendientes = Cuantas(EstadoEntrega.Pendiente),
                entregadas = Cuantas(EstadoEntrega.Entregado),
                parciales = Cuantas(EstadoEntrega.Parcial),
                rechazadas = Cuantas(EstadoEntrega.Rechazado),
                porChofer = dia.GroupBy(e => e.Chofer?.Nombre ?? "Sin asignar")
                    .Select(x => new { chofer = x.Key, total = x.Count(), hechas = x.Count(e => e.Estado != EstadoEntrega.Pendiente) })
                    .OrderBy(x => x.chofer),
                incidencias = dia.Where(e => Problema(e.Estado)).OrderBy(e => e.CerradaEn)
                    .Select(e => new { e.Id, cliente = e.Cliente!.Nombre, e.Estado, e.Observacion, chofer = e.Chofer?.Nombre, hora = Reloj.Hora(e.CerradaEn), e.Token }),
                semana = Enumerable.Range(0, 7).Select(i => desde.AddDays(i)).Select(d => new
                {
                    fecha = d,
                    total = semana.Count(x => x.Fecha == d),
                    entregadas = semana.Count(x => x.Fecha == d && x.Estado == EstadoEntrega.Entregado),
                    conProblema = semana.Count(x => x.Fecha == d && Problema(x.Estado)),
                }),
            });
        });

        // ---------- Choferes ----------
        g.MapGet("/choferes", async (AppDb db) => Results.Ok(await db.Usuarios
            .Where(u => u.Rol == Rol.Chofer).OrderBy(u => u.Nombre)
            .Select(u => new { u.Id, u.Nombre, u.Email, u.Activo }).ToListAsync()));

        g.MapPost("/choferes", async (ChoferReq r, AppDb db) =>
        {
            var nombre = r.Nombre?.Trim();
            var email = (r.Email ?? "").Trim().ToLowerInvariant();
            if (string.IsNullOrEmpty(nombre)) return Error("Falta el nombre");
            if (!email.Contains('@')) return Error("Email inválido");
            if ((r.Password ?? "").Length < 6) return Error("La contraseña tiene que tener al menos 6 caracteres");
            if (await db.Usuarios.IgnoreQueryFilters().AnyAsync(u => u.Email == email))
                return Error("Ya existe un usuario con ese email", 409);

            var u = new Usuario { Nombre = nombre, Email = email, Rol = Rol.Chofer };
            u.PasswordHash = Claves.Hash(u, r.Password!);
            db.Usuarios.Add(u);
            await db.SaveChangesAsync();
            return Results.Created($"/api/choferes/{u.Id}", new { u.Id, u.Nombre, u.Email, u.Activo });
        });

        g.MapPut("/choferes/{id:int}/activo", async (int id, ActivoReq r, AppDb db) =>
        {
            var u = await db.Usuarios.FirstOrDefaultAsync(x => x.Id == id && x.Rol == Rol.Chofer);
            if (u is null) return Results.NotFound();
            u.Activo = r.Activo;
            await db.SaveChangesAsync();
            return Results.Ok(new { u.Id, u.Nombre, u.Email, u.Activo });
        });

        // ---------- Clientes ----------
        g.MapGet("/clientes", async (AppDb db) => Results.Ok(await db.Clientes.OrderBy(c => c.Nombre)
            .Select(c => new { c.Id, c.Nombre, c.Direccion, c.Telefono }).ToListAsync()));

        g.MapPut("/clientes/{id:int}", async (int id, ClienteReq r, AppDb db) =>
        {
            var c = await db.Clientes.FirstOrDefaultAsync(x => x.Id == id);
            if (c is null) return Results.NotFound();
            if (string.IsNullOrWhiteSpace(r.Nombre) || string.IsNullOrWhiteSpace(r.Direccion))
                return Error("Nombre y dirección son obligatorios");
            c.Nombre = r.Nombre.Trim();
            c.Direccion = r.Direccion.Trim();
            c.Telefono = string.IsNullOrWhiteSpace(r.Telefono) ? null : r.Telefono.Trim();
            await db.SaveChangesAsync();
            return Results.Ok(new { c.Id, c.Nombre, c.Direccion, c.Telefono });
        });
    }

    static Task<bool> EsChoferActivo(AppDb db, int id) =>
        db.Usuarios.AnyAsync(u => u.Id == id && u.Rol == Rol.Chofer && u.Activo);

    static async Task<int> SiguienteOrdenAsync(AppDb db, DateOnly f) =>
        (await db.Entregas.Where(x => x.Fecha == f).MaxAsync(x => (int?)x.Orden) ?? 0) + 1;

    /// <summary>Usa un cliente existente (por id o por nombre) o lo crea si es nuevo.</summary>
    static async Task<Cliente?> ResolverClienteAsync(AppDb db, int? id, string? nombre, string? direccion, string? telefono)
    {
        if (id is int cid) return await db.Clientes.FirstOrDefaultAsync(c => c.Id == cid);

        nombre = nombre?.Trim();
        if (string.IsNullOrEmpty(nombre)) return null;
        var clave = nombre.ToLower();
        var existente = db.Clientes.Local.FirstOrDefault(c => c.Nombre.ToLower() == clave)
                        ?? await db.Clientes.FirstOrDefaultAsync(c => c.Nombre.ToLower() == clave);
        if (existente is not null) return existente;

        if (string.IsNullOrWhiteSpace(direccion)) return null;
        var nuevo = new Cliente
        {
            Nombre = nombre,
            Direccion = direccion.Trim(),
            Telefono = string.IsNullOrWhiteSpace(telefono) ? null : telefono.Trim(),
        };
        db.Clientes.Add(nuevo);
        return nuevo;
    }
}
