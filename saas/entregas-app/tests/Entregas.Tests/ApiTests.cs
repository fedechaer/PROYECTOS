using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Entregas.Tests;

/// <summary>Levanta la app real con una base SQLite temporal (una por test).</summary>
public sealed class App : WebApplicationFactory<Program>
{
    readonly string _carpeta = Path.Combine(Path.GetTempPath(), "entregas-test-" + Guid.NewGuid().ToString("N"));

    protected override void ConfigureWebHost(IWebHostBuilder builder) => builder.UseSetting("Datos:Carpeta", _carpeta);

    public async Task<HttpClient> LoginAsync(string email, string clave = "demo1234")
    {
        var c = CreateClient();
        var r = await c.PostAsJsonAsync("/api/auth/login", new { email, password = clave });
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        return c;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try { Directory.Delete(_carpeta, true); } catch { /* temporal */ }
    }
}

public class ApiTests
{
    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    // PNG 1x1 válido, alcanza como "firma" para los tests.
    static readonly byte[] Png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNkYPhfDwAChwGA60e6kgAAAABJRU5ErkJggg==");

    static async Task<JsonElement> Leer(HttpResponseMessage r) =>
        JsonSerializer.Deserialize<JsonElement>(await r.Content.ReadAsStringAsync(), Json);

    static MultipartFormDataContent Cierre(string estado, string? recibio = "Juan", string? obs = null, bool conFirma = true)
    {
        var f = new MultipartFormDataContent { { new StringContent(estado), "estado" } };
        if (recibio is not null) f.Add(new StringContent(recibio), "recibio");
        if (obs is not null) f.Add(new StringContent(obs), "observacion");
        if (conFirma)
        {
            var img = new ByteArrayContent(Png);
            img.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            f.Add(img, "firma", "firma.png");
        }
        f.Add(new StringContent("-34.89"), "lat");
        f.Add(new StringContent("-56.10"), "lng");
        return f;
    }

    [Fact]
    public async Task Login_incorrecto_da_401()
    {
        using var app = new App();
        var r = await app.CreateClient().PostAsJsonAsync("/api/auth/login", new { email = "admin@demo.uy", password = "mala" });
        Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode);
    }

    [Fact]
    public async Task Sin_sesion_no_se_ve_nada()
    {
        using var app = new App();
        var r = await app.CreateClient().GetAsync("/api/entregas");
        Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode);
    }

    [Fact]
    public async Task Admin_ve_el_reparto_y_el_tablero()
    {
        using var app = new App();
        var admin = await app.LoginAsync("admin@demo.uy");

        var entregas = await Leer(await admin.GetAsync("/api/entregas"));
        Assert.Equal(9, entregas.GetArrayLength());

        var t = await Leer(await admin.GetAsync("/api/tablero"));
        Assert.Equal(9, t.GetProperty("total").GetInt32());
        Assert.Equal(5, t.GetProperty("pendientes").GetInt32());
        Assert.Equal(7, t.GetProperty("semana").GetArrayLength());
    }

    [Fact]
    public async Task Chofer_no_puede_entrar_al_panel_y_ve_solo_lo_suyo()
    {
        using var app = new App();
        var martin = await app.LoginAsync("martin@demo.uy");

        Assert.Equal(HttpStatusCode.Forbidden, (await martin.GetAsync("/api/entregas")).StatusCode);

        var mias = await Leer(await martin.GetAsync("/api/chofer/entregas"));
        Assert.Equal(3, mias.GetArrayLength());
        Assert.All(mias.EnumerateArray(), e => Assert.Equal("Martín", e.GetProperty("chofer").GetString()));
    }

    [Fact]
    public async Task Cerrar_con_firma_genera_comprobante_publico()
    {
        using var app = new App();
        var martin = await app.LoginAsync("martin@demo.uy");
        var pendiente = (await Leer(await martin.GetAsync("/api/chofer/entregas")))
            .EnumerateArray().First(e => e.GetProperty("estado").GetString() == "Pendiente");
        var id = pendiente.GetProperty("id").GetInt32();

        var r = await martin.PostAsync($"/api/chofer/entregas/{id}/cerrar", Cierre("Entregado"));
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var cerrada = await Leer(r);
        Assert.Equal("Entregado", cerrada.GetProperty("estado").GetString());
        Assert.True(cerrada.GetProperty("tieneFirma").GetBoolean());

        // Cualquiera con el link (sin sesión) ve el comprobante y la firma.
        var anon = app.CreateClient();
        var token = cerrada.GetProperty("token").GetString();
        var comp = await Leer(await anon.GetAsync($"/api/comprobantes/{token}"));
        Assert.Equal("Distribuidora Ejemplo", comp.GetProperty("empresa").GetString());
        Assert.Equal("Juan", comp.GetProperty("recibio").GetString());
        var firma = await anon.GetAsync($"/api/comprobantes/{token}/firma");
        Assert.Equal("image/png", firma.Content.Headers.ContentType?.MediaType);

        // No se puede cerrar dos veces.
        Assert.Equal(HttpStatusCode.Conflict, (await martin.PostAsync($"/api/chofer/entregas/{id}/cerrar", Cierre("Entregado"))).StatusCode);
    }

    [Fact]
    public async Task Cierre_incompleto_se_rechaza()
    {
        using var app = new App();
        var martin = await app.LoginAsync("martin@demo.uy");
        var id = (await Leer(await martin.GetAsync("/api/chofer/entregas")))
            .EnumerateArray().First(e => e.GetProperty("estado").GetString() == "Pendiente").GetProperty("id").GetInt32();

        Assert.Equal(HttpStatusCode.BadRequest, (await martin.PostAsync($"/api/chofer/entregas/{id}/cerrar", Cierre("Entregado", conFirma: false))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await martin.PostAsync($"/api/chofer/entregas/{id}/cerrar", Cierre("Parcial"))).StatusCode); // sin motivo
        // Rechazado: alcanza con el motivo, sin firma.
        Assert.Equal(HttpStatusCode.OK, (await martin.PostAsync($"/api/chofer/entregas/{id}/cerrar", Cierre("Rechazado", recibio: null, obs: "Local cerrado", conFirma: false))).StatusCode);
    }

    [Fact]
    public async Task Chofer_no_puede_cerrar_entregas_de_otro()
    {
        using var app = new App();
        var admin = await app.LoginAsync("admin@demo.uy");
        var deLucia = (await Leer(await admin.GetAsync("/api/entregas"))).EnumerateArray()
            .First(e => e.GetProperty("chofer").GetString() == "Lucía" && e.GetProperty("estado").GetString() == "Pendiente");

        var martin = await app.LoginAsync("martin@demo.uy");
        var r = await martin.PostAsync($"/api/chofer/entregas/{deLucia.GetProperty("id").GetInt32()}/cerrar", Cierre("Entregado"));
        Assert.Equal(HttpStatusCode.NotFound, r.StatusCode);
    }

    [Fact]
    public async Task Cada_empresa_ve_solo_sus_datos()
    {
        using var app = new App();
        var demo = await app.LoginAsync("admin@demo.uy");
        var idAjeno = (await Leer(await demo.GetAsync("/api/entregas")))[0].GetProperty("id").GetInt32();

        var nueva = app.CreateClient();
        var reg = await nueva.PostAsJsonAsync("/api/auth/registro",
            new { empresa = "Fletes Norte", nombre = "Ana", email = "ana@fletes.uy", password = "secreta1" });
        Assert.Equal(HttpStatusCode.OK, reg.StatusCode);

        Assert.Equal(0, (await Leer(await nueva.GetAsync("/api/entregas"))).GetArrayLength());
        Assert.Equal(0, (await Leer(await nueva.GetAsync("/api/choferes"))).GetArrayLength());
        Assert.Equal(0, (await Leer(await nueva.GetAsync("/api/clientes"))).GetArrayLength());
        Assert.Equal(HttpStatusCode.NotFound, (await nueva.DeleteAsync($"/api/entregas/{idAjeno}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await nueva.PutAsJsonAsync($"/api/entregas/{idAjeno}", new { choferId = (int?)null })).StatusCode);

        // Y la empresa demo sigue intacta.
        Assert.Equal(9, (await Leer(await demo.GetAsync("/api/entregas"))).GetArrayLength());
    }

    [Fact]
    public async Task Importar_desde_excel_crea_entregas_y_reporta_errores()
    {
        using var app = new App();
        var admin = await app.LoginAsync("admin@demo.uy");
        var texto = "cliente;direccion;detalle;chofer\n" +
                    "Almacén Nuevo;Av. Rivera 3000;5 cajones agua;Martín\n" +
                    "Bar El Sol\tComercio 1500\t2 bidones 20L\tlucia@demo.uy\n" +
                    "Almacén La Esquina;;3 fardos;\n" +      // cliente existente pero sin dirección → falta dato
                    "Otro;Calle 1;algo;Pedro\n";              // chofer inexistente
        var r = await Leer(await admin.PostAsJsonAsync("/api/entregas/importar", new { fecha = "2030-01-15", texto }));

        Assert.Equal(2, r.GetProperty("creadas").GetInt32());
        Assert.Equal(2, r.GetProperty("errores").GetArrayLength());

        var dia = await Leer(await admin.GetAsync("/api/entregas?fecha=2030-01-15"));
        Assert.Equal(2, dia.GetArrayLength());
        Assert.Equal("Lucía", dia[1].GetProperty("chofer").GetString());
    }

    [Fact]
    public async Task Chofer_dado_de_baja_pierde_la_sesion()
    {
        using var app = new App();
        var martin = await app.LoginAsync("martin@demo.uy");
        var admin = await app.LoginAsync("admin@demo.uy");
        var id = (await Leer(await admin.GetAsync("/api/choferes"))).EnumerateArray()
            .First(c => c.GetProperty("email").GetString() == "martin@demo.uy").GetProperty("id").GetInt32();

        await admin.PutAsJsonAsync($"/api/choferes/{id}/activo", new { activo = false });

        Assert.Equal(HttpStatusCode.Unauthorized, (await martin.GetAsync("/api/chofer/entregas")).StatusCode);
    }
}
