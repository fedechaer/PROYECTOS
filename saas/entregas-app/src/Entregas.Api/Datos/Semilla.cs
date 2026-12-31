using Microsoft.EntityFrameworkCore;

namespace Entregas.Api.Datos;

/// <summary>Datos inventados para probar: una distribuidora, 3 choferes y una semana de repartos.</summary>
public static class Semilla
{
    public const string ClaveDemo = "demo1234";

    public static async Task EjecutarAsync(CentralDb central, FabricaDb fabrica)
    {
        if (await central.Empresas.AnyAsync()) return;
        await RepartoAsync(central, fabrica);
        await ServicioTecnicoAsync(central, fabrica);
        var sa = new SuperAdmin { Nombre = "Soporte", Email = "super@demo.uy" };
        sa.PasswordHash = Claves.Hash(sa, ClaveDemo);
        central.SuperAdmins.Add(sa);
        await central.SaveChangesAsync();
        await GestionAsync(central);
    }

    /// <summary>Para ver la web de gestión con algo: antigüedad, pagos (uno al día y otro que debe) y una consulta.</summary>
    static async Task GestionAsync(CentralDb central)
    {
        var hoy = Reloj.Hoy;
        var mes = (int m) => hoy.AddMonths(m).ToString("yyyy-MM");
        var reparto = await central.Empresas.FirstAsync(e => e.Nombre == "Distribuidora Ejemplo");
        var service = await central.Empresas.FirstAsync(e => e.Nombre == "Service Ejemplo");
        reparto.EnProduccionDesde = hoy.AddMonths(-4);
        reparto.ContactoNombre = "Andrés (dueño)";
        reparto.ContactoTelefono = "099 100 200";
        service.EnProduccionDesde = hoy.AddMonths(-2);
        service.ContactoNombre = "Laura (oficina)";
        service.ContactoTelefono = "099 300 400";
        central.Pagos.Add(new Pago { EmpresaId = reparto.Id, Fecha = hoy.AddMonths(-4), Monto = 100, Concepto = ConceptoPago.Instalacion });
        for (var i = -4; i <= 0; i++)
            central.Pagos.Add(new Pago { EmpresaId = reparto.Id, Fecha = hoy.AddMonths(i), Monto = 100, Periodo = mes(i) });
        central.Pagos.Add(new Pago { EmpresaId = service.Id, Fecha = hoy.AddMonths(-2), Monto = 100, Concepto = ConceptoPago.Instalacion });
        central.Pagos.Add(new Pago { EmpresaId = service.Id, Fecha = hoy.AddMonths(-2), Monto = 100, Periodo = mes(-2) });
        central.Mensajes.Add(new Mensaje { EmpresaId = service.Id, De = "Laura", Fecha = DateTime.UtcNow.AddHours(-3),
            Texto = "Hola, ¿se puede agregar un campo para el número de serie del equipo?" });
        await central.SaveChangesAsync();
    }

    /// <summary>
    /// Súper administrador real: se define con Super:Email, Super:Clave y Super:Nombre (variables de entorno o
    /// user-secrets, nunca en el repositorio). Si ya existe, no se toca.
    /// </summary>
    public static async Task SuperAdminDesdeConfigAsync(CentralDb central, IConfiguration cfg)
    {
        var email = cfg["Super:Email"]?.Trim().ToLowerInvariant();
        var clave = cfg["Super:Clave"];
        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(clave) || await central.SuperAdmins.AnyAsync(a => a.Email == email)) return;
        var sa = new SuperAdmin { Nombre = cfg["Super:Nombre"] ?? "Soporte", Email = email };
        sa.PasswordHash = Claves.Hash(sa, clave);
        central.SuperAdmins.Add(sa);
        await central.SaveChangesAsync();
    }

    static async Task<Empresa> NuevaEmpresaAsync(CentralDb central, Empresa e)
    {
        e.Carpeta = Almacen.NombreCarpeta(e.Nombre);
        e.Ambiente = Ambiente.Produccion; // las empresas de ejemplo no tienen prueba que vencer
        if (string.IsNullOrEmpty(e.ModulosJson)) e.Modulos = Modulos.PorDefecto(e.Rubro);
        central.Empresas.Add(e);
        await central.SaveChangesAsync();
        return e;
    }

    /// <summary>Anota en el índice de logins a todos los usuarios de la base de la empresa.</summary>
    static async Task CuentasAsync(CentralDb central, AppDb db)
    {
        foreach (var u in await db.Usuarios.ToListAsync())
            central.Cuentas.Add(new Cuenta { Email = u.Email, EmpresaId = u.EmpresaId, UsuarioId = u.Id });
        await central.SaveChangesAsync();
    }

    static Usuario NuevoUsuario(int empresaId, string nombre, string email, Rol rol)
    {
        var u = new Usuario { EmpresaId = empresaId, Nombre = nombre, Email = email, Rol = rol };
        u.PasswordHash = Claves.Hash(u, ClaveDemo);
        return u;
    }

    static async Task RepartoAsync(CentralDb central, FabricaDb fabrica)
    {

        var empresa = await NuevaEmpresaAsync(central, new Empresa { Nombre = "Distribuidora Ejemplo" });
        using var db = fabrica.Abrir(empresa.Id);

        db.Usuarios.Add(NuevoUsuario(empresa.Id, "Administrador", "admin@demo.uy", Rol.Admin));
        var choferes = new[]
        {
            NuevoUsuario(empresa.Id, "Martín", "martin@demo.uy", Rol.Chofer),
            NuevoUsuario(empresa.Id, "Lucía", "lucia@demo.uy", Rol.Chofer),
            NuevoUsuario(empresa.Id, "Diego", "diego@demo.uy", Rol.Chofer),
        };
        db.Usuarios.AddRange(choferes);

        var clientes = new (string Nombre, string Direccion, string Tel)[]
        {
            ("Almacén La Esquina", "Av. Italia 4321", "099100001"),
            ("Autoservice del Puerto", "Rambla O'Higgins 4600", "099100002"),
            ("Bar Central", "Michigan 1550", "099100003"),
            ("Rotisería Sur", "Amazonas 1390", "099100004"),
            ("Super Familiar", "Comercio 2210", "099100005"),
            ("Club Deportivo Este", "Hipólito Yrigoyen 1700", "099100006"),
            ("Panadería Centro", "Concepción del Uruguay 1300", "099100007"),
            ("Kiosco Plaza", "Orinoco 5012", "099100008"),
            ("Minimercado Lido", "Av. Bolivia 2050", "099100009"),
            ("Cantina Escolar 112", "Mataojo 1980", "099100010"),
        }.Select(c => new Cliente { EmpresaId = empresa.Id, Nombre = c.Nombre, Direccion = c.Direccion, Telefono = c.Tel }).ToList();
        db.Clientes.AddRange(clientes);
        await db.SaveChangesAsync();

        string[] detalles =
        [
            "10 cajones agua 2L · 4 fardos refresco",
            "6 cajones cerveza · 2 bidones 20L",
            "3 fardos refresco · 1 caja snacks",
            "8 cajones cerveza · 4 cajones agua",
            "20 cajones agua · 10 fardos refresco",
            "6 bidones 20L",
            "4 cajones agua · 2 fardos refresco",
        ];
        string[] receptores = ["Carlos P.", "Ana G.", "Jorge M.", "Silvia R.", "Pablo D.", "Mónica F."];
        string[] faltantes = ["Faltaron 2 cajones de cerveza", "Llegó 1 fardo dañado", "Pidieron menos agua"];
        string[] rechazos = ["Local cerrado", "No tenían para pagar", "Pedido duplicado"];

        var rnd = new Random(7);
        var hoy = Reloj.Hoy;
        for (var d = -6; d <= 0; d++)
        {
            var fecha = hoy.AddDays(d);
            if (d < 0 && fecha.DayOfWeek == DayOfWeek.Sunday) continue;
            var cantidad = d == 0 ? 9 : rnd.Next(8, 13);

            for (var i = 0; i < cantidad; i++)
            {
                var e = new Entrega
                {
                    EmpresaId = empresa.Id,
                    Fecha = fecha,
                    Orden = i + 1,
                    ClienteId = clientes[(i + d + 7) % clientes.Count].Id,
                    ChoferId = choferes[i % choferes.Length].Id,
                    Detalle = detalles[rnd.Next(detalles.Length)],
                };

                // Días anteriores: todo cerrado. Hoy: las 4 primeras ya hechas.
                var cerrada = d < 0 || i < 4;
                if (cerrada)
                {
                    var p = (i * 37 + (d + 7) * 53) % 100 / 100.0; // reparto parejo: ~1 de cada 8 con problema
                    e.Estado = d == 0 && i == 1 ? EstadoEntrega.Parcial
                        : p < .82 ? EstadoEntrega.Entregado
                        : p < .93 ? EstadoEntrega.Parcial
                        : EstadoEntrega.Rechazado;
                    e.RecibioNombre = e.Estado == EstadoEntrega.Rechazado ? null : receptores[rnd.Next(receptores.Length)];
                    e.Observacion = e.Estado switch
                    {
                        EstadoEntrega.Parcial => faltantes[rnd.Next(faltantes.Length)],
                        EstadoEntrega.Rechazado => rechazos[rnd.Next(rechazos.Length)],
                        _ => null,
                    };
                    e.CerradaEn = Reloj.AUtc(fecha.ToDateTime(new TimeOnly(8 + i / 2, rnd.Next(60))));
                }
                db.Entregas.Add(e);
            }
        }
        await db.SaveChangesAsync();
        await CuentasAsync(central, db);
    }

    /// <summary>Un service de estufas y cocinas: 2 técnicos, clientes con historial de 2 años y la agenda de hoy.</summary>
    static async Task ServicioTecnicoAsync(CentralDb central, FabricaDb fabrica)
    {
        var nueva = new Empresa { Nombre = "Service Ejemplo", Rubro = Rubro.ServicioTecnico, Color = "#b4411e", Fuente = "Montserrat", Encabezado = "Color", Bordes = "Rectos" };
        // Ejemplo de configuración a medida: dos campos propios que carga el técnico al terminar.
        nueva.Campos =
        [
            new CampoExtra { Clave = "monto", Nombre = "Monto cobrado", Tipo = TipoCampo.Numero, Momento = MomentoCampo.Cierre, EnComprobante = true },
            new CampoExtra { Clave = "pago", Nombre = "Forma de pago", Tipo = TipoCampo.Lista, Opciones = ["Efectivo", "Transferencia", "Tarjeta"], Momento = MomentoCampo.Cierre, EnComprobante = true },
        ];
        var empresa = await NuevaEmpresaAsync(central, nueva);
        using var db = fabrica.Abrir(empresa.Id);

        db.Usuarios.Add(NuevoUsuario(empresa.Id, "Oficina", "service@demo.uy", Rol.Admin));
        var tecnicos = new[]
        {
            NuevoUsuario(empresa.Id, "Pablo", "pablo@demo.uy", Rol.Chofer),
            NuevoUsuario(empresa.Id, "Sofía", "sofia@demo.uy", Rol.Chofer),
        };
        db.Usuarios.AddRange(tecnicos);

        var clientes = new (string Nombre, string Dir, string Tel, string Equipo)[]
        {
            ("María Rodríguez", "Av. Italia 3520, Malvín", "099 210 001", "Estufa a leña Amesti 2"),
            ("Jorge Fernández", "Rivera 2890, Pocitos", "099 210 002", "Cocina Orbis 4 hornallas"),
            ("Ana Martínez", "Bvar. Artigas 1450, Parque Batlle", "099 210 003", "Estufa a pellet Ecofire"),
            ("Carlos Pereira", "Av. Giannattasio km 21, Shangrilá", "099 210 004", "Estufa a leña Tromen"),
            ("Laura Silva", "Comercio 1890, La Blanqueada", "099 210 005", "Cocina James 60cm"),
            ("Restaurante El Fogón", "San José 1080, Centro", "2900 1234", "Cocina industrial 6 hornallas"),
            ("Graciela Núñez", "Av. Bolivia 2310, Carrasco", "099 210 007", "Estufa a leña Amesti 3"),
            ("Ricardo Gómez", "Camino Carrasco 5600, Punta Gorda", "099 210 008", "Calefactor a gas Volcan"),
        };
        var lista = clientes.Select(c => new Cliente { EmpresaId = empresa.Id, Nombre = c.Nombre, Direccion = c.Dir, Telefono = c.Tel }).ToList();
        lista[0].Notas = "Perro en el fondo, tocar timbre.";
        lista[5].Notas = "Atender antes de las 11 (abren al mediodía).";
        db.Clientes.AddRange(lista);
        await db.SaveChangesAsync();

        (string Problema, string Trabajo)[] trabajos =
        [
            ("No tira bien, larga humo", "Limpieza de ducto y cambio de burlete de puerta"),
            ("Vidrio rajado", "Cambio de vidrio vitrocerámico"),
            ("Mantenimiento anual", "Limpieza general, revisión de juntas y regulación de tiraje"),
            ("Hornalla no prende", "Cambio de bujía y limpieza de inyector"),
            ("Horno no calienta parejo", "Cambio de termostato"),
            ("Pierde gas", "Cambio de válvula y prueba de estanqueidad"),
        ];
        var rnd = new Random(11);
        var hoy = Reloj.Hoy;

        // Historial: 2 o 3 visitas por cliente en los últimos dos años (como si vinieran de la planilla).
        for (var i = 0; i < lista.Count; i++)
        {
            var visitas = 2 + i % 2;
            for (var v = 0; v < visitas; v++)
            {
                var t = trabajos[(i + v * 2) % trabajos.Length];
                var fecha = hoy.AddDays(-(30 + v * 210 + rnd.Next(60)));
                db.Entregas.Add(new Entrega
                {
                    EmpresaId = empresa.Id, Fecha = fecha, Orden = 0, ClienteId = lista[i].Id,
                    ChoferId = tecnicos[(i + v) % 2].Id, Detalle = t.Problema, Equipo = clientes[i].Equipo,
                    TrabajoRealizado = t.Trabajo, Estado = EstadoEntrega.Entregado, RecibioNombre = lista[i].Nombre.Split(' ')[0],
                    GarantiaHasta = v == 0 ? fecha.AddMonths(6) : null, Historica = v > 0,
                    CerradaEn = Reloj.AUtc(fecha.ToDateTime(new TimeOnly(10 + v, 15))),
                });
            }
        }

        // Agenda de hoy: 5 visitas, la primera ya terminada.
        (int Cliente, string Problema, int Tecnico)[] hoyAgenda =
        [
            (0, "Mantenimiento anual", 0), (1, "Hornalla no prende", 0), (6, "Vidrio rajado", 0),
            (3, "No tira bien, larga humo", 1), (5, "Horno no calienta parejo", 1),
        ];
        for (var i = 0; i < hoyAgenda.Length; i++)
        {
            var (c, problema, tec) = hoyAgenda[i];
            var e = new Entrega
            {
                EmpresaId = empresa.Id, Fecha = hoy, Orden = i + 1, ClienteId = lista[c].Id, ChoferId = tecnicos[tec].Id,
                Detalle = problema, Equipo = clientes[c].Equipo,
            };
            if (i == 0)
            {
                e.Estado = EstadoEntrega.Entregado;
                e.TrabajoRealizado = "Limpieza general, cambio de burlete y regulación de tiraje";
                e.RecibioNombre = "María";
                e.GarantiaHasta = hoy.AddMonths(3);
                e.CerradaEn = Reloj.AUtc(hoy.ToDateTime(new TimeOnly(9, 40)));
            }
            db.Entregas.Add(e);
        }
        await db.SaveChangesAsync();
        await CuentasAsync(central, db);
    }
}
