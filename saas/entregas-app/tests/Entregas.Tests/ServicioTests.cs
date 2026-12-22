using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ClosedXML.Excel;

namespace Entregas.Tests;

/// <summary>Modo servicio técnico: visitas con trabajo y fotos, historial del cliente, planilla, Excel y marca.</summary>
public class ServicioTests
{
    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    static readonly byte[] Png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNkYPhfDwAChwGA60e6kgAAAABJRU5ErkJggg==");

    static async Task<JsonElement> Leer(HttpResponseMessage r) =>
        JsonSerializer.Deserialize<JsonElement>(await r.Content.ReadAsStringAsync(), Json);

    static ByteArrayContent Imagen()
    {
        var img = new ByteArrayContent(Png);
        img.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        return img;
    }

    static MultipartFormDataContent Cierre(string? trabajo, int fotosAntes = 0, int fotosDespues = 0, string? garantiaMeses = null)
    {
        var f = new MultipartFormDataContent
        {
            { new StringContent("Entregado"), "estado" },
            { new StringContent("Pedro"), "recibio" },
            { Imagen(), "firma", "firma.png" },
        };
        if (trabajo is not null) f.Add(new StringContent(trabajo), "trabajo");
        if (garantiaMeses is not null) f.Add(new StringContent(garantiaMeses), "garantiaMeses");
        for (var i = 0; i < fotosAntes; i++) f.Add(Imagen(), "antes", $"antes{i}.png");
        for (var i = 0; i < fotosDespues; i++) f.Add(Imagen(), "despues", $"despues{i}.png");
        return f;
    }

    static async Task<int> PrimeraPendienteAsync(HttpClient tecnico) =>
        (await Leer(await tecnico.GetAsync("/api/chofer/entregas"))).EnumerateArray()
            .First(e => e.GetProperty("estado").GetString() == "Pendiente").GetProperty("id").GetInt32();

    static async Task<JsonElement> ImportarAsync(HttpClient admin, string texto, bool confirmar)
    {
        var form = new MultipartFormDataContent
        {
            { new StringContent(texto), "texto" },
            { new StringContent(confirmar ? "true" : "false"), "confirmar" },
        };
        var r = await admin.PostAsync("/api/importar/historial", form);
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        return await Leer(r);
    }

    [Fact]
    public async Task Tecnico_cierra_visita_con_trabajo_y_fotos_de_antes_y_despues()
    {
        using var app = new App();
        var pablo = await app.LoginAsync("pablo@demo.uy");
        var id = await PrimeraPendienteAsync(pablo);

        // En servicio técnico, sin contar qué se hizo no se puede cerrar.
        Assert.Equal(HttpStatusCode.BadRequest, (await pablo.PostAsync($"/api/chofer/entregas/{id}/cerrar", Cierre(trabajo: null))).StatusCode);

        var r = await pablo.PostAsync($"/api/chofer/entregas/{id}/cerrar", Cierre("Cambio de bujía", fotosAntes: 2, fotosDespues: 1, garantiaMeses: "6"));
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var v = await Leer(r);
        Assert.Equal("Cambio de bujía", v.GetProperty("trabajo").GetString());
        Assert.Equal(3, v.GetProperty("fotos").GetArrayLength());
        Assert.Equal("Antes", v.GetProperty("fotos")[0].GetProperty("tipo").GetString());
        Assert.False(v.GetProperty("garantiaHasta").ValueKind == JsonValueKind.Null);

        // El cliente ve el comprobante con las fotos y la marca de la empresa.
        var anon = app.CreateClient();
        var token = v.GetProperty("token").GetString();
        var comp = await Leer(await anon.GetAsync($"/api/comprobantes/{token}"));
        Assert.Equal("ServicioTecnico", comp.GetProperty("marca").GetProperty("rubro").GetString());
        Assert.Equal("Cambio de bujía", comp.GetProperty("trabajo").GetString());
        var fotoId = comp.GetProperty("fotos")[2].GetProperty("id").GetInt32();
        var foto = await anon.GetAsync($"/api/comprobantes/{token}/fotos/{fotoId}");
        Assert.Equal("image/png", foto.Content.Headers.ContentType?.MediaType);
        // Una foto de otra visita no sale con este token.
        Assert.Equal(HttpStatusCode.NotFound, (await anon.GetAsync($"/api/comprobantes/{token}/fotos/{fotoId + 100}")).StatusCode);
    }

    [Fact]
    public async Task Mas_de_8_fotos_o_garantia_rara_se_rechaza()
    {
        using var app = new App();
        var pablo = await app.LoginAsync("pablo@demo.uy");
        var id = await PrimeraPendienteAsync(pablo);
        Assert.Equal(HttpStatusCode.BadRequest, (await pablo.PostAsync($"/api/chofer/entregas/{id}/cerrar", Cierre("ok", fotosAntes: 5, fotosDespues: 4))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await pablo.PostAsync($"/api/chofer/entregas/{id}/cerrar", Cierre("ok", garantiaMeses: "500"))).StatusCode);
    }

    [Fact]
    public async Task Tecnico_ve_lo_que_se_le_hizo_antes_al_cliente()
    {
        using var app = new App();
        var pablo = await app.LoginAsync("pablo@demo.uy");
        var id = await PrimeraPendienteAsync(pablo);
        var r = await Leer(await pablo.GetAsync($"/api/chofer/entregas/{id}/anteriores"));
        Assert.True(r.GetProperty("visitas").GetArrayLength() >= 2);
        Assert.All(r.GetProperty("visitas").EnumerateArray(), x => Assert.False(string.IsNullOrEmpty(x.GetProperty("trabajo").GetString())));

        // Un técnico de otra empresa no puede ver ese historial.
        var martin = await app.LoginAsync("martin@demo.uy");
        Assert.Equal(HttpStatusCode.NotFound, (await martin.GetAsync($"/api/chofer/entregas/{id}/anteriores")).StatusCode);
    }

    [Fact]
    public async Task Ficha_del_cliente_muestra_historial_equipos_y_garantia()
    {
        using var app = new App();
        var admin = await app.LoginAsync("service@demo.uy");
        var clientes = (await Leer(await admin.GetAsync("/api/clientes"))).EnumerateArray().ToList();
        var maria = clientes.First(c => c.GetProperty("nombre").GetString() == "María Rodríguez");
        Assert.True(maria.GetProperty("visitas").GetInt32() >= 3);

        var ficha = await Leer(await admin.GetAsync($"/api/clientes/{maria.GetProperty("id").GetInt32()}/historial"));
        Assert.Contains("Estufa a leña Amesti 2", ficha.GetProperty("equipos").EnumerateArray().Select(x => x.GetString()));
        Assert.NotEqual(JsonValueKind.Null, ficha.GetProperty("garantiaVigente").ValueKind);
        var fechas = ficha.GetProperty("visitas").EnumerateArray().Select(x => x.GetProperty("fecha").GetString()).ToList();
        Assert.Equal(fechas.OrderByDescending(x => x), fechas); // la más nueva primero

        // La distribuidora no ve los clientes del service: con el mismo número ve su propio cliente (cada empresa
        // tiene su base), nunca a María.
        var otra = await app.LoginAsync("admin@demo.uy");
        var r = await otra.GetAsync($"/api/clientes/{maria.GetProperty("id").GetInt32()}/historial");
        if (r.StatusCode == HttpStatusCode.OK) Assert.NotEqual("María Rodríguez", (await Leer(r)).GetProperty("nombre").GetString());
    }

    const string Planilla =
        "Nombre y apellido;Cel;Domicilio;Barrio;Artefacto;Fecha;Reparación;Técnico;Garantía;Precio\n" +
        "Juan Pérez;099 111 222;Av. Rivera 1000;Pocitos;Estufa Amesti;12/03/2024;Cambio de vidrio;Pablo;6 meses;2500\n" +
        "JUAN PEREZ;+598 99111222;;;Estufa Amesti;15/06/2025;Limpieza de ducto;Raúl;;1800\n" +     // mismo cliente, otro formato
        "\"Gómez, Ana\";2600 1234;Comercio 2000;;Cocina Orbis;2025-01-20;Cambio de termostato;;;\n" +
        "Pedro Sosa;;Br. Artigas 500;;;ayer;Revisión;;;\n" +                                            // fecha que no se entiende
        "María Rodríguez;099 210 001;;;;;;;;\n" +                                                       // ya existe en el sistema
        ";099 999 999;Sin nombre 1;;;;;;;\n";                                                           // sin nombre

    [Fact]
    public async Task Planilla_historica_vista_previa_no_guarda_y_despues_importa_sin_duplicar()
    {
        using var app = new App();
        var admin = await app.LoginAsync("service@demo.uy");
        var antes = (await Leer(await admin.GetAsync("/api/clientes"))).GetArrayLength();

        var previa = await ImportarAsync(admin, Planilla, confirmar: false);
        Assert.False(previa.GetProperty("confirmado").GetBoolean());
        Assert.Equal(3, previa.GetProperty("clientesNuevos").GetInt32());     // Juan, Ana, Pedro
        Assert.Equal(1, previa.GetProperty("clientesExistentes").GetInt32()); // María
        Assert.Equal(1, previa.GetProperty("filasUnidas").GetInt32());        // las dos filas de Juan
        Assert.Equal(3, previa.GetProperty("visitasNuevas").GetInt32());
        Assert.Equal(2, previa.GetProperty("errores").GetArrayLength());      // fecha "ayer" y fila sin nombre
        var cols = previa.GetProperty("columnas").EnumerateArray().ToDictionary(c => c.GetProperty("encabezado").GetString()!, c => c.GetProperty("campo").GetString());
        Assert.Equal("Teléfono", cols["Cel"]);
        Assert.Equal("Equipo", cols["Artefacto"]);
        Assert.Equal("Trabajo realizado", cols["Reparación"]);
        Assert.Equal("Va a observaciones", cols["Precio"]);
        Assert.Equal(antes, (await Leer(await admin.GetAsync("/api/clientes"))).GetArrayLength()); // nada guardado

        var final = await ImportarAsync(admin, Planilla, confirmar: true);
        Assert.True(final.GetProperty("confirmado").GetBoolean());
        var clientes = (await Leer(await admin.GetAsync("/api/clientes"))).EnumerateArray().ToList();
        Assert.Equal(antes + 3, clientes.Count);

        var juan = clientes.First(c => c.GetProperty("nombre").GetString() == "Juan Pérez");
        Assert.Equal("Av. Rivera 1000, Pocitos", juan.GetProperty("direccion").GetString());
        var ficha = await Leer(await admin.GetAsync($"/api/clientes/{juan.GetProperty("id").GetInt32()}/historial"));
        var visitas = ficha.GetProperty("visitas").EnumerateArray().ToList();
        Assert.Equal(2, visitas.Count);
        Assert.Equal("Limpieza de ducto", visitas[0].GetProperty("trabajo").GetString());
        Assert.True(visitas[0].GetProperty("historica").GetBoolean());
        Assert.Contains("Técnico: Raúl", visitas[0].GetProperty("observacion").GetString());   // no existe en el sistema
        Assert.Contains("Precio: 1800", visitas[0].GetProperty("observacion").GetString());    // columna no reconocida
        Assert.Equal("Pablo", visitas[1].GetProperty("chofer").GetString());                   // sí existe
        Assert.Equal("2024-09-12", visitas[1].GetProperty("garantiaHasta").GetString());       // 6 meses desde la visita

        // Importar la misma planilla otra vez no duplica nada.
        var otraVez = await ImportarAsync(admin, Planilla, confirmar: true);
        Assert.Equal(0, otraVez.GetProperty("clientesNuevos").GetInt32());
        Assert.Equal(0, otraVez.GetProperty("visitasNuevas").GetInt32());
        Assert.Equal(3, otraVez.GetProperty("visitasRepetidas").GetInt32());
    }

    [Fact]
    public async Task Planilla_en_excel_se_importa_y_sin_columna_cliente_avisa()
    {
        using var app = new App();
        var admin = await app.LoginAsync("service@demo.uy");

        using var libro = new XLWorkbook();
        var h = libro.Worksheets.Add("Hoja1");
        h.Cell(1, 1).Value = "Cliente"; h.Cell(1, 2).Value = "Teléfono"; h.Cell(1, 3).Value = "Fecha"; h.Cell(1, 4).Value = "Trabajo";
        h.Cell(2, 1).Value = "Lorena Díaz"; h.Cell(2, 2).Value = 94327000; h.Cell(2, 3).Value = new DateTime(2025, 5, 2); h.Cell(2, 4).Value = "Instalación";
        var ms = new MemoryStream();
        libro.SaveAs(ms);
        var archivo = new ByteArrayContent(ms.ToArray());
        archivo.Headers.ContentType = new MediaTypeHeaderValue("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        var form = new MultipartFormDataContent { { archivo, "archivo", "clientes.xlsx" }, { new StringContent("true"), "confirmar" } };
        var r = await Leer(await admin.PostAsync("/api/importar/historial", form));
        Assert.Equal(1, r.GetProperty("visitasNuevas").GetInt32());
        var lorena = (await Leer(await admin.GetAsync("/api/clientes"))).EnumerateArray().First(c => c.GetProperty("nombre").GetString() == "Lorena Díaz");
        Assert.Equal("94327000", lorena.GetProperty("telefono").GetString());
        Assert.Equal("2025-05-02", lorena.GetProperty("ultima").GetString());

        var sinCliente = new MultipartFormDataContent { { new StringContent("Fecha;Trabajo\n01/01/2025;algo"), "texto" } };
        var mal = await admin.PostAsync("/api/importar/historial", sinCliente);
        Assert.Equal(HttpStatusCode.BadRequest, mal.StatusCode);
        Assert.Contains("columna del cliente", (await Leer(mal)).GetProperty("error").GetString());

        // Solo el dueño importa.
        var pablo = await app.LoginAsync("pablo@demo.uy");
        Assert.Equal(HttpStatusCode.Forbidden, (await pablo.PostAsync("/api/importar/historial", new MultipartFormDataContent { { new StringContent("a"), "texto" } })).StatusCode);
    }

    [Fact]
    public async Task Exportar_a_excel_trae_visitas_y_clientes()
    {
        using var app = new App();
        var admin = await app.LoginAsync("service@demo.uy");
        var r = await admin.GetAsync("/api/exportar");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Contains("visitas-", r.Content.Headers.ContentDisposition?.FileName);

        using var libro = new XLWorkbook(await r.Content.ReadAsStreamAsync());
        var visitas = libro.Worksheet("Visitas");
        Assert.Equal("Trabajo realizado", visitas.Cell(1, 8).GetString());
        Assert.True(visitas.LastRowUsed()!.RowNumber() > 15);
        Assert.Equal(9, libro.Worksheet("Clientes").LastRowUsed()!.RowNumber()); // 8 clientes + encabezado

        var pablo = await app.LoginAsync("pablo@demo.uy");
        Assert.Equal(HttpStatusCode.Forbidden, (await pablo.GetAsync("/api/exportar")).StatusCode);
    }

    [Fact]
    public async Task Cada_empresa_tiene_su_marca()
    {
        using var app = new App();
        var admin = await app.LoginAsync("admin@demo.uy");
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync("/api/empresa", new { nombre = "Distribuidora Ejemplo", color = "rojo" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync("/api/empresa", new { nombre = "Distribuidora Ejemplo", fuente = "Comic Sans" })).StatusCode);

        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync("/api/empresa", new { nombre = "Distribuidora Ejemplo", encabezado = "Arcoiris" })).StatusCode);
        var r = await admin.PutAsJsonAsync("/api/empresa", new { nombre = "Distribuidora Ejemplo", color = "#1E40AF", fuente = "poppins", encabezado = "claro", bordes = "Rectos" });
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var yo = await Leer(await admin.GetAsync("/api/auth/yo"));
        Assert.Equal("#1e40af", yo.GetProperty("marca").GetProperty("color").GetString());
        Assert.Equal("Poppins", yo.GetProperty("marca").GetProperty("fuente").GetString());
        Assert.Equal("Claro", yo.GetProperty("marca").GetProperty("encabezado").GetString());
        Assert.Equal("Rectos", yo.GetProperty("marca").GetProperty("bordes").GetString());

        var logo = new MultipartFormDataContent { { Imagen(), "logo", "logo.png" } };
        Assert.True((await Leer(await admin.PostAsync("/api/empresa/logo", logo))).GetProperty("tieneLogo").GetBoolean());
        Assert.Equal("image/png", (await admin.GetAsync("/api/empresa/logo")).Content.Headers.ContentType?.MediaType);

        // El service no cambió.
        var service = await app.LoginAsync("service@demo.uy");
        var suya = await Leer(await service.GetAsync("/api/empresa"));
        Assert.Equal("#b4411e", suya.GetProperty("color").GetString());
        Assert.False(suya.GetProperty("tieneLogo").GetBoolean());

        // El chofer ve la marca pero no la puede cambiar.
        var martin = await app.LoginAsync("martin@demo.uy");
        Assert.Equal(HttpStatusCode.OK, (await martin.GetAsync("/api/empresa")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await martin.PutAsJsonAsync("/api/empresa", new { nombre = "X" })).StatusCode);
    }

    [Fact]
    public async Task Corregir_visita_guarda_las_fotos_viejas_pero_no_las_muestra()
    {
        using var app = new App();
        var pablo = await app.LoginAsync("pablo@demo.uy");
        var id = await PrimeraPendienteAsync(pablo);
        var v = await Leer(await pablo.PostAsync($"/api/chofer/entregas/{id}/cerrar", Cierre("Primera vez", fotosDespues: 2)));
        var token = v.GetProperty("token").GetString();

        var admin = await app.LoginAsync("service@demo.uy");
        await admin.PostAsJsonAsync($"/api/entregas/{id}/reabrir", new { motivo = "Faltó una foto" });
        var hist = (await Leer(await admin.GetAsync($"/api/entregas/{id}/historial"))).EnumerateArray().Last();
        Assert.Contains("trabajo: Primera vez", hist.GetProperty("detalle").GetString());
        Assert.Contains("foto Despues", hist.GetProperty("detalle").GetString());

        var otra = await Leer(await pablo.PostAsync($"/api/chofer/entregas/{id}/cerrar", Cierre("Segunda vez", fotosDespues: 1)));
        Assert.Equal(1, otra.GetProperty("fotos").GetArrayLength());
        var comp = await Leer(await app.CreateClient().GetAsync($"/api/comprobantes/{token}"));
        Assert.Equal(1, comp.GetProperty("fotos").GetArrayLength());
        Assert.Equal("Segunda vez", comp.GetProperty("trabajo").GetString());
    }
}
