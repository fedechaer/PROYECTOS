using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace Entregas.Api.Datos;

/// <summary>
/// Base central (datos/central.db): solo qué empresas existen, cómo está configurada cada una y qué email
/// pertenece a qué empresa. Los datos de trabajo (clientes, visitas, fotos) de cada empresa viven en su propia
/// base y su propia carpeta: datos/empresas/{carpeta}/.
/// </summary>
public class CentralDb(DbContextOptions<CentralDb> options) : DbContext(options)
{
    public DbSet<Empresa> Empresas => Set<Empresa>();
    public DbSet<Cuenta> Cuentas => Set<Cuenta>();
    public DbSet<SuperAdmin> SuperAdmins => Set<SuperAdmin>();
    public DbSet<Pago> Pagos => Set<Pago>();
    public DbSet<Mensaje> Mensajes => Set<Mensaje>();
    public DbSet<Prospecto> Prospectos => Set<Prospecto>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Empresa>(e =>
        {
            e.HasIndex(x => x.Carpeta).IsUnique();
            e.Property(x => x.Rubro).HasConversion<string>();
            e.Property(x => x.Ambiente).HasConversion<string>(); // la migración deja en Produccion a las que ya existían
        });
        b.Entity<Cuenta>(e =>
        {
            e.HasIndex(x => x.Email).IsUnique();
            e.HasIndex(x => new { x.EmpresaId, x.UsuarioId }).IsUnique();
            e.HasOne<Empresa>().WithMany().HasForeignKey(x => x.EmpresaId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<SuperAdmin>(e => e.HasIndex(x => x.Email).IsUnique());
        b.Entity<Pago>(e =>
        {
            e.HasIndex(x => new { x.EmpresaId, x.Fecha });
            e.Property(x => x.Concepto).HasConversion<string>();
            e.HasOne<Empresa>().WithMany().HasForeignKey(x => x.EmpresaId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<Mensaje>(e =>
        {
            e.HasIndex(x => new { x.EmpresaId, x.Fecha });
            e.HasOne<Empresa>().WithMany().HasForeignKey(x => x.EmpresaId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<Prospecto>(e =>
        {
            e.HasIndex(x => x.Clave).IsUnique();
            e.HasIndex(x => x.Estado);
        });
    }

    /// <summary>¿El email ya lo usa alguien (de cualquier empresa, o un súper administrador)?</summary>
    public async Task<bool> EmailUsadoAsync(string email, int? salvoEmpresa = null, int? salvoUsuario = null) =>
        await SuperAdmins.AnyAsync(a => a.Email == email) ||
        await Cuentas.AnyAsync(c => c.Email == email && !(c.EmpresaId == salvoEmpresa && c.UsuarioId == salvoUsuario));
}

public class Empresa
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    /// <summary>Nombre de la carpeta de la empresa (datos/empresas/{Carpeta}). No cambia nunca.</summary>
    public string Carpeta { get; set; } = "";
    public DateTime CreadaEn { get; set; } = DateTime.UtcNow;
    /// <summary>Si no paga o deja de usarlo: nadie de la empresa puede entrar, pero los datos quedan.</summary>
    public bool Activa { get; set; } = true;
    public Rubro Rubro { get; set; } = Rubro.Reparto;

    /// <summary>
    /// Prueba: las semanas gratis, contra la base de prueba. Produccion: la base real. Son dos bases separadas
    /// (y pueden estar en discos distintos: Datos:Carpeta y Datos:CarpetaPrueba).
    /// </summary>
    public Ambiente Ambiente { get; set; } = Ambiente.Prueba;
    /// <summary>Hasta cuándo va la prueba (solo informativo: se muestra en el panel; no corta el acceso).</summary>
    public DateOnly? PruebaHasta { get; set; }
    /// <summary>Desde cuándo usa la base de producción (desde ahí se cuentan las mensualidades).</summary>
    public DateOnly? EnProduccionDesde { get; set; }

    // Ficha comercial: la ve y la edita solo el súper administrador (web de gestión).
    public string? ContactoNombre { get; set; }
    public string? ContactoTelefono { get; set; }
    public string? ContactoEmail { get; set; }
    /// <summary>Mensualidad acordada (sin IVA). Cada empresa puede tener la suya.</summary>
    public decimal Mensualidad { get; set; } = 100;
    public string Moneda { get; set; } = "USD";
    public string? NotasGestion { get; set; }

    // Marca
    public string Color { get; set; } = Marca.ColorPorDefecto;
    public string Fuente { get; set; } = Marca.FuentePorDefecto;
    public string? LogoArchivo { get; set; }
    public string Encabezado { get; set; } = "Oscuro";
    public string Bordes { get; set; } = "Redondeados";

    // Configuración a medida (JSON): qué módulos usa, qué campos propios tiene y cómo llama a las cosas.
    public string ModulosJson { get; set; } = "";
    public string CamposJson { get; set; } = "[]";
    public string VocabularioJson { get; set; } = "{}";

    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    [NotMapped]
    public Modulos Modulos
    {
        get => string.IsNullOrEmpty(ModulosJson) ? Modulos.PorDefecto(Rubro) : JsonSerializer.Deserialize<Modulos>(ModulosJson, Json)!;
        set => ModulosJson = JsonSerializer.Serialize(value, Json);
    }

    [NotMapped]
    public List<CampoExtra> Campos
    {
        get => JsonSerializer.Deserialize<List<CampoExtra>>(CamposJson, Json) ?? [];
        set => CamposJson = JsonSerializer.Serialize(value, Json);
    }

    [NotMapped]
    public Dictionary<string, string> Vocabulario
    {
        get => JsonSerializer.Deserialize<Dictionary<string, string>>(VocabularioJson, Json) ?? [];
        set => VocabularioJson = JsonSerializer.Serialize(value, Json);
    }
}

/// <summary>Índice de logins: el email dice en qué empresa (y qué usuario de esa base) está la cuenta.</summary>
public class Cuenta
{
    public int Id { get; set; }
    public string Email { get; set; } = "";
    public int EmpresaId { get; set; }
    public int UsuarioId { get; set; }
}

/// <summary>Quien administra el SaaS (Federico): crea empresas y las configura. No pertenece a ninguna.</summary>
public class SuperAdmin
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
}

public enum Ambiente { Prueba, Produccion }

public enum ConceptoPago { Mensualidad, Instalacion, Otro }

/// <summary>Un pago que registra a mano el súper administrador (no hay cobros online).</summary>
public class Pago
{
    public int Id { get; set; }
    public int EmpresaId { get; set; }
    public DateOnly Fecha { get; set; }
    public decimal Monto { get; set; }
    public string Moneda { get; set; } = "USD";
    public ConceptoPago Concepto { get; set; } = ConceptoPago.Mensualidad;
    /// <summary>Mes que paga (AAAA-MM), para las mensualidades.</summary>
    public string? Periodo { get; set; }
    public string? Nota { get; set; }
    public DateTime RegistradoEn { get; set; } = DateTime.UtcNow;
}

/// <summary>Consulta que una empresa le manda a soporte desde su panel, con la respuesta.</summary>
public class Mensaje
{
    public int Id { get; set; }
    public int EmpresaId { get; set; }
    public string De { get; set; } = "";
    public string Texto { get; set; } = "";
    public DateTime Fecha { get; set; } = DateTime.UtcNow;
    public string? Respuesta { get; set; }
    public DateTime? RespondidoEn { get; set; }
    /// <summary>La empresa ya vio la respuesta.</summary>
    public bool Leido { get; set; }
}

/// <summary>
/// Empresa a la que se le escribió (o se le va a escribir) para ofrecerle la app. Solo la ve el súper administrador.
/// Los estados son los de la planilla saas/ventas/prospectos.csv, que se puede importar y exportar tal cual.
/// </summary>
public class Prospecto
{
    public int Id { get; set; }
    /// <summary>Para no duplicar al importar: el contacto en minúsculas o, si no tiene, el nombre.</summary>
    public string Clave { get; set; } = "";
    public string Empresa { get; set; } = "";
    public string? Segmento { get; set; }
    public string? Zona { get; set; }
    /// <summary>De dónde salió el contacto (la página de la empresa donde lo publica).</summary>
    public string? Fuente { get; set; }
    public string? Canal { get; set; }
    public string? Contacto { get; set; }
    public int? Calificacion { get; set; }
    public string? Motivo { get; set; }
    public string Estado { get; set; } = "borrador";
    public DateOnly? UltimoContacto { get; set; }
    public DateOnly? Seguimiento { get; set; }
    public string? ProximoPaso { get; set; }
    public string? Asunto { get; set; }
    public string? Mensaje { get; set; }
    public string? Notas { get; set; }
    /// <summary>Si pasó a ser cliente (o está en prueba): la empresa creada.</summary>
    public int? EmpresaId { get; set; }
    public DateTime ActualizadoEn { get; set; } = DateTime.UtcNow;
    /// <summary>Lo tocaste en la web después de la última importación: importar no pisa su estado.</summary>
    public bool EditadoEnGestion { get; set; }
}

public enum ModoFirma { Obligatoria, Opcional, No }

/// <summary>Qué partes del sistema usa cada empresa. Lo que está apagado no aparece en ninguna pantalla.</summary>
public class Modulos
{
    public ModoFirma Firma { get; set; } = ModoFirma.Obligatoria;
    public bool Fotos { get; set; } = true;
    public bool FotosAntes { get; set; }
    /// <summary>Solo fotos sacadas en el momento: el celular abre la cámara y se rechazan las fotos viejas de la galería.</summary>
    public bool SoloCamara { get; set; }
    public bool Gps { get; set; } = true;
    public bool TrabajoRealizado { get; set; }
    public bool Equipo { get; set; }
    public bool Garantia { get; set; }
    /// <summary>El técnico/chofer ve lo que se le hizo antes al cliente.</summary>
    public bool VerAnteriores { get; set; }
    public bool WhatsApp { get; set; } = true;
    public bool OrdenRecorrido { get; set; } = true;
    public bool Importar { get; set; } = true;
    public bool ExportarExcel { get; set; } = true;

    public static Modulos PorDefecto(Rubro r) => r == Rubro.ServicioTecnico
        ? new() { FotosAntes = true, TrabajoRealizado = true, Equipo = true, Garantia = true, VerAnteriores = true }
        : new();
}

public enum TipoCampo { Texto, Numero, SiNo, Lista, Fecha }
public enum MomentoCampo { Alta, Cierre }

/// <summary>
/// Campo propio de una empresa (ej: "Monto cobrado", "Forma de pago", "N° de serie").
/// Alta: lo carga la oficina al agendar. Cierre: lo carga el técnico/chofer al terminar.
/// </summary>
public class CampoExtra
{
    public string Clave { get; set; } = "";
    public string Nombre { get; set; } = "";
    public TipoCampo Tipo { get; set; } = TipoCampo.Texto;
    public List<string> Opciones { get; set; } = [];
    public bool Obligatorio { get; set; }
    public MomentoCampo Momento { get; set; } = MomentoCampo.Cierre;
    public bool EnComprobante { get; set; }
}
