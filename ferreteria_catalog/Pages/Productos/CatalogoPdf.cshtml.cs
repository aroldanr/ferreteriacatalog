using ferreteria_catalog.Models;
using ferreteria_catalog.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ferreteria_catalog.Pages.Productos
{
    [Authorize(Roles = "Admin,Colab")]
    public class CatalogoPdfModel : PageModel
    {
        private readonly IProductoService _productoService;

        public CatalogoPdfModel(IProductoService productoService)
        {
            _productoService = productoService;
        }

        public IReadOnlyList<Marca> Marcas { get; private set; } = [];

        public IReadOnlyList<SucursalCatalogoOption> Sucursales => User.IsInRole("Admin")
            ? [new("chulin", "Ferreteria Chulin"), new("cardoza", "Ferreteria Ruiz Cardoza")]
            : [new("chulin", "Ferreteria Chulin")];

        public async Task OnGetAsync()
        {
            Marcas = await _productoService.ObtenerMarcasConProductosAsync();
        }
    }

    public record SucursalCatalogoOption(string Id, string Nombre);
}
