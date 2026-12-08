namespace Entregas.Api.Datos;

public enum Rol { Admin, Chofer }

public enum EstadoEntrega { Pendiente, Entregado, Parcial, Rechazado }

/// <summary>Todo lo que pertenece a una empresa (cliente del SaaS) implementa esto: así se filtra solo.</summary>
public interface IDeEmpresa
{
    int EmpresaId { get; set; }
}

public class Empresa
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public DateTime CreadaEn { get; set; } = DateTime.UtcNow;
}

public class Usuario : IDeEmpresa
{
    public int Id { get; set; }
    public int EmpresaId { get; set; }
    public string Nombre { get; set; } = "";
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public Rol Rol { get; set; }
    public bool Activo { get; set; } = true;
}

public class Cliente : IDeEmpresa
{
    public int Id { get; set; }
    public int EmpresaId { get; set; }
    public string Nombre { get; set; } = "";
    public string Direccion { get; set; } = "";
    public string? Telefono { get; set; }
}

public class Entrega : IDeEmpresa
{
    public int Id { get; set; }
    public int EmpresaId { get; set; }
    public DateOnly Fecha { get; set; }
    public int Orden { get; set; }

    public int ClienteId { get; set; }
    public Cliente? Cliente { get; set; }

    public int? ChoferId { get; set; }
    public Usuario? Chofer { get; set; }

    public string Detalle { get; set; } = "";
    public EstadoEntrega Estado { get; set; } = EstadoEntrega.Pendiente;

    // Lo que completa el chofer al cerrar
    public string? Observacion { get; set; }
    public string? RecibioNombre { get; set; }
    public string? FirmaArchivo { get; set; }
    public string? FotoArchivo { get; set; }
    public double? Lat { get; set; }
    public double? Lng { get; set; }
    public DateTime? CerradaEn { get; set; }

    /// <summary>Identificador público del comprobante (lo que va en el link de WhatsApp).</summary>
    public string Token { get; set; } = Guid.NewGuid().ToString("N");
}
