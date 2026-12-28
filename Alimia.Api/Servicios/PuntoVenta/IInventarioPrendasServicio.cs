namespace Alimia.Api.Servicios.PuntoVenta;

public interface IInventarioPrendasServicio
{
    Task<InventarioPrendasDto> ListarAsync(InventarioFiltro filtro, CancellationToken cancelacion);
    Task<byte[]> DescargarAsync(InventarioFiltro filtro, CancellationToken cancelacion);
    Task EditarAsync(int id, EditarPrendaDto datos);
    Task EliminarAsync(IReadOnlyList<int> ids);
    Task<IReadOnlyList<OpcionCategoriaDto>> ListarCategoriasAsync(CancellationToken cancelacion);
    Task<IReadOnlyList<CategoriaPrendasDto>> ListarCategoriasConPrendasAsync(CancellationToken cancelacion);
    Task CrearCategoriaAsync(NombreCategoriaDto datos);
    Task RenombrarCategoriaAsync(int id, NombreCategoriaDto datos);
    Task DesactivarCategoriaAsync(int id);
    /// <summary>Etiquetas de una prenda, cuantas se pidan.</summary>
    Task<EtiquetasDto> EtiquetasAsync(int productoId, int cantidad);
    /// <summary>Etiquetas de todas las prendas con existencias: una por unidad o, con unaPorPrenda, una sola por prenda.</summary>
    Task<EtiquetasDto> EtiquetasDeExistenciasAsync(bool unaPorPrenda);
    /// <summary>Etiquetas de las prendas marcadas: una por unidad o, con unaPorPrenda, una sola por prenda.</summary>
    Task<EtiquetasDto> EtiquetasDeMarcadasAsync(IReadOnlyList<int> ids, bool unaPorPrenda);
    Task<IReadOnlyList<string>> ListarTallasAsync(CancellationToken cancelacion);
    Task<IReadOnlyList<ColorTiendaDto>> ListarColoresAsync(CancellationToken cancelacion);
    Task CrearColorAsync(ColorGuardarDto datos);
    Task EditarColorAsync(int id, ColorGuardarDto datos);
    Task EliminarColorAsync(int id);
}
