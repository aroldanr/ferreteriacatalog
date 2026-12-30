using ferreteria_catalog.Models.CustomEntities;
using ferreteria_catalog.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;

namespace ferreteria_catalog.Pages.Productos
{
    [Authorize(Roles = "Admin,Colab")]
    public class CatalogoPdfPreviewModel : PageModel
    {
        private readonly IProductoService _productoService;
        private readonly IWebHostEnvironment _environment;
        private CatalogoImagenes? _imagenes;

        public CatalogoPdfPreviewModel(IProductoService productoService, IWebHostEnvironment environment)
        {
            _productoService = productoService;
            _environment = environment;
        }

        public string? ImagenUrl(string? codigo) => _imagenes?.UrlPara(codigo);

        public IReadOnlyList<ProductoDTO> Productos { get; private set; } = [];
        public string TituloSucursal { get; private set; } = string.Empty;
        public string SucursalId { get; private set; } = string.Empty;
        public string LogoPrincipalSrc { get; private set; } = string.Empty;
        public string LogoSecundarioSrc { get; private set; } = string.Empty;
        public string PortadaSrc { get; private set; } = string.Empty;
        public bool AutoPrint { get; private set; }
        public string Termino { get; private set; } = string.Empty;
        public int[] MarcasSeleccionadas { get; private set; } = [];
        public bool SoloConExistencia { get; private set; } = true;
        public string SloganPrincipal { get; private set; } = string.Empty;
        public string SloganSecundario { get; private set; } = string.Empty;
        public bool EsChulin => SucursalId == "chulin";
        public bool EsCardoza => SucursalId == "cardoza";
        public int PaginaVista { get; private set; } = 1;
        public int TotalPaginasProductos => Math.Max(1, (Productos.Count + 8) / 9);
        public int TotalVistas => Math.Max(1, (TotalPaginasProductos + 9) / 10);
        public int PrimeraPaginaProducto => (PaginaVista - 1) * 10;
        public int UltimaPaginaProducto => Math.Min(PrimeraPaginaProducto + 10, TotalPaginasProductos);

        public async Task<IActionResult> OnGetAsync(string? sucursal, string? termino, int[]? marcas, bool soloConExistencia = true, bool autoPrint = false, int pagina = 1)
        {
            var configuracion = ObtenerSucursal(sucursal);
            if (configuracion == null)
            {
                return RedirectToPage("/Productos/CatalogoPdf");
            }

            if (configuracion.Id == "cardoza" && !User.IsInRole("Admin"))
            {
                return Forbid();
            }

            MarcasSeleccionadas = NormalizarMarcas(marcas);
            var productos = await _productoService.ObtenerProductosCatalogoAsync(termino, soloConExistencia, MarcasSeleccionadas);

            Productos = productos.ToList();
            PaginaVista = Math.Clamp(pagina, 1, TotalVistas);
            _imagenes = new CatalogoImagenes(_environment.ContentRootPath);
            SucursalId = configuracion.Id;
            TituloSucursal = configuracion.Nombre;
            LogoPrincipalSrc = ConvertirImagenBase64(configuracion.LogoPrincipalArchivo);
            LogoSecundarioSrc = string.IsNullOrWhiteSpace(configuracion.LogoSecundarioArchivo)
                ? string.Empty
                : ConvertirImagenBase64(configuracion.LogoSecundarioArchivo);
            PortadaSrc = ConvertirImagenBase64(configuracion.PortadaArchivo);
            AutoPrint = autoPrint;
            Termino = termino?.Trim() ?? string.Empty;
            SoloConExistencia = soloConExistencia;
            SloganPrincipal = configuracion.SloganPrincipal;
            SloganSecundario = configuracion.SloganSecundario;

            return Page();
        }

        public IActionResult OnGetDescargar(string? sucursal, string? termino, int[]? marcas, bool soloConExistencia = true)
        {
            var configuracion = ObtenerSucursal(sucursal);
            if (configuracion == null)
            {
                return RedirectToPage("/Productos/CatalogoPdf");
            }

            if (configuracion.Id == "cardoza" && !User.IsInRole("Admin"))
            {
                return Forbid();
            }

            return Redirect(CrearUrl("/Productos/CatalogoPdfDescarga", configuracion.Id, termino, soloConExistencia, NormalizarMarcas(marcas)));
        }

        public string UrlVista(int pagina) => CrearUrl(
            "/Productos/CatalogoPdfPreview", SucursalId, Termino, SoloConExistencia, MarcasSeleccionadas, pagina);

        public string UrlDescarga() => CrearUrl(
            "/Productos/CatalogoPdfPreview?handler=Descargar", SucursalId, Termino, SoloConExistencia, MarcasSeleccionadas);

        private static int[] NormalizarMarcas(int[]? marcas) =>
            (marcas ?? []).Where(id => id > 0).Distinct().OrderBy(id => id).ToArray();

        private static string CrearUrl(string ruta, string sucursal, string? termino, bool soloConExistencia, int[] marcas, int? pagina = null)
        {
            var parametros = new List<KeyValuePair<string, string?>>
            {
                new("sucursal", sucursal),
                new("termino", termino),
                new("soloConExistencia", soloConExistencia.ToString())
            };
            if (pagina.HasValue) parametros.Add(new("pagina", pagina.Value.ToString()));
            parametros.AddRange(marcas.Select(id => new KeyValuePair<string, string?>("marcas", id.ToString())));
            return QueryHelpers.AddQueryString(ruta, parametros);
        }

        private static SucursalCatalogoConfig? ObtenerSucursal(string? sucursal)
        {
            var sucursalId = sucursal?.Trim().ToLowerInvariant();

            return sucursalId switch
            {
                "chulin" => new SucursalCatalogoConfig(
                    "chulin",
                    "Ferretería Chulín",
                    "Ferreteria chulin logo.jpg",
                    "Ferreteria chulin encabezado.jpg",
                    "PORTADA CHULIN 02.jpg.jpeg",
                    "Herramientas manuales, inalámbricas y eléctricas.",
                    "Accesorios para baños, cocinas y mucho más."),
                "cardoza" => new SucursalCatalogoConfig(
                    "cardoza",
                    "Ferretería Ruiz Cardoza",
                    "Ferreteria ruiz cardoza logo.jpg",
                    "Ferreteria ruiz cardoza pie de pagina.jpg",
                    "PORTADA FERRETERUA RUZ CARDOZA.jpg.jpeg",
                    "Materiales y Accesorios",
                    "Servicio y Calidad"),
                _ => null
            };
        }

        private static string ConvertirImagenBase64(string nombreArchivo)
        {
            var ruta = Path.Combine(Directory.GetCurrentDirectory(), "images_pdf_catalog", nombreArchivo);
            var extension = Path.GetExtension(nombreArchivo).ToLowerInvariant();
            var mimeType = extension switch
            {
                ".png" => "image/png",
                ".jpg" => "image/jpeg",
                ".jpeg" => "image/jpeg",
                _ => "application/octet-stream"
            };

            var bytes = System.IO.File.ReadAllBytes(ruta);
            return $"data:{mimeType};base64,{Convert.ToBase64String(bytes)}";
        }

        private sealed record SucursalCatalogoConfig(
            string Id,
            string Nombre,
            string LogoPrincipalArchivo,
            string? LogoSecundarioArchivo,
            string PortadaArchivo,
            string SloganPrincipal,
            string SloganSecundario);
    }
}
