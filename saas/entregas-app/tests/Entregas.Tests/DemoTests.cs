using System.Net.Http.Json;
using System.Text.Json;

namespace Entregas.Tests;

/// <summary>Demo a medida cargada desde un JSON (ejemplos/demo-personalizada-ejemplo.json).</summary>
public class DemoTests
{
    static string Ejemplo()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d is not null && !File.Exists(Path.Combine(d.FullName, "Entregas.sln"))) d = d.Parent;
        return Path.Combine(d!.FullName, "ejemplos", "demo-personalizada-ejemplo.json");
    }

    [Fact]
    public async Task Demo_personalizada_carga_marca_vocabulario_campos_y_agenda()
    {
        using var app = new App { DemoArchivo = Ejemplo() };
        var oficina = await app.LoginAsync("oficina@carteles-demo.uy");
        var emp = await oficina.GetFromJsonAsync<JsonElement>("/api/empresa");
        Assert.Equal("Carteles Ejemplo", emp.GetProperty("nombre").GetString());
        Assert.Equal("#7a2e8f", emp.GetProperty("color").GetString());
        Assert.Equal("instalador", emp.GetProperty("vocabulario").GetProperty("chofer").GetString());
        Assert.Equal(4, emp.GetProperty("campos").GetArrayLength());

        var hoy = await oficina.GetFromJsonAsync<JsonElement>("/api/entregas");
        Assert.Equal(5, hoy.GetArrayLength());
        Assert.Equal(1, hoy.EnumerateArray().Count(e => e.GetProperty("estado").GetString() == "Entregado"));
        Assert.Contains(hoy.EnumerateArray(), e => e.GetProperty("extras").TryGetProperty("tipo_de_trabajo", out _));

        // El instalador ve solo lo suyo, y las otras empresas de prueba siguen igual.
        var martin = await app.LoginAsync("martin@carteles-demo.uy");
        Assert.Equal(3, (await martin.GetFromJsonAsync<JsonElement>("/api/chofer/entregas")).GetArrayLength());
        await app.LoginAsync("service@demo.uy");
    }
}
