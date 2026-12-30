using ferreteria_catalog.Comunication;
using ferreteria_catalog.Models;
using ferreteria_catalog.Models.CustomEntities;

namespace ferreteria_catalog.Repositories
{
    public interface IProductoRepository
    {
        Task<IEnumerable<ProductoDTO>> BuscarProductosPorNombreAsync(string nombre);
        Task<IEnumerable<ProductoDTO>> BuscarProductosPorCodigoAsync(string codigo);
        Task<IEnumerable<ProductoDTO>> BuscarProductosPorTerminoAsync(string termino);
        Task<IEnumerable<ProductoDTO>> ObtenerProductosCatalogoAsync(string? termino, bool soloConExistencia, int[] marcas);
        Task<IEnumerable<ProductoDTO>> GetAllProductosAsync();
        Task AddStockAsync(int id, int cantidad);
        Task<Response<IEnumerable<ProductoDTO>>> ObtenerProductosPaginadosAsync(int pagina, int cantidadPorPagina);
        Task<int> ObtenerTotalProductosAsync();
        Task<int> ObtenerTotalProductosPorTerminoAsync(string termino);
        Task<Response<IEnumerable<ProductoDTO>>> BuscarProductosPorTerminoYPaginacionAsync(string termino, int pagina, int cantidadPorPagina);
        Task<IReadOnlyList<Marca>> ObtenerMarcasConProductosAsync();
        Task<Response<IEnumerable<ProductoDTO>>> FiltrarProductosAsync(string? termino, int[] marcas, string existencia, int pagina, int cantidadPorPagina);
        Task<ProductoDTO> GetProductoByIdAsync(int id);
        Task ActualizarProductoAsync(Producto producto);
        Task ProcesarImagenes(List<string> imagenesNombre);
    }
}
