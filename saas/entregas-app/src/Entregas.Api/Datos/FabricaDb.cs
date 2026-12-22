using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Entregas.Api.Datos;

/// <summary>
/// Abre la base de la empresa que corresponde. La primera vez que se abre una base en este proceso, se le
/// aplican las migraciones pendientes: así cada empresa se actualiza sola cuando sale una versión nueva.
/// </summary>
public class FabricaDb(Almacen almacen, IDbContextFactory<CentralDb> central)
{
    readonly ConcurrentDictionary<int, string> carpetas = new();
    readonly ConcurrentDictionary<string, object> migradas = new();

    public string Carpeta(int empresaId) => carpetas.GetOrAdd(empresaId, id =>
    {
        using var c = central.CreateDbContext();
        return c.Empresas.Where(e => e.Id == id).Select(e => e.Carpeta).FirstOrDefault()
               ?? throw new InvalidOperationException($"No existe la empresa {id}");
    });

    /// <summary>Base de la empresa del tenant (el de la sesión, o uno fijo).</summary>
    public AppDb Abrir(ITenant tenant)
    {
        if (tenant.EmpresaId == 0) throw new InvalidOperationException("Sin empresa en la sesión");
        var carpeta = Carpeta(tenant.EmpresaId);
        var ruta = almacen.BaseEmpresa(carpeta);
        Directory.CreateDirectory(Path.GetDirectoryName(ruta)!);
        var opciones = new DbContextOptionsBuilder<AppDb>().UseSqlite($"Data Source={ruta}").Options;
        var db = new AppDb(opciones, tenant) { Carpeta = carpeta };

        lock (migradas.GetOrAdd(ruta, _ => new object()))
        {
            if (!migradas.ContainsKey(ruta + "|ok"))
            {
                db.Database.Migrate();
                migradas[ruta + "|ok"] = true;
            }
        }
        return db;
    }

    public AppDb Abrir(int empresaId, string nombre = "Sistema") => Abrir(new TenantFijo(empresaId, nombre));
}

// Para "dotnet ef migrations add": arma las bases sin levantar la app.
public class CentralDbDisenio : IDesignTimeDbContextFactory<CentralDb>
{
    public CentralDb CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<CentralDb>().UseSqlite("Data Source=disenio-central.db").Options);
}

public class AppDbDisenio : IDesignTimeDbContextFactory<AppDb>
{
    public AppDb CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<AppDb>().UseSqlite("Data Source=disenio-empresa.db").Options, new TenantFijo(0));
}
