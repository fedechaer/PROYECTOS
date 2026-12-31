using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Entregas.Tests;

/// <summary>Web de gestión del súper administrador: grilla, pagos anotados a mano y consultas de las empresas.</summary>
public class GestionTests
{
    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    static async Task<JsonElement> Leer(HttpResponseMessage r) => JsonSerializer.Deserialize<JsonElement>(await r.Content.ReadAsStringAsync(), Json);
    static JsonElement Fila(JsonElement filas, string nombre) => filas.EnumerateArray().First(f => f.GetProperty("nombre").GetString() == nombre);
    static string Mes(int m) => DateOnly.FromDateTime(DateTime.Today).AddMonths(m).ToString("yyyy-MM");

    [Fact]
    public async Task La_grilla_muestra_quien_esta_al_dia_y_quien_debe()
    {
        using var app = new App();
        var admin = await app.LoginAsync("service@demo.uy");
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.GetAsync("/api/gestion/empresas")).StatusCode);

        var super = await app.LoginAsync("super@demo.uy");
        var filas = await Leer(await super.GetAsync("/api/gestion/empresas"));
        var reparto = Fila(filas, "Distribuidora Ejemplo");
        Assert.Equal(0, reparto.GetProperty("cuenta").GetProperty("adeudados").GetArrayLength());
        var service = Fila(filas, "Service Ejemplo");
        var debe = service.GetProperty("cuenta").GetProperty("adeudados").EnumerateArray().Select(x => x.GetString()).ToList();
        Assert.Equal([Mes(-1), Mes(0)], debe);
        var id = service.GetProperty("id").GetInt32();

        // Paga el mes pasado → debe solo este.
        Assert.Equal(HttpStatusCode.Created, (await super.PostAsJsonAsync($"/api/gestion/empresas/{id}/pagos",
            new { monto = 100, concepto = "Mensualidad", periodo = Mes(-1), nota = "Transferencia" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await super.PostAsJsonAsync($"/api/gestion/empresas/{id}/pagos", new { monto = 0 })).StatusCode);
        var ficha = await Leer(await super.GetAsync($"/api/gestion/empresas/{id}"));
        Assert.Equal(Mes(0), ficha.GetProperty("cuenta").GetProperty("adeudados")[0].GetString());
        Assert.Equal(1, ficha.GetProperty("cuenta").GetProperty("adeudados").GetArrayLength());

        // Ficha comercial.
        Assert.Equal(HttpStatusCode.NoContent, (await super.PutAsJsonAsync($"/api/gestion/empresas/{id}",
            new { contactoNombre = "Laura", contactoTelefono = "099 300 400", mensualidad = 120, moneda = "USD", notasGestion = "Pidió número de serie" })).StatusCode);
        Assert.Equal(120, Fila(await Leer(await super.GetAsync("/api/gestion/empresas")), "Service Ejemplo").GetProperty("mensualidad").GetDecimal());

        // Una empresa nueva queda en prueba y no debe nada.
        var r = await super.PostAsJsonAsync("/api/super/empresas",
            new { nombre = "Frio Sur", rubro = "ServicioTecnico", adminNombre = "Ana", adminEmail = "ana@friosur.uy", adminClave = "secreta1" });
        var nueva = Fila(await Leer(await super.GetAsync("/api/gestion/empresas")), "Frio Sur");
        Assert.Equal("Prueba", nueva.GetProperty("ambiente").GetString());
        Assert.Equal(28, nueva.GetProperty("diasPrueba").GetInt32());
        Assert.Equal(0, nueva.GetProperty("cuenta").GetProperty("adeudados").GetArrayLength());
    }

    [Fact]
    public async Task Las_consultas_de_la_empresa_llegan_y_se_responden()
    {
        using var app = new App();
        var admin = await app.LoginAsync("service@demo.uy");
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsJsonAsync("/api/soporte", new { texto = "¿Cómo exporto a Excel?" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("/api/soporte", new { texto = " " })).StatusCode);
        var tecnico = await app.LoginAsync("pablo@demo.uy");
        Assert.Equal(HttpStatusCode.Forbidden, (await tecnico.PostAsJsonAsync("/api/soporte", new { texto = "hola" })).StatusCode);

        var super = await app.LoginAsync("super@demo.uy");
        Assert.Equal(2, Fila(await Leer(await super.GetAsync("/api/gestion/empresas")), "Service Ejemplo").GetProperty("sinResponder").GetInt32());
        var mensajes = await Leer(await super.GetAsync("/api/gestion/mensajes"));
        var mid = mensajes.EnumerateArray().First(m => m.GetProperty("texto").GetString()!.Contains("Excel")).GetProperty("id").GetInt32();
        Assert.Equal(HttpStatusCode.NoContent, (await super.PostAsJsonAsync($"/api/gestion/mensajes/{mid}/responder", new { respuesta = "Arriba, en Exportar Excel." })).StatusCode);
        Assert.Equal(1, Fila(await Leer(await super.GetAsync("/api/gestion/empresas")), "Service Ejemplo").GetProperty("sinResponder").GetInt32());

        // La empresa ve el aviso hasta que abre Ayuda; otra empresa no ve nada.
        Assert.Equal(1, (await Leer(await admin.GetAsync("/api/soporte/novedades"))).GetProperty("respuestas").GetInt32());
        var lista = await Leer(await admin.GetAsync("/api/soporte"));
        Assert.Contains(lista.EnumerateArray(), m => m.GetProperty("respuesta").ValueKind == JsonValueKind.String && m.GetProperty("nueva").GetBoolean());
        Assert.Equal(0, (await Leer(await admin.GetAsync("/api/soporte/novedades"))).GetProperty("respuestas").GetInt32());
        var otra = await app.LoginAsync("admin@demo.uy");
        Assert.Empty((await Leer(await otra.GetAsync("/api/soporte"))).EnumerateArray());
    }

    [Fact]
    public async Task Con_host_de_gestion_lo_del_super_no_existe_en_la_direccion_de_las_empresas()
    {
        using var app = new App { GestionHost = "admin.ejemplo.uy" };
        var comun = app.CreateClient();
        Assert.Equal(HttpStatusCode.NotFound, (await comun.GetAsync("/gestion.html")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await comun.GetAsync("/api/gestion/empresas")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await comun.PostAsJsonAsync("/api/auth/login", new { email = "super@demo.uy", password = "demo1234" })).StatusCode);
        await app.LoginAsync("service@demo.uy"); // las empresas entran normal

        var gestion = app.CreateClient(new() { BaseAddress = new Uri("http://admin.ejemplo.uy") });
        Assert.Equal(HttpStatusCode.OK, (await gestion.PostAsJsonAsync("/api/auth/login", new { email = "super@demo.uy", password = "demo1234" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await gestion.GetAsync("/api/gestion/empresas")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await gestion.GetAsync("/gestion.html")).StatusCode);
    }
}
