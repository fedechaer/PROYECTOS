using Entregas.Api.Datos;
using Microsoft.EntityFrameworkCore;
using static Entregas.Api.Respuestas;

namespace Entregas.Api.Endpoints;

/// <summary>Lo que usa el dueño / despachante desde el panel web.</summary>
public static class AdminEndpoints
{
    public record NuevaEntregaReq(DateOnly? Fecha, int? ClienteId, string? Cliente, string? Direccion, string? Telefono, string? Detalle, int? ChoferId, string? Equipo = null,
        Dictionary<string, string?>? Extras = null);
    public record EditarEntregaReq(int? ChoferId, string? Detalle, string? Equipo = null);
    public record OrdenReq(DateOnly? Fecha, int[]? Ids);
    public record ReabrirReq(string? Motivo);
    public record ImportarReq(DateOnly? Fecha, string? Texto);
    public record ChoferReq(string? Nombre, string? Email, string? Password);
    public record ActivoReq(bool Activo);
    public record ClienteReq(string? Nombre, string? Direccion, string? Telefono, string? Notas = null);

    public static void MapAdmin(this WebApplication app)
    {
        var g = app.MapGroup("/api").RequireAuthorization("admin");

        // ---------- Entregas ----------
        g.MapGet("/entregas", async (DateOnly? fecha, AppDb db) =>
        {
            var f = fecha ?? Reloj.Hoy;
            var lista = await db.EntregasCompletas
                .Where(e => e.Fecha == f).OrderBy(e => e.Orden).ToListAsync();
            return Results.Ok(lista.Select(EntregaDto.De));
        });

        g.MapPost("/entregas", async (NuevaEntregaReq r, AppDb db, CentralDb central) =>
        {
            var emp = await central.Empresas.FirstAsync(x => x.Id == db.EmpresaActual);
            var detalle = Validar.Requerido(r.Detalle, "el detalle", Validar.Detalle);
            var equipo = emp.Modulos.Equipo ? Validar.Opcional(r.Equipo, "el equipo", Validar.Equipo) : null;
            var extras = Configuracion.LeerExtras(emp.Campos, MomentoCampo.Alta, k => r.Extras?.GetValueOrDefault(k), true);
            var f = Validar.Fecha(r.Fecha);
            if (r.ChoferId is int cid && !await EsChoferActivo(db, cid)) return Error("Chofer inválido");

            var cliente = await ResolverClienteAsync(db, r.ClienteId, r.Cliente, r.Direccion, r.Telefono);
            if (cliente is null) return Error("Falta el cliente (nombre y dirección)");

            var e = new Entrega
            {
                Fecha = f,
                Orden = await SiguienteOrdenAsync(db, f),
                Cliente = cliente,
                ChoferId = r.ChoferId,
                Detalle = detalle,
                Equipo = equipo,
                Extras = extras,
            };
            db.Entregas.Add(e);
            db.Registrar(e, Acciones.Creada, detalle);
            await db.SaveChangesAsync();
            await db.Entry(e).Reference(x => x.Chofer).LoadAsync();
            return Results.Created($"/api/entregas/{e.Id}", EntregaDto.De(e));
        });

        g.MapPut("/entregas/{id:int}", async (int id, EditarEntregaReq r, AppDb db) =>
        {
            var e = await db.EntregasCompletas.FirstOrDefaultAsync(x => x.Id == id);
            if (e is null) return Results.NotFound();
            if (e.Estado != EstadoEntrega.Pendiente) return Error("La entrega ya está cerrada; para corregirla hay que reabrirla", 409);

            if (r.ChoferId != e.ChoferId)
            {
                Usuario? nuevo = null;
                if (r.ChoferId is int cid)
                {
                    nuevo = await db.Usuarios.FirstOrDefaultAsync(u => u.Id == cid && u.Rol == Rol.Chofer && u.Activo);
                    if (nuevo is null) return Error("Chofer inválido");
                }
                db.Registrar(e, Acciones.Asignada, $"{e.Chofer?.Nombre ?? "Sin asignar"} → {nuevo?.Nombre ?? "Sin asignar"}");
                e.ChoferId = nuevo?.Id;
                e.Chofer = nuevo;
            }

            var detalle = Validar.Opcional(r.Detalle, "el detalle", Validar.Detalle);
            if (detalle is not null && detalle != e.Detalle)
            {
                db.Registrar(e, Acciones.Editada, $"Detalle: {e.Detalle} → {detalle}");
                e.Detalle = detalle;
            }

            var equipo = Validar.Opcional(r.Equipo, "el equipo", Validar.Equipo);
            if (equipo is not null && equipo != e.Equipo)
            {
                db.Registrar(e, Acciones.Editada, $"Equipo: {e.Equipo ?? "—"} → {equipo}");
                e.Equipo = equipo;
            }

            await db.SaveChangesAsync();
            return Results.Ok(EntregaDto.De(e));
        });

        // Orden de las paradas del día: se manda la lista completa de ids en el orden nuevo.
        g.MapPut("/entregas/orden", async (OrdenReq r, AppDb db) =>
        {
            var f = r.Fecha ?? Reloj.Hoy;
            var ids = r.Ids ?? [];
            var delDia = await db.Entregas.Where(e => e.Fecha == f).ToListAsync();
            if (ids.Length != delDia.Count || ids.Distinct().Count() != ids.Length || !delDia.All(e => ids.Contains(e.Id)))
                return Error("La lista tiene que incluir todas las entregas del día, una sola vez");

            for (var i = 0; i < ids.Length; i++)
                delDia.First(e => e.Id == ids[i]).Orden = i + 1;
            await db.SaveChangesAsync();
            return Results.NoContent();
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

        // Corregir una entrega cerrada: vuelve a Pendiente y lo que tenía queda guardado en el historial.
        g.MapPost("/entregas/{id:int}/reabrir", async (int id, ReabrirReq r, AppDb db) =>
        {
            var motivo = Validar.Requerido(r.Motivo, "el motivo de la corrección", Validar.Observacion);
            var e = await db.EntregasCompletas.FirstOrDefaultAsync(x => x.Id == id);
            if (e is null) return Results.NotFound();
            if (e.Estado == EstadoEntrega.Pendiente) return Error("La entrega no está cerrada", 409);

            var antes = $"Estaba {e.Estado} ({Reloj.Hora(e.CerradaEn)}, {e.Chofer?.Nombre ?? "sin chofer"})"
                        + (e.RecibioNombre is null ? "" : $" · recibió {e.RecibioNombre}")
                        + (e.Observacion is null ? "" : $" · obs: {e.Observacion}")
                        + (e.TrabajoRealizado is null ? "" : $" · trabajo: {e.TrabajoRealizado}")
                        + (e.GarantiaHasta is null ? "" : $" · garantía hasta {e.GarantiaHasta:dd/MM/yyyy}")
                        + (e.FirmaArchivo is null ? "" : $" · firma: {e.FirmaArchivo}")
                        + string.Concat(e.Fotos.Where(x => x.Vigente).Select(x => $" · foto {x.Tipo}: {x.Archivo}"))
                        + string.Concat(e.Extras.Select(x => $" · {x.Key}: {x.Value}"))
                        + $". Motivo: {motivo}";
            db.Registrar(e, Acciones.Reabierta, antes);

            // Las fotos no se borran: quedan guardadas pero ya no salen en el comprobante.
            foreach (var foto in e.Fotos) foto.Vigente = false;
            e.Estado = EstadoEntrega.Pendiente;
            e.RecibioNombre = e.Observacion = e.FirmaArchivo = e.IdCierre = e.TrabajoRealizado = null;
            e.GarantiaHasta = null;
            e.Lat = e.Lng = null;
            e.CerradaEn = null;
            e.Corregida = true;
            await db.SaveChangesAsync();
            return Results.Ok(EntregaDto.De(e));
        });

        g.MapGet("/entregas/{id:int}/historial", async (int id, AppDb db) =>
        {
            if (!await db.Entregas.AnyAsync(e => e.Id == id)) return Results.NotFound();
            var movs = await db.Movimientos.Where(m => m.EntregaId == id).OrderBy(m => m.Id).ToListAsync();
            return Results.Ok(movs.Select(m => new
            {
                m.Accion,
                m.Detalle,
                m.Usuario,
                fecha = DateOnly.FromDateTime(Reloj.ALocal(m.Fecha)),
                hora = Reloj.Hora(m.Fecha),
            }));
        });

        // Pegar desde Excel o subir un CSV: cliente;dirección;detalle;chofer[;equipo]
        g.MapPost("/entregas/importar", async (ImportarReq r, AppDb db, CentralDb central) =>
        {
            if (!(await central.Empresas.FirstAsync(x => x.Id == db.EmpresaActual)).Modulos.Importar)
                return Error("La importación no está habilitada para esta empresa", 403);
            var f = Validar.Fecha(r.Fecha);
            if ((r.Texto ?? "").Length > 200_000) return Error("El archivo es demasiado grande (máximo ~2000 filas)");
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

                try
                {
                    Usuario? chofer = null;
                    if (c.Length > 3 && c[3] != "")
                    {
                        chofer = choferes.FirstOrDefault(u =>
                            u.Nombre.Equals(c[3], StringComparison.OrdinalIgnoreCase) ||
                            u.Email.Equals(c[3], StringComparison.OrdinalIgnoreCase));
                        if (chofer is null) throw new ValidacionException($"no existe el chofer \"{c[3]}\"");
                    }

                    var detalle = Validar.Requerido(c[2], "el detalle", Validar.Detalle);
                    var cliente = await ResolverClienteAsync(db, null, c[0], c[1], null);
                    var equipo = c.Length > 4 ? Validar.Opcional(c[4], "el equipo", Validar.Equipo) : null;
                    var e = new Entrega { Fecha = f, Orden = orden++, Cliente = cliente!, ChoferId = chofer?.Id, Detalle = detalle, Equipo = equipo };
                    db.Entregas.Add(e);
                    db.Registrar(e, Acciones.Importada, detalle);
                    creadas++;
                }
                catch (ValidacionException ex)
                {
                    errores.Add($"Línea {i + 1}: {ex.Message}");
                }
            }

            await db.SaveChangesAsync();
            return Results.Ok(new { creadas, errores });
        });

        // ---------- Tablero ----------
        g.MapGet("/tablero", async (DateOnly? fecha, AppDb db) =>
        {
            var f = fecha ?? Reloj.Hoy;
            var dia = await db.EntregasCompletas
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

        g.MapPost("/choferes", async (ChoferReq r, AppDb db, CentralDb central, FabricaDb fabrica) =>
        {
            var nombre = Validar.Requerido(r.Nombre, "el nombre", Validar.Nombre);
            var email = Validar.Email(r.Email);
            var clave = Validar.Clave(r.Password);
            if (await central.EmailUsadoAsync(email))
                return Error("Ya existe un usuario con ese email", 409);

            var u = await Empresas.AgregarUsuarioAsync(central, fabrica, db.EmpresaActual, nombre, email, clave, Rol.Chofer);
            return Results.Created($"/api/choferes/{u.Id}", new { u.Id, u.Nombre, u.Email, u.Activo });
        });

        // Editar nombre/email. La contraseña es opcional: si viene, se la resetea (el chofer después la cambia).
        g.MapPut("/choferes/{id:int}", async (int id, ChoferReq r, AppDb db, CentralDb central) =>
        {
            var u = await db.Usuarios.FirstOrDefaultAsync(x => x.Id == id && x.Rol == Rol.Chofer);
            if (u is null) return Results.NotFound();
            var nombre = Validar.Requerido(r.Nombre, "el nombre", Validar.Nombre);
            var email = Validar.Email(r.Email);
            if (email != u.Email && await central.EmailUsadoAsync(email, db.EmpresaActual, u.Id))
                return Error("Ya existe un usuario con ese email", 409);
            var cuenta = await central.Cuentas.FirstAsync(c => c.EmpresaId == db.EmpresaActual && c.UsuarioId == u.Id);
            cuenta.Email = email;
            await central.SaveChangesAsync();
            u.Nombre = nombre;
            u.Email = email;
            if (!string.IsNullOrEmpty(r.Password)) u.PasswordHash = Claves.Hash(u, Validar.Clave(r.Password));
            await db.SaveChangesAsync();
            return Results.Ok(new { u.Id, u.Nombre, u.Email, u.Activo });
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
        // Con cantidad de visitas y la última fecha: al llamar un cliente viejo se lo encuentra por nombre o teléfono.
        g.MapGet("/clientes", async (AppDb db) =>
        {
            var resumen = await db.Entregas.GroupBy(e => e.ClienteId)
                .Select(x => new { ClienteId = x.Key, Cantidad = x.Count(), Ultima = x.Max(e => e.Fecha) })
                .ToDictionaryAsync(x => x.ClienteId);
            var lista = await db.Clientes.OrderBy(c => c.Nombre).ToListAsync();
            return Results.Ok(lista.Select(c => new
            {
                c.Id, c.Nombre, c.Direccion, c.Telefono, c.Notas,
                visitas = resumen.GetValueOrDefault(c.Id)?.Cantidad ?? 0,
                ultima = resumen.GetValueOrDefault(c.Id)?.Ultima,
            }));
        });

        g.MapPut("/clientes/{id:int}", async (int id, ClienteReq r, AppDb db) =>
        {
            var c = await db.Clientes.FirstOrDefaultAsync(x => x.Id == id);
            if (c is null) return Results.NotFound();
            var nombre = Validar.Requerido(r.Nombre, "el nombre", Validar.Nombre);
            if (!nombre.Equals(c.Nombre, StringComparison.OrdinalIgnoreCase) &&
                await db.Clientes.AnyAsync(x => x.Id != id && x.Nombre.ToLower() == nombre.ToLower()))
                return Error("Ya hay otro cliente con ese nombre", 409);
            c.Nombre = nombre;
            c.Direccion = Validar.Requerido(r.Direccion, "la dirección", Validar.Direccion);
            c.Telefono = Validar.Telefono(r.Telefono);
            c.Notas = Validar.Opcional(r.Notas, "las notas", Validar.Notas);
            await db.SaveChangesAsync();
            return Results.Ok(new { c.Id, c.Nombre, c.Direccion, c.Telefono, c.Notas });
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

        nombre = Validar.Opcional(nombre, "el nombre del cliente", Validar.Nombre);
        if (nombre is null) return null;
        var clave = nombre.ToLower();
        var existente = db.Clientes.Local.FirstOrDefault(c => c.Nombre.ToLower() == clave)
                        ?? await db.Clientes.FirstOrDefaultAsync(c => c.Nombre.ToLower() == clave);
        if (existente is not null) return existente;

        var dir = Validar.Opcional(direccion, "la dirección", Validar.Direccion);
        if (dir is null) return null;
        var nuevo = new Cliente { Nombre = nombre, Direccion = dir, Telefono = Validar.Telefono(telefono) };
        db.Clientes.Add(nuevo);
        return nuevo;
    }
}
