using Microsoft.EntityFrameworkCore;

namespace Entregas.Api.Datos;

/// <summary>
/// Base de UNA empresa (datos/empresas/{carpeta}/datos.db): sus usuarios, clientes, visitas y fotos.
/// Cada empresa tiene su propio archivo, así los datos quedan separados físicamente, se respaldan y se
/// entregan por separado. Además, por si acaso, cada consulta se sigue filtrando por EmpresaId.
/// Se abre con FabricaDb (nunca con new).
/// </summary>
public class AppDb(DbContextOptions<AppDb> options, ITenant tenant) : DbContext(options)
{
    public int EmpresaActual => tenant.EmpresaId;

    /// <summary>Carpeta de la empresa: ahí están la base y las fotos.</summary>
    public string Carpeta { get; init; } = "";
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Cliente> Clientes => Set<Cliente>();
    public DbSet<Entrega> Entregas => Set<Entrega>();
    public DbSet<Movimiento> Movimientos => Set<Movimiento>();
    public DbSet<Foto> Fotos => Set<Foto>();

    /// <summary>Entregas con cliente, chofer y fotos: lo que necesita EntregaDto.</summary>
    public IQueryable<Entrega> EntregasCompletas =>
        Entregas.Include(e => e.Cliente).Include(e => e.Chofer).Include(e => e.Fotos);

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Usuario>(e =>
        {
            e.HasIndex(x => x.Email);
            e.Property(x => x.Rol).HasConversion<string>();
            e.HasQueryFilter(x => x.EmpresaId == EmpresaActual);
        });

        b.Entity<Cliente>(e =>
        {
            e.HasIndex(x => new { x.EmpresaId, x.Nombre });
            e.HasIndex(x => new { x.EmpresaId, x.Telefono });
            e.HasQueryFilter(x => x.EmpresaId == EmpresaActual);
        });

        b.Entity<Entrega>(e =>
        {
            e.HasIndex(x => x.Token).IsUnique();
            e.HasIndex(x => new { x.EmpresaId, x.Fecha });
            e.HasIndex(x => x.ClienteId);
            e.Property(x => x.Estado).HasConversion<string>();
            e.HasOne(x => x.Cliente).WithMany().HasForeignKey(x => x.ClienteId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Chofer).WithMany().HasForeignKey(x => x.ChoferId).OnDelete(DeleteBehavior.SetNull);
            e.HasQueryFilter(x => x.EmpresaId == EmpresaActual);
        });

        b.Entity<Movimiento>(e =>
        {
            e.HasIndex(x => x.EntregaId);
            e.HasOne(x => x.Entrega).WithMany(x => x.Movimientos).HasForeignKey(x => x.EntregaId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.EmpresaId == EmpresaActual);
        });

        b.Entity<Foto>(e =>
        {
            e.HasIndex(x => x.EntregaId);
            e.Property(x => x.Tipo).HasConversion<string>();
            e.HasOne(x => x.Entrega).WithMany(x => x.Fotos).HasForeignKey(x => x.EntregaId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.EmpresaId == EmpresaActual);
        });
    }

    /// <summary>Anota en el historial de la entrega lo que hizo el usuario logueado.</summary>
    public void Registrar(Entrega entrega, string accion, string? detalle = null) =>
        Movimientos.Add(new Movimiento
        {
            Entrega = entrega,
            EmpresaId = entrega.EmpresaId,
            UsuarioId = tenant.UsuarioId == 0 ? null : tenant.UsuarioId,
            Usuario = tenant.Nombre,
            Accion = accion,
            Detalle = detalle,
        });

    public override Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        // Lo nuevo queda automáticamente en la empresa del usuario logueado.
        foreach (var e in ChangeTracker.Entries<IDeEmpresa>())
            if (e.State == EntityState.Added && e.Entity.EmpresaId == 0)
                e.Entity.EmpresaId = EmpresaActual;
        return base.SaveChangesAsync(ct);
    }
}
