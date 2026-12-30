using ferreteria_catalog.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ferreteria_catalog.Pages.Productos;

[Authorize(Roles = "Admin,Colab")]
public class CatalogoPdfDescargaModel : PageModel
{
    private readonly CatalogoPdfJobs _trabajos;

    public CatalogoPdfDescargaModel(CatalogoPdfJobs trabajos)
    {
        _trabajos = trabajos;
    }

    public Guid TrabajoId { get; private set; }

    public IActionResult OnGet(string? sucursal, string? termino, int[]? marcas, bool soloConExistencia = true)
    {
        var id = sucursal?.Trim().ToLowerInvariant();
        if (id != "chulin" && id != "cardoza") return RedirectToPage("/Productos/CatalogoPdf");
        if (id == "cardoza" && !User.IsInRole("Admin")) return Forbid();

        TrabajoId = _trabajos.Iniciar(User.Identity!.Name!, id, termino, soloConExistencia, marcas ?? []);
        return Page();
    }

    public IActionResult OnGetEstado(Guid id)
    {
        var trabajo = _trabajos.Obtener(id, User.Identity!.Name!);
        return trabajo == null
            ? new JsonResult(new { estado = "interrumpido" })
            : new JsonResult(new { estado = trabajo.Estado, porcentaje = trabajo.Porcentaje, imagenesOmitidas = trabajo.ImagenesOmitidas });
    }

    public IActionResult OnGetArchivo(Guid id)
    {
        var trabajo = _trabajos.Obtener(id, User.Identity!.Name!);
        if (trabajo == null) return NotFound();
        if (trabajo.Estado != "listo" || trabajo.Ruta == null) return BadRequest();
        return PhysicalFile(trabajo.Ruta, "application/pdf", $"catalogo-{trabajo.Sucursal}.pdf");
    }
}
