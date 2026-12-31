using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ClosedXML.Excel;
using Microsoft.Data.Sqlite;

namespace Entregas.Tests;

/// <summary>Una base por empresa, configuración a medida (módulos, campos, vocabulario) y panel de súper administrador.</summary>
public class SuperTests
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

    static async Task<int> PrimeraPendienteAsync(HttpClient c) =>
        (await Leer(await c.GetAsync("/api/chofer/entregas"))).EnumerateArray()
            .First(e => e.GetProperty("estado").GetString() == "Pendiente").GetProperty("id").GetInt32();

    static async Task<int> IdEmpresaAsync(HttpClient super, string nombre) =>
        (await Leer(await super.GetAsync("/api/super/empresas"))).EnumerateArray()
            .First(e => e.GetProperty("nombre").GetString() == nombre).GetProperty("id").GetInt32();

    static List<string> Nombres(string db)
    {
        using var c = new SqliteConnection($"Data Source={db};Mode=ReadOnly;Pooling=False");
        c.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT Nombre FROM Clientes";
        var r = new List<string>();
        using var rd = cmd.ExecuteReader();
        while (rd.Read()) r.Add(rd.GetString(0));
        return r;
    }

    [Fact]
    public async Task Cada_empresa_tiene_su_propia_base_en_su_carpeta()
    {
        using var app = new App();
        await app.LoginAsync("admin@demo.uy"); // levanta la app y la semilla

        var reparto = Path.Combine(app.Carpeta, "empresas", "distribuidora-ejemplo", "datos.db");
        var service = Path.Combine(app.Carpeta, "empresas", "service-ejemplo", "datos.db");
        Assert.True(File.Exists(Path.Combine(app.Carpeta, "central.db")));
        Assert.Contains("Bar Central", Nombres(reparto));
        Assert.DoesNotContain("María Rodríguez", Nombres(reparto));
        Assert.Contains("María Rodríguez", Nombres(service));
        Assert.DoesNotContain("Bar Central", Nombres(service));

        // Las fotos también quedan en la carpeta de la empresa.
        var pablo = await app.LoginAsync("pablo@demo.uy");
        var id = await PrimeraPendienteAsync(pablo);
        var f = new MultipartFormDataContent
        {
            { new StringContent("Entregado"), "estado" }, { new StringContent("Ana"), "recibio" },
            { new StringContent("Limpieza"), "trabajo" }, { Imagen(), "firma", "f.png" }, { Imagen(), "despues", "d.png" },
        };
        Assert.Equal(HttpStatusCode.OK, (await pablo.PostAsync($"/api/chofer/entregas/{id}/cerrar", f)).StatusCode);
        Assert.Equal(2, Directory.GetFiles(Path.Combine(app.Carpeta, "empresas", "service-ejemplo", "archivos")).Length);
        Assert.False(Directory.Exists(Path.Combine(app.Carpeta, "empresas", "distribuidora-ejemplo", "archivos")));
    }

    [Fact]
    public async Task Pasar_de_prueba_a_produccion_lleva_usuarios_clientes_e_historial()
    {
        using var app = new App();
        var super = await app.LoginAsync("super@demo.uy");
        var r = await super.PostAsJsonAsync("/api/super/empresas",
            new { nombre = "Frio Sur", rubro = "ServicioTecnico", adminNombre = "Ana", adminEmail = "ana@friosur.uy", adminClave = "secreta1" });
        var id = (await Leer(r)).GetProperty("id").GetInt32();
        var ana = await app.LoginAsync("ana@friosur.uy", "secreta1");
        Assert.Equal("Prueba", (await Leer(await ana.GetAsync("/api/auth/yo"))).GetProperty("marca").GetProperty("ambiente").GetString());
        Assert.Equal(HttpStatusCode.Created, (await ana.PostAsJsonAsync("/api/choferes", new { nombre = "Raúl", email = "raul@friosur.uy", password = "secreta1" })).StatusCode);

        // Historial de su planilla + una visita cargada probando.
        var form = new MultipartFormDataContent
        {
            { new StringContent("cliente;direccion;telefono;fecha;trabajo\nMaría Pérez;Rivera 1234;099111222;10/05/2025;Carga de gas"), "texto" },
            { new StringContent("true"), "confirmar" },
        };
        Assert.Equal(HttpStatusCode.OK, (await ana.PostAsync("/api/importar/historial", form)).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await ana.PostAsJsonAsync("/api/entregas", new { cliente = "Cliente de prueba", direccion = "Calle 1", detalle = "Probando" })).StatusCode);

        // Extender la prueba.
        var hasta = DateOnly.FromDateTime(DateTime.Today.AddDays(40)).ToString("yyyy-MM-dd");
        Assert.Equal(hasta, (await Leer(await super.PutAsJsonAsync($"/api/super/empresas/{id}", new { pruebaHasta = hasta }))).GetProperty("pruebaHasta").GetString());

        var p = await super.PostAsJsonAsync($"/api/super/empresas/{id}/produccion", new { conservar = "Base" });
        Assert.Equal(HttpStatusCode.OK, p.StatusCode);
        Assert.Equal("Produccion", (await Leer(p)).GetProperty("ambiente").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await super.PostAsJsonAsync($"/api/super/empresas/{id}/produccion", new { conservar = "Base" })).StatusCode);

        // La sesión abierta sigue andando y ya apunta a producción: clientes sí, la visita de prueba no, el historial sí.
        Assert.Equal("Produccion", (await Leer(await ana.GetAsync("/api/auth/yo"))).GetProperty("marca").GetProperty("ambiente").GetString());
        var prod = Path.Combine(app.Carpeta, "empresas", "frio-sur", "datos.db");
        Assert.True(File.Exists(prod));
        Assert.Contains("María Pérez", Nombres(prod));
        var hoy = DateOnly.FromDateTime(DateTime.Today).ToString("yyyy-MM-dd");
        Assert.Empty((await Leer(await ana.GetAsync($"/api/entregas?fecha={hoy}"))).EnumerateArray());
        var maria = (await Leer(await ana.GetAsync("/api/clientes"))).EnumerateArray().First(c => c.GetProperty("nombre").GetString() == "María Pérez");
        Assert.True((await Leer(await ana.GetAsync($"/api/clientes/{maria.GetProperty("id").GetInt32()}/historial"))).GetProperty("visitas").GetArrayLength() >= 1);
        // Los usuarios conservan su login; la base de prueba quedó guardada.
        await app.LoginAsync("raul@friosur.uy", "secreta1");
        Assert.True(File.Exists(Path.Combine(app.Carpeta, "prueba", "empresas", "frio-sur", "datos.db")));
    }

    [Fact]
    public async Task Super_crea_una_empresa_y_su_administrador_entra()
    {
        using var app = new App();
        var admin = await app.LoginAsync("admin@demo.uy");
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.GetAsync("/api/super/empresas")).StatusCode);

        var super = await app.LoginAsync("super@demo.uy");
        Assert.Equal("Super", (await Leer(await super.GetAsync("/api/auth/yo"))).GetProperty("rol").GetString());
        // Email ya usado en otra empresa → 409.
        Assert.Equal(HttpStatusCode.Conflict, (await super.PostAsJsonAsync("/api/super/empresas",
            new { nombre = "X", adminNombre = "X", adminEmail = "martin@demo.uy", adminClave = "secreta1" })).StatusCode);

        var r = await super.PostAsJsonAsync("/api/super/empresas",
            new { nombre = "Reparaciones Araujo", rubro = "ServicioTecnico", adminNombre = "Lorena", adminEmail = "lorena@araujo.uy", adminClave = "secreta1" });
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        Assert.Equal("reparaciones-araujo", (await Leer(r)).GetProperty("carpeta").GetString());
        // Toda empresa nueva arranca en prueba, contra la base de prueba.
        Assert.Equal("Prueba", (await Leer(await super.GetAsync("/api/super/empresas/" + (await IdEmpresaAsync(super, "Reparaciones Araujo"))))).GetProperty("ambiente").GetString());
        Assert.True(File.Exists(Path.Combine(app.Carpeta, "prueba", "empresas", "reparaciones-araujo", "datos.db")));
        Assert.False(File.Exists(Path.Combine(app.Carpeta, "empresas", "reparaciones-araujo", "datos.db")));

        var lorena = await app.LoginAsync("lorena@araujo.uy", "secreta1");
        var yo = await Leer(await lorena.GetAsync("/api/auth/yo"));
        Assert.Equal("ServicioTecnico", yo.GetProperty("marca").GetProperty("rubro").GetString());
        Assert.True(yo.GetProperty("marca").GetProperty("modulos").GetProperty("garantia").GetBoolean());
        Assert.Equal(0, (await Leer(await lorena.GetAsync("/api/clientes"))).GetArrayLength());

        // Un técnico nuevo no puede usar un email de otra empresa.
        Assert.Equal(HttpStatusCode.Conflict, (await lorena.PostAsJsonAsync("/api/choferes", new { nombre = "Pablo", email = "pablo@demo.uy", password = "secreta1" })).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await lorena.PostAsJsonAsync("/api/choferes", new { nombre = "Raúl", email = "raul@araujo.uy", password = "secreta1" })).StatusCode);
        await app.LoginAsync("raul@araujo.uy", "secreta1");
    }

    [Fact]
    public async Task Modulos_apagados_no_se_piden_ni_se_guardan()
    {
        using var app = new App();
        var super = await app.LoginAsync("super@demo.uy");
        var id = await IdEmpresaAsync(super, "Service Ejemplo");
        var r = await super.PutAsJsonAsync($"/api/super/empresas/{id}", new
        {
            modulos = new { firma = "Opcional", fotos = false, gps = false, trabajoRealizado = true, exportarExcel = false, importar = false, verAnteriores = false },
        });
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);

        var pablo = await app.LoginAsync("pablo@demo.uy");
        var v = await PrimeraPendienteAsync(pablo);
        Assert.Equal(0, (await Leer(await pablo.GetAsync($"/api/chofer/entregas/{v}/anteriores"))).GetProperty("visitas").GetArrayLength());

        // Sin firma ni nombre (firma opcional), con una foto y GPS que se ignoran.
        var f = new MultipartFormDataContent
        {
            { new StringContent("Entregado"), "estado" }, { new StringContent("Revisión"), "trabajo" }, { Imagen(), "despues", "d.png" },
            { new StringContent("-34.9"), "lat" }, { new StringContent("-56.1"), "lng" },
        };
        var cerrada = await Leer(await pablo.PostAsync($"/api/chofer/entregas/{v}/cerrar", f));
        Assert.Equal("Entregado", cerrada.GetProperty("estado").GetString());
        Assert.Equal(0, cerrada.GetProperty("fotos").GetArrayLength());
        Assert.Equal(JsonValueKind.Null, cerrada.GetProperty("lat").ValueKind);

        var oficina = await app.LoginAsync("service@demo.uy");
        Assert.Equal(HttpStatusCode.Forbidden, (await oficina.GetAsync("/api/exportar")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await oficina.PostAsync("/api/importar/historial", new MultipartFormDataContent { { new StringContent("a"), "texto" } })).StatusCode);
    }

    [Fact]
    public async Task Campos_propios_se_validan_y_salen_en_el_comprobante_y_el_excel()
    {
        using var app = new App();
        var pablo = await app.LoginAsync("pablo@demo.uy");
        var v = await PrimeraPendienteAsync(pablo);
        MultipartFormDataContent Cierre(string monto, string pago) => new()
        {
            { new StringContent("Entregado"), "estado" }, { new StringContent("Ana"), "recibio" }, { new StringContent("Cambio de bujía"), "trabajo" },
            { Imagen(), "firma", "f.png" }, { new StringContent(monto), "extra.monto" }, { new StringContent(pago), "extra.pago" },
        };
        Assert.Equal(HttpStatusCode.BadRequest, (await pablo.PostAsync($"/api/chofer/entregas/{v}/cerrar", Cierre("mucho", "Efectivo"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await pablo.PostAsync($"/api/chofer/entregas/{v}/cerrar", Cierre("100", "Bitcoin"))).StatusCode);
        var ok = await Leer(await pablo.PostAsync($"/api/chofer/entregas/{v}/cerrar", Cierre("2500,50", "transferencia")));
        Assert.Equal("2500.50", ok.GetProperty("extras").GetProperty("monto").GetString());
        Assert.Equal("Transferencia", ok.GetProperty("extras").GetProperty("pago").GetString());

        var comp = await Leer(await app.CreateClient().GetAsync($"/api/comprobantes/{ok.GetProperty("token").GetString()}"));
        Assert.Contains(comp.GetProperty("extras").EnumerateArray(), x => x.GetProperty("nombre").GetString() == "Monto cobrado");

        var oficina = await app.LoginAsync("service@demo.uy");
        using var libro = new XLWorkbook(await (await oficina.GetAsync("/api/exportar")).Content.ReadAsStreamAsync());
        var hoja = libro.Worksheet("Visitas");
        var col = hoja.Row(1).CellsUsed().First(c => c.GetString() == "Monto cobrado").Address.ColumnNumber;
        Assert.Contains(hoja.Column(col).CellsUsed().Skip(1), c => c.DataType == XLDataType.Number && c.GetDouble() == 2500.5);

        // Si el súper lo marca obligatorio, sin él no se cierra.
        var super = await app.LoginAsync("super@demo.uy");
        var id = await IdEmpresaAsync(super, "Service Ejemplo");
        var cfg = await Leer(await super.GetAsync($"/api/super/empresas/{id}"));
        var campos = cfg.GetProperty("campos").Deserialize<List<Dictionary<string, object>>>(Json)!;
        campos[1]["obligatorio"] = true;
        Assert.Equal(HttpStatusCode.OK, (await super.PutAsJsonAsync($"/api/super/empresas/{id}", new { campos })).StatusCode);
        var otra = await PrimeraPendienteAsync(pablo);
        var sinPago = new MultipartFormDataContent
        {
            { new StringContent("Entregado"), "estado" }, { new StringContent("Ana"), "recibio" }, { new StringContent("x"), "trabajo" }, { Imagen(), "firma", "f.png" },
        };
        var mal = await pablo.PostAsync($"/api/chofer/entregas/{otra}/cerrar", sinPago);
        Assert.Equal(HttpStatusCode.BadRequest, mal.StatusCode);
        Assert.Contains("Forma de pago", (await Leer(mal)).GetProperty("error").GetString());

        // Una lista sin opciones no se acepta.
        Assert.Equal(HttpStatusCode.BadRequest, (await super.PutAsJsonAsync($"/api/super/empresas/{id}",
            new { campos = new[] { new { nombre = "Zona", tipo = "Lista" } } })).StatusCode);
    }

    [Fact]
    public async Task Planilla_con_columna_igual_a_un_campo_propio_la_carga_en_ese_campo()
    {
        using var app = new App();
        var oficina = await app.LoginAsync("service@demo.uy");
        var form = new MultipartFormDataContent
        {
            { new StringContent("Cliente;Fecha;Trabajo;Monto cobrado\nNuevo Cliente;01/02/2025;Instalación;1500"), "texto" },
            { new StringContent("true"), "confirmar" },
        };
        var r = await Leer(await oficina.PostAsync("/api/importar/historial", form));
        Assert.Contains(r.GetProperty("columnas").EnumerateArray(), c => c.GetProperty("campo").GetString() == "Monto cobrado");
        var cli = (await Leer(await oficina.GetAsync("/api/clientes"))).EnumerateArray().First(c => c.GetProperty("nombre").GetString() == "Nuevo Cliente");
        var ficha = await Leer(await oficina.GetAsync($"/api/clientes/{cli.GetProperty("id").GetInt32()}/historial"));
        var visita = ficha.GetProperty("visitas")[0];
        Assert.Equal("1500", visita.GetProperty("extras").GetProperty("monto").GetString());
        Assert.Equal(JsonValueKind.Null, visita.GetProperty("observacion").ValueKind);
    }

    [Fact]
    public async Task Vocabulario_propio_de_la_empresa()
    {
        using var app = new App();
        var super = await app.LoginAsync("super@demo.uy");
        var id = await IdEmpresaAsync(super, "Service Ejemplo");
        Assert.Equal(HttpStatusCode.BadRequest, (await super.PutAsJsonAsync($"/api/super/empresas/{id}", new { vocabulario = new { cualquiera = "x" } })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await super.PutAsJsonAsync($"/api/super/empresas/{id}",
            new { vocabulario = new { entrega = "orden de trabajo", entregas = "órdenes de trabajo", Entregado = "Cerrada" } })).StatusCode);

        var oficina = await app.LoginAsync("service@demo.uy");
        var m = await Leer(await oficina.GetAsync("/api/empresa"));
        Assert.Equal("orden de trabajo", m.GetProperty("vocabulario").GetProperty("entrega").GetString());
        var excel = await oficina.GetAsync("/api/exportar");
        Assert.Contains("ordenes-de-trabajo", excel.Content.Headers.ContentDisposition?.FileName);
        using var libro = new XLWorkbook(await excel.Content.ReadAsStreamAsync());
        var hoja = libro.Worksheets.First();
        var estado = hoja.Row(1).CellsUsed().First(c => c.GetString() == "Estado").Address.ColumnNumber;
        Assert.Contains(hoja.Column(estado).CellsUsed(), c => c.GetString() == "Cerrada");
    }

    [Fact]
    public async Task Empresa_suspendida_no_entra_pero_conserva_los_datos()
    {
        using var app = new App();
        var pablo = await app.LoginAsync("pablo@demo.uy");
        var cerrada = (await Leer(await (await app.LoginAsync("service@demo.uy")).GetAsync("/api/entregas"))).EnumerateArray()
            .First(e => e.GetProperty("estado").GetString() != "Pendiente").GetProperty("token").GetString();
        var super = await app.LoginAsync("super@demo.uy");
        var id = await IdEmpresaAsync(super, "Service Ejemplo");

        await super.PutAsJsonAsync($"/api/super/empresas/{id}", new { activa = false });
        Assert.Equal(HttpStatusCode.Unauthorized, (await pablo.GetAsync("/api/chofer/entregas")).StatusCode); // se le corta la sesión
        var login = await app.CreateClient().PostAsJsonAsync("/api/auth/login", new { email = "pablo@demo.uy", password = "demo1234" });
        Assert.Equal(HttpStatusCode.Forbidden, login.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await app.CreateClient().GetAsync($"/api/comprobantes/{cerrada}")).StatusCode);
        // La otra empresa sigue normal.
        await app.LoginAsync("martin@demo.uy");

        await super.PutAsJsonAsync($"/api/super/empresas/{id}", new { activa = true });
        var oficina = await app.LoginAsync("service@demo.uy");
        Assert.Equal(8, (await Leer(await oficina.GetAsync("/api/clientes"))).GetArrayLength());
    }

    [Fact]
    public async Task Super_entra_como_soporte_y_vuelve()
    {
        using var app = new App();
        var super = await app.LoginAsync("super@demo.uy");
        var id = await IdEmpresaAsync(super, "Service Ejemplo");
        Assert.Equal(HttpStatusCode.NoContent, (await super.PostAsync($"/api/super/empresas/{id}/entrar", null)).StatusCode);

        var yo = await Leer(await super.GetAsync("/api/auth/yo"));
        Assert.True(yo.GetProperty("soporte").GetBoolean());
        Assert.Equal("Service Ejemplo", yo.GetProperty("empresa").GetString());
        Assert.Equal(5, (await Leer(await super.GetAsync("/api/entregas"))).GetArrayLength());
        var nueva = await Leer(await super.PostAsJsonAsync("/api/entregas", new { cliente = "Cliente Soporte", direccion = "Calle 1", detalle = "Prueba" }));
        var hist = await Leer(await super.GetAsync($"/api/entregas/{nueva.GetProperty("id").GetInt32()}/historial"));
        Assert.Contains("(soporte)", hist[0].GetProperty("usuario").GetString());
        Assert.Equal(HttpStatusCode.Forbidden, (await super.GetAsync("/api/super/empresas")).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await super.PostAsync("/api/super/volver", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await super.GetAsync("/api/super/empresas")).StatusCode);

        // Un administrador común no puede "volver" a súper.
        var admin = await app.LoginAsync("admin@demo.uy");
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.PostAsync("/api/super/volver", null)).StatusCode);
    }

    [Fact]
    public async Task Respaldo_de_una_empresa_trae_su_base_y_sus_archivos()
    {
        using var app = new App();
        var oficina = await app.LoginAsync("service@demo.uy");
        await oficina.PostAsync("/api/empresa/logo", new MultipartFormDataContent { { Imagen(), "logo", "logo.png" } });

        var super = await app.LoginAsync("super@demo.uy");
        var id = await IdEmpresaAsync(super, "Service Ejemplo");
        var r = await super.GetAsync($"/api/super/empresas/{id}/respaldo");
        Assert.Equal("application/zip", r.Content.Headers.ContentType?.MediaType);
        using var zip = new ZipArchive(await r.Content.ReadAsStreamAsync());
        Assert.Contains(zip.Entries, e => e.FullName == "datos.db");
        Assert.Contains(zip.Entries, e => e.FullName.StartsWith("archivos/logo-"));

        var tmp = Path.Combine(app.Carpeta, "check.db");
        zip.GetEntry("datos.db")!.ExtractToFile(tmp);
        Assert.Contains("María Rodríguez", Nombres(tmp));
        Assert.DoesNotContain("Bar Central", Nombres(tmp));
    }
}
