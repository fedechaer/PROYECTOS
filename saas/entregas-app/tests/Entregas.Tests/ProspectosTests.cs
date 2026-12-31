using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace Entregas.Tests;

/// <summary>Prospectos en la web de gestión: importar la planilla, marcar envíos y no pisar lo que se cambió a mano.</summary>
public class ProspectosTests
{
    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    static async Task<JsonElement> Leer(HttpResponseMessage r) => JsonSerializer.Deserialize<JsonElement>(await r.Content.ReadAsStringAsync(), Json);
    static JsonElement Por(JsonElement lista, string empresa) => lista.EnumerateArray().First(p => p.GetProperty("empresa").GetString() == empresa);

    const string Cab = "empresa;segmento;zona;fuente;canal;contacto_publico;calificacion;motivo;estado;ultimo_contacto;proximo_paso;mensaje_borrador\n";
    static string Hoy(int d = 0) => DateOnly.FromDateTime(DateTime.Today).AddDays(d).ToString("yyyy-MM-dd");

    static Task<HttpResponseMessage> Importar(HttpClient c, string csv)
    {
        var fd = new MultipartFormDataContent { { new ByteArrayContent(Encoding.UTF8.GetBytes(csv)), "archivo", "prospectos.csv" } };
        return c.PostAsync("/api/gestion/prospectos/importar", fd);
    }

    [Fact]
    public async Task Importa_la_planilla_marca_envios_y_respeta_lo_editado()
    {
        using var app = new App();
        Assert.Equal(HttpStatusCode.Forbidden, (await (await app.LoginAsync("service@demo.uy")).GetAsync("/api/gestion/prospectos")).StatusCode);
        var s = await app.LoginAsync("super@demo.uy");

        var csv = Cab
            + "Frio Sur;B-aire;Montevideo;https://friosur.uy;email;ventas@friosur.uy;3;Tienen 5 técnicos;borrador;;;\"Hola; ¿cómo andan?\nSoy Federico.\"\n"
            + $"Gama;B-cartelería;Montevideo;https://gama.uy;email;info@gama.uy;3;;contactado;{Hoy(-8)};Seguimiento {Hoy(-1)};Hola\n"
            + $"Lomas;Contenedores;;;email;contacto@lomas.uy;2;;email_invalido;{Hoy(-3)};No reintentar;\n"
            + $"Pide Baja;B-plagas;;;email;baja@plagas.uy;2;;no_contactar;{Hoy(-5)};Pidió no recibir más;\n";
        var r = await Leer(await Importar(s, csv));
        Assert.Equal(4, r.GetProperty("nuevos").GetInt32());

        var lista = await Leer(await s.GetAsync("/api/gestion/prospectos"));
        var frio = Por(lista, "Frio Sur");
        Assert.Equal("Hola; ¿cómo andan?\nSoy Federico.", frio.GetProperty("mensaje").GetString());
        Assert.True(frio.GetProperty("esEmail").GetBoolean());
        var gama = Por(lista, "Gama");
        Assert.True(gama.GetProperty("seguimientoVencido").GetBoolean());
        Assert.Equal(Hoy(-1), gama.GetProperty("seguimiento").GetString());

        // Lo mandó desde Gmail: queda contactado con seguimiento en 7 días.
        var id = frio.GetProperty("id").GetInt32();
        var env = await Leer(await s.PostAsync($"/api/gestion/prospectos/{id}/enviado", null));
        Assert.Equal("contactado", env.GetProperty("estado").GetString());
        Assert.Equal(Hoy(7), env.GetProperty("seguimiento").GetString());
        // Seguimiento enviado: no se insiste más.
        var g2 = await Leer(await s.PostAsync($"/api/gestion/prospectos/{gama.GetProperty("id").GetInt32()}/enviado", null));
        Assert.Equal(JsonValueKind.Null, g2.GetProperty("seguimiento").ValueKind);
        // A un rebote o a quien pidió la baja no se le escribe.
        Assert.Equal(HttpStatusCode.Conflict, (await s.PostAsync($"/api/gestion/prospectos/{Por(lista, "Lomas").GetProperty("id").GetInt32()}/enviado", null)).StatusCode);
        var baja = Por(lista, "Pide Baja");
        Assert.Equal(HttpStatusCode.BadRequest, (await s.PutAsJsonAsync($"/api/gestion/prospectos/{baja.GetProperty("id").GetInt32()}",
            new { empresa = "Pide Baja", contacto = "baja@plagas.uy", estado = "contactado" })).StatusCode);

        // Reimportar la misma planilla vieja no pisa lo que se hizo en la web; un no_contactar sigue así aunque la planilla diga otra cosa.
        r = await Leer(await Importar(s, csv.Replace("no_contactar", "contactado")));
        Assert.Equal(0, r.GetProperty("nuevos").GetInt32());
        lista = await Leer(await s.GetAsync("/api/gestion/prospectos"));
        Assert.Equal(4, lista.GetArrayLength());
        Assert.Equal("contactado", Por(lista, "Frio Sur").GetProperty("estado").GetString());
        Assert.Equal("no_contactar", Por(lista, "Pide Baja").GetProperty("estado").GetString());
        // Pero si la planilla trae algo más nuevo (respondió), gana la planilla.
        await Importar(s, Cab + $"Frio Sur;B-aire;;;email;VENTAS@friosur.uy;3;;respondio;{Hoy(1)};Pidió precio;\n");
        Assert.Equal("respondio", Por(await Leer(await s.GetAsync("/api/gestion/prospectos")), "Frio Sur").GetProperty("estado").GetString());

        // Alta a mano, duplicado y exportación en el formato de la planilla.
        Assert.Equal(HttpStatusCode.Created, (await s.PostAsJsonAsync("/api/gestion/prospectos", new { empresa = "Nueva SA", contacto = "hola@nueva.uy", segmento = "B-solar" })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await s.PostAsJsonAsync("/api/gestion/prospectos", new { empresa = "Otra", contacto = "HOLA@nueva.uy" })).StatusCode);
        var export = await (await s.GetAsync("/api/gestion/prospectos/exportar")).Content.ReadAsStringAsync();
        Assert.StartsWith(Cab, export);
        Assert.Contains("\"Hola; ¿cómo andan?\nSoy Federico.\"", export);
        Assert.True(export.Contains("Nueva SA;B-solar;;;;hola@nueva.uy;;;borrador;;;"), export);
    }

    [Fact]
    public async Task La_pantalla_de_prospectos_solo_existe_en_la_direccion_de_gestion()
    {
        using var app = new App { GestionHost = "admin.ejemplo.uy" };
        Assert.Equal(HttpStatusCode.NotFound, (await app.CreateClient().GetAsync("/prospectos.html")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await app.CreateClient().GetAsync("/api/gestion/prospectos")).StatusCode);
        var g = app.CreateClient(new() { BaseAddress = new Uri("http://admin.ejemplo.uy") });
        Assert.Equal(HttpStatusCode.OK, (await g.GetAsync("/prospectos.html")).StatusCode);
    }
}
