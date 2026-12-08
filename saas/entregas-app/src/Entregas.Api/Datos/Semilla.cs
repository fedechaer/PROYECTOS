using Microsoft.EntityFrameworkCore;

namespace Entregas.Api.Datos;

/// <summary>Datos inventados para probar: una distribuidora, 3 choferes y una semana de repartos.</summary>
public static class Semilla
{
    public const string ClaveDemo = "demo1234";

    public static async Task EjecutarAsync(AppDb db)
    {
        if (await db.Empresas.AnyAsync()) return;

        var empresa = new Empresa { Nombre = "Distribuidora Ejemplo" };
        db.Empresas.Add(empresa);
        await db.SaveChangesAsync();

        Usuario NuevoUsuario(string nombre, string email, Rol rol)
        {
            var u = new Usuario { EmpresaId = empresa.Id, Nombre = nombre, Email = email, Rol = rol };
            u.PasswordHash = Claves.Hash(u, ClaveDemo);
            return u;
        }

        db.Usuarios.Add(NuevoUsuario("Administrador", "admin@demo.uy", Rol.Admin));
        var choferes = new[]
        {
            NuevoUsuario("Martín", "martin@demo.uy", Rol.Chofer),
            NuevoUsuario("Lucía", "lucia@demo.uy", Rol.Chofer),
            NuevoUsuario("Diego", "diego@demo.uy", Rol.Chofer),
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
    }
}
