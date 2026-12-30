namespace ferreteria_catalog.Services;

public sealed class CatalogoImagenes
{
    private readonly Dictionary<string, string> _archivos = new(StringComparer.OrdinalIgnoreCase);

    public CatalogoImagenes(string contentRoot)
    {
        var carpeta = Path.Combine(contentRoot, "images");
        if (!Directory.Exists(carpeta)) return;

        // Una sola lectura de la carpeta, incluso para catálogos con miles de productos.
        foreach (var ruta in Directory.EnumerateFiles(carpeta)
            .Where(ruta => EsImagen(Path.GetExtension(ruta)))
            .OrderByDescending(File.GetLastWriteTimeUtc)
            .ThenBy(ruta => Prioridad(Path.GetExtension(ruta))))
        {
            _archivos.TryAdd(Path.GetFileNameWithoutExtension(ruta), ruta);
        }
    }

    public string? RutaPara(string? codigo)
    {
        return codigo != null && _archivos.TryGetValue(codigo, out var ruta) ? ruta : null;
    }

    public string? UrlPara(string? codigo)
    {
        var ruta = RutaPara(codigo);
        return ruta == null ? null : "/images/" + Uri.EscapeDataString(Path.GetFileName(ruta));
    }

    private static bool EsImagen(string extension) => Prioridad(extension) < 3;

    private static int Prioridad(string extension) => extension.ToLowerInvariant() switch
    {
        ".jpg" => 0,
        ".jpeg" => 1,
        ".png" => 2,
        _ => 3
    };
}
