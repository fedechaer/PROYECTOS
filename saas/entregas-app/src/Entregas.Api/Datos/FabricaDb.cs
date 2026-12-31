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

    /// <summary>Clave de datos de la empresa (ver Almacen): su carpeta, en el ambiente en que está hoy.</summary>
    public string Carpeta(int empresaId) => carpetas.GetOrAdd(empresaId, id =>
    {
        using var c = central.CreateDbContext();
        var e = c.Empresas.Where(e => e.Id == id).Select(e => new { e.Carpeta, e.Ambiente }).FirstOrDefault()
                ?? throw new InvalidOperationException($"No existe la empresa {id}");
        return Almacen.Clave(e.Carpeta, e.Ambiente);
    });

    /// <summary>Después de cambiar de ambiente: la próxima vez se vuelve a leer a qué base apunta.</summary>
    public void Olvidar(int empresaId) => carpetas.TryRemove(empresaId, out _);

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

    /// <summary>Abre una base por su clave de datos, sin importar en qué ambiente esté hoy la empresa.</summary>
    public AppDb AbrirClave(int empresaId, string clave)
    {
        var ruta = almacen.BaseEmpresa(clave);
        Directory.CreateDirectory(Path.GetDirectoryName(ruta)!);
        var opciones = new DbContextOptionsBuilder<AppDb>().UseSqlite($"Data Source={ruta};Pooling=False").Options;
        var db = new AppDb(opciones, new TenantFijo(empresaId)) { Carpeta = clave };
        db.Database.Migrate();
        return db;
    }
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
