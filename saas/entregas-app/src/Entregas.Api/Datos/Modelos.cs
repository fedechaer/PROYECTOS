namespace Entregas.Api.Datos;

public enum Rol { Admin, Chofer }

public enum EstadoEntrega { Pendiente, Entregado, Parcial, Rechazado }

/// <summary>
/// A qué se dedica la empresa. Cambia el vocabulario de las pantallas (entrega/visita, chofer/técnico)
/// y qué se pide al cerrar (en servicio técnico: trabajo realizado y fotos de antes y después).
/// </summary>
public enum Rubro { Reparto, ServicioTecnico }

public enum TipoFoto { Antes, Despues, Otra }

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
    public Rubro Rubro { get; set; } = Rubro.Reparto;

    // Marca de la empresa: el panel, la app del celular y el comprobante salen con sus colores.
    public string Color { get; set; } = Marca.ColorPorDefecto;
    public string Fuente { get; set; } = Marca.FuentePorDefecto;
    public string? LogoArchivo { get; set; }
    /// <summary>Oscuro, Color (el color de la marca) o Claro.</summary>
    public string Encabezado { get; set; } = "Oscuro";
    /// <summary>Redondeados o Rectos.</summary>
    public string Bordes { get; set; } = "Redondeados";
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
    /// <summary>Notas fijas del cliente (ej: "tocar timbre de atrás", "estufa en el living").</summary>
    public string? Notas { get; set; }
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

    /// <summary>Reparto: la mercadería. Servicio técnico: el problema o pedido del cliente.</summary>
    public string Detalle { get; set; } = "";
    public EstadoEntrega Estado { get; set; } = EstadoEntrega.Pendiente;

    // Servicio técnico
    /// <summary>Equipo atendido (ej: "Estufa a leña Amesti 2"), para buscar después qué se le hizo.</summary>
    public string? Equipo { get; set; }
    /// <summary>Lo que hizo el técnico.</summary>
    public string? TrabajoRealizado { get; set; }
    public DateOnly? GarantiaHasta { get; set; }
    /// <summary>Vino de la planilla histórica (no la cerró nadie en la app: no tiene firma ni GPS).</summary>
    public bool Historica { get; set; }

    // Lo que completa el chofer al cerrar
    public string? Observacion { get; set; }
    public string? RecibioNombre { get; set; }
    public string? FirmaArchivo { get; set; }
    public double? Lat { get; set; }
    public double? Lng { get; set; }
    public DateTime? CerradaEn { get; set; }

    /// <summary>Identificador público del comprobante (lo que va en el link de WhatsApp).</summary>
    public string Token { get; set; } = Guid.NewGuid().ToString("N");

    /// <summary>Id que genera el celular al confirmar: si llega dos veces (mala señal), la segunda no hace nada.</summary>
    public string? IdCierre { get; set; }

    /// <summary>Se reabrió alguna vez (el comprobante lo muestra, para que quede a la vista).</summary>
    public bool Corregida { get; set; }

    public List<Movimiento> Movimientos { get; set; } = [];
    public List<Foto> Fotos { get; set; } = [];
}

/// <summary>Fotos de una entrega o visita (antes / después). Al corregir no se borran: quedan como no vigentes.</summary>
public class Foto : IDeEmpresa
{
    public int Id { get; set; }
    public int EmpresaId { get; set; }
    public int EntregaId { get; set; }
    public Entrega? Entrega { get; set; }
    public TipoFoto Tipo { get; set; }
    public string Archivo { get; set; } = "";
    public bool Vigente { get; set; } = true;
    public DateTime SubidaEn { get; set; } = DateTime.UtcNow;
}

/// <summary>Historial de cada entrega: quién hizo qué y cuándo. No se edita ni se borra.</summary>
public class Movimiento : IDeEmpresa
{
    public int Id { get; set; }
    public int EmpresaId { get; set; }
    public int EntregaId { get; set; }
    public Entrega? Entrega { get; set; }
    public int? UsuarioId { get; set; }
    public string Usuario { get; set; } = "";
    public DateTime Fecha { get; set; } = DateTime.UtcNow;
    public string Accion { get; set; } = "";
    public string? Detalle { get; set; }
}
