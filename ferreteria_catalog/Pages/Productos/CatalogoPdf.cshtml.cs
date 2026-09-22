using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ferreteria_catalog.Pages.Productos
{
    [Authorize(Roles = "Admin,Colab")]
    public class CatalogoPdfModel : PageModel
    {
        public IReadOnlyList<SucursalCatalogoOption> Sucursales => User.IsInRole("Admin")
            ? [new("chulin", "Ferreteria Chulin"), new("cardoza", "Ferreteria Ruiz Cardoza")]
            : [new("chulin", "Ferreteria Chulin")];
    }

    public record SucursalCatalogoOption(string Id, string Nombre);
}
