using System.Text.Json;

namespace AvisoRespuestas;

/// <summary>
/// Guarda en un archivo los IDs de mails ya revisados, para no avisar dos veces
/// (ni siquiera si el programa se reinicia).
/// </summary>
public sealed class EstadoProcesados
{
    private const int Maximo = 5000;
    private readonly string _archivo;
    private readonly List<string> _orden = [];
    private readonly HashSet<string> _ids = [];

    public bool Inicializado { get; private set; }

    public EstadoProcesados(string archivo)
    {
        _archivo = archivo;
        if (!File.Exists(archivo)) return;
        var datos = JsonSerializer.Deserialize<Datos>(File.ReadAllText(archivo));
        if (datos is null) return;
        Inicializado = datos.Inicializado;
        foreach (var id in datos.Ids) Agregar(id);
    }

    public bool YaProcesado(string id) => _ids.Contains(id);

    public void Marcar(string id) => Agregar(id);

    public void MarcarInicializado() => Inicializado = true;

    public void Guardar()
    {
        var carpeta = Path.GetDirectoryName(Path.GetFullPath(_archivo));
        if (!string.IsNullOrEmpty(carpeta)) Directory.CreateDirectory(carpeta);
        var tmp = _archivo + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(new Datos(Inicializado, _orden)));
        File.Move(tmp, _archivo, overwrite: true);
    }

    private void Agregar(string id)
    {
        if (!_ids.Add(id)) return;
        _orden.Add(id);
        if (_orden.Count > Maximo)
        {
            _ids.Remove(_orden[0]);
            _orden.RemoveAt(0);
        }
    }

    private sealed record Datos(bool Inicializado, List<string> Ids);
}
