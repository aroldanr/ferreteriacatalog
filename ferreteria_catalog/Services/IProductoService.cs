using ferreteria_catalog.Comunication;
using ferreteria_catalog.Models;
using ferreteria_catalog.Models.CustomEntities;

namespace ferreteria_catalog.Services
{
    public interface IProductoService
    {
        Task<IEnumerable<ProductoDTO>> ObtenerTodosProductosAsync();
        Task AgregarStockAsync(int id, int cantidad);
        Task<IEnumerable<ProductoDTO>> BuscarProductosPorNombreAsync(string nombre);
        Task<IEnumerable<ProductoDTO>> BuscarProductosPorTerminoAsync(string termino);
        Task<IEnumerable<ProductoDTO>> BuscarProductosPorCodigoAsync(string codigo);
        Task<IEnumerable<ProductoDTO>> ObtenerProductosCatalogoAsync(string? termino, bool soloConExistencia, int[] marcas);
        Task<Response<IEnumerable<ProductoDTO>>> ObtenerProductosPaginadosAsync(int pagina, int cantidadPorPagina);
        Task<int> ObtenerTotalProductosAsync();
        Task<int> ObtenerTotalProductosPorTerminoAsync(string termino);
        Task<Response<IEnumerable<ProductoDTO>>> BuscarProductosPorTerminoYPaginacionAsync(string termino, int pagina, int cantidadPorPagina);
        Task<IReadOnlyList<Marca>> ObtenerMarcasConProductosAsync();
        Task<Response<IEnumerable<ProductoDTO>>> FiltrarProductosAsync(string? termino, int[] marcas, string existencia, int pagina, int cantidadPorPagina);
        Task<ProductoDTO> ObtenerProductoPorIdAsync(int id);
        Task ActualizarProductoAsync(ProductoDTO productoDto);
        Task ProcesarImagenes(List<string> imagenesNombre);

    }
}
