using System.Collections.Concurrent;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;

namespace ferreteria_catalog.Services;

public sealed class CatalogoPdfJobs
{
    private readonly ConcurrentDictionary<Guid, Trabajo> _trabajos = new();
    private readonly SemaphoreSlim _generacion = new(1, 1);
    private readonly object _inicio = new();
    private readonly IServiceScopeFactory _scopes;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<CatalogoPdfJobs> _logger;

    public CatalogoPdfJobs(IServiceScopeFactory scopes, IWebHostEnvironment environment, ILogger<CatalogoPdfJobs> logger)
    {
        _scopes = scopes;
        _environment = environment;
        _logger = logger;
    }

    public Guid Iniciar(string usuario, string sucursal, string? termino, bool soloConExistencia, int[] marcas)
    {
        LimpiarAnteriores();
        termino = termino?.Trim();
        marcas = marcas.Where(id => id > 0).Distinct().OrderBy(id => id).ToArray();
        Trabajo trabajo;
        Guid id;
        lock (_inicio)
        {
            foreach (var (existenteId, existente) in _trabajos)
            {
                if (existente.Usuario == usuario && existente.Sucursal == sucursal &&
                    existente.Termino == termino && existente.SoloConExistencia == soloConExistencia &&
                    existente.Marcas.SequenceEqual(marcas) &&
                    existente.Estado == "preparando")
                {
                    return existenteId;
                }
            }

            trabajo = new Trabajo(usuario, sucursal, termino, soloConExistencia, marcas);
            id = Guid.NewGuid();
            _trabajos[id] = trabajo;
        }
        _ = Task.Run(async () =>
        {
            var carpetaTemporal = Path.Combine(Path.GetTempPath(), $"catalogo-partes-{id:N}");
            await _generacion.WaitAsync();
            try
            {
                using var scope = _scopes.CreateScope();
                var servicio = scope.ServiceProvider.GetRequiredService<IProductoService>();
                var productos = (await servicio.ObtenerProductosCatalogoAsync(termino, soloConExistencia, marcas)).ToList();
                Directory.CreateDirectory(carpetaTemporal);
                const int productosPorParte = 360;
                var totalPartes = Math.Max(1, (productos.Count + productosPorParte - 1) / productosPorParte);
                var partes = new List<string>();
                for (var indice = 0; indice < totalPartes; indice++)
                {
                    var productosParte = productos.Skip(indice * productosPorParte).Take(productosPorParte).ToList();
                    var generador = new CatalogoPdfGenerator(_environment.ContentRootPath);
                    var indiceActual = indice;
                    using var pdfParte = generador.Generar(sucursal, productosParte,
                        (actual, total) => trabajo.Porcentaje = (indiceActual * 40 + actual) * 85 / (totalPartes * 40),
                        primeraPaginaProducto: indice * 40,
                        incluirPortada: indice == 0);
                    var rutaParte = Path.Combine(carpetaTemporal, $"parte-{indice:D3}.pdf");
                    await using (var archivoParte = new FileStream(rutaParte, FileMode.CreateNew, FileAccess.Write, FileShare.Read))
                    {
                        await pdfParte.CopyToAsync(archivoParte);
                    }
                    partes.Add(rutaParte);
                    trabajo.ImagenesOmitidas += generador.ImagenesOmitidas;
                }

                var ruta = Path.Combine(Path.GetTempPath(), $"catalogo-{id:N}.pdf");
                using (var completo = new PdfDocument())
                {
                    foreach (var parte in partes)
                    {
                        using var origen = PdfReader.Open(parte, PdfDocumentOpenMode.Import);
                        foreach (var pagina in origen.Pages)
                        {
                            completo.AddPage(pagina);
                        }
                    }
                    completo.Save(ruta);
                }
                trabajo.Ruta = ruta;
                trabajo.Porcentaje = 100;
                trabajo.Estado = "listo";
            }
            catch (Exception error)
            {
                _logger.LogError(error, "Error al generar el catálogo PDF {TrabajoId}", id);
                trabajo.Estado = "error";
            }
            finally
            {
                _generacion.Release();
                try
                {
                    if (Directory.Exists(carpetaTemporal)) Directory.Delete(carpetaTemporal, recursive: true);
                }
                catch (IOException error)
                {
                    _logger.LogWarning(error, "No se pudieron borrar las partes del catálogo {TrabajoId}", id);
                }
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
        public Trabajo(string usuario, string sucursal, string? termino, bool soloConExistencia, int[] marcas)
        {
            Usuario = usuario;
            Sucursal = sucursal;
            Termino = termino;
            SoloConExistencia = soloConExistencia;
            Marcas = marcas;
        }

        public string Usuario { get; }
        public string Sucursal { get; }
        public string? Termino { get; }
        public bool SoloConExistencia { get; }
        public int[] Marcas { get; }
        public DateTime Creado { get; } = DateTime.UtcNow;
        public volatile string Estado = "preparando";
        public string? Ruta;
        public int ImagenesOmitidas;
        public volatile int Porcentaje;
    }
}
