using ferreteria_catalog.Models.CustomEntities;
using ferreteria_catalog.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ferreteria_catalog.Pages.Productos
{
    [Authorize(Roles = "Admin,Colab")]
    public class CatalogoPdfPreviewModel : PageModel
    {
        private readonly IProductoService _productoService;

        public CatalogoPdfPreviewModel(IProductoService productoService)
        {
            _productoService = productoService;
        }

        public IReadOnlyList<ProductoDTO> Productos { get; private set; } = [];
        public string TituloSucursal { get; private set; } = string.Empty;
        public string SucursalId { get; private set; } = string.Empty;
        public string LogoPrincipalSrc { get; private set; } = string.Empty;
        public string LogoSecundarioSrc { get; private set; } = string.Empty;
        public string ImagenReferenciaSrc { get; private set; } = string.Empty;
        public bool AutoPrint { get; private set; }
        public string Termino { get; private set; } = string.Empty;
        public bool SoloConExistencia { get; private set; } = true;
        public string SloganPrincipal { get; private set; } = string.Empty;
        public string SloganSecundario { get; private set; } = string.Empty;
        public bool EsChulin => SucursalId == "chulin";
        public bool EsCardoza => SucursalId == "cardoza";

        public async Task<IActionResult> OnGetAsync(string? sucursal, string? termino, bool soloConExistencia = true, bool autoPrint = false)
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

            var productos = await _productoService.ObtenerProductosCatalogoAsync(termino, soloConExistencia);

            Productos = productos.ToList();
            SucursalId = configuracion.Id;
            TituloSucursal = configuracion.Nombre;
            LogoPrincipalSrc = ConvertirImagenBase64(configuracion.LogoPrincipalArchivo);
            LogoSecundarioSrc = string.IsNullOrWhiteSpace(configuracion.LogoSecundarioArchivo)
                ? string.Empty
                : ConvertirImagenBase64(configuracion.LogoSecundarioArchivo);
            ImagenReferenciaSrc = string.IsNullOrWhiteSpace(configuracion.ImagenReferenciaArchivo)
                ? string.Empty
                : ConvertirImagenBase64(configuracion.ImagenReferenciaArchivo);
            AutoPrint = autoPrint;
            Termino = termino?.Trim() ?? string.Empty;
            SoloConExistencia = soloConExistencia;
            SloganPrincipal = configuracion.SloganPrincipal;
            SloganSecundario = configuracion.SloganSecundario;

            return Page();
        }

        private static SucursalCatalogoConfig? ObtenerSucursal(string? sucursal)
        {
            var sucursalId = sucursal?.Trim().ToLowerInvariant();

            return sucursalId switch
            {
                "chulin" => new SucursalCatalogoConfig(
                    "chulin",
                    "Ferreteria Chulin",
                    "Ferreteria chulin logo.jpg",
                    "Ferreteria chulin encabezado.jpg",
                    "Ferreteria chulin referencia.jpg",
                    "Herramientas manuales, inalambricas y electricas.",
                    "Accesorios para banos, cocinas y mucho mas."),
                "cardoza" => new SucursalCatalogoConfig(
                    "cardoza",
                    "Ferreteria Ruiz Cardoza",
                    "Ferreteria ruiz cardoza logo.jpg",
                    "Ferreteria ruiz cardoza pie de pagina.jpg",
                    "Ferreteria ruiz cardoza referencia.jpg",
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
            string? ImagenReferenciaArchivo,
            string SloganPrincipal,
            string SloganSecundario);
    }
}
