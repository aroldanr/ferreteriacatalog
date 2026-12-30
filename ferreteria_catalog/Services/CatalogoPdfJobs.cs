using System.Collections.Concurrent;

namespace ferreteria_catalog.Services;

public sealed class CatalogoPdfJobs
{
    private readonly ConcurrentDictionary<Guid, Trabajo> _trabajos = new();
    private readonly IServiceScopeFactory _scopes;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<CatalogoPdfJobs> _logger;

    public CatalogoPdfJobs(IServiceScopeFactory scopes, IWebHostEnvironment environment, ILogger<CatalogoPdfJobs> logger)
    {
        _scopes = scopes;
        _environment = environment;
        _logger = logger;
    }

    public Guid Iniciar(string usuario, string sucursal, string? termino, bool soloConExistencia)
    {
        LimpiarAnteriores();
        var trabajo = new Trabajo(usuario, sucursal);
        var id = Guid.NewGuid();
        _trabajos[id] = trabajo;
        _ = Task.Run(async () =>
        {
            try
            {
                using var scope = _scopes.CreateScope();
                var servicio = scope.ServiceProvider.GetRequiredService<IProductoService>();
                var productos = (await servicio.ObtenerProductosCatalogoAsync(termino, soloConExistencia)).ToList();
                var generador = new CatalogoPdfGenerator(_environment.ContentRootPath);
                using var pdf = generador.Generar(sucursal, productos);
                var ruta = Path.Combine(Path.GetTempPath(), $"catalogo-{id:N}.pdf");
                await using (var archivo = new FileStream(ruta, FileMode.CreateNew, FileAccess.Write, FileShare.Read))
                {
                    await pdf.CopyToAsync(archivo);
                }
                trabajo.Ruta = ruta;
                trabajo.ImagenesOmitidas = generador.ImagenesOmitidas;
                trabajo.Estado = "listo";
            }
            catch (Exception error)
            {
                _logger.LogError(error, "Error al generar el catálogo PDF {TrabajoId}", id);
                trabajo.Estado = "error";
            }
        });
        return id;
    }

    public Trabajo? Obtener(Guid id, string usuario)
    {
        return _trabajos.TryGetValue(id, out var trabajo) && trabajo.Usuario == usuario ? trabajo : null;
    }

    private void LimpiarAnteriores()
    {
        foreach (var (id, trabajo) in _trabajos)
        {
            if (trabajo.Creado < DateTime.UtcNow.AddHours(-1) && _trabajos.TryRemove(id, out var eliminado))
            {
                if (eliminado.Ruta is { } ruta)
                {
                    try
                    {
                        File.Delete(ruta);
                    }
                    catch (IOException error)
                    {
                        _logger.LogWarning(error, "No se pudo eliminar el catálogo temporal {TrabajoId}", id);
                    }
                }
            }
        }
    }

    public sealed class Trabajo
    {
        public Trabajo(string usuario, string sucursal)
        {
            Usuario = usuario;
            Sucursal = sucursal;
        }

        public string Usuario { get; }
        public string Sucursal { get; }
        public DateTime Creado { get; } = DateTime.UtcNow;
        public volatile string Estado = "preparando";
        public string? Ruta;
        public int ImagenesOmitidas;
    }
}
