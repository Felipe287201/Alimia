using Alimia.Api.Seguridad;

namespace Alimia.Api.Servicios.Productos;

public interface IProductoServicio
{
    Task<PaginaResultado<ProductoDto>> ListarAsync(ProductoFiltro filtro, CancellationToken cancelacion);
    Task<decimal> ValorAsync(ProductoFiltro filtro, CancellationToken cancelacion);
    Task<ProductoDto> ObtenerAsync(int id, CancellationToken cancelacion);
    Task<CatalogosInsumoDto> ObtenerCatalogosAsync(CancellationToken cancelacion);
    Task<IReadOnlyList<PresentacionProveedorDto>> ListarPresentacionesAsync(int productoId, CancellationToken cancelacion);
    Task<AlertasInventarioDto> ObtenerAlertasAsync(CancellationToken cancelacion);
    Task<ProductoDto> CrearAsync(ProductoCrearDto datos);
    Task<ProductoDto> ActualizarAsync(int id, ProductoGuardarDto datos);
    Task DesactivarAsync(int id);
    Task<ImagenesSubidas.Imagen> ObtenerImagenAsync(int id, CancellationToken cancelacion);
    Task<ProductoDto> GuardarImagenAsync(int id, IFormFile archivo);
    Task<ProductoDto> QuitarImagenAsync(int id);
}
