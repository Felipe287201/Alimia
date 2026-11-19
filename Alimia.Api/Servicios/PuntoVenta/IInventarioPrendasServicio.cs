namespace Alimia.Api.Servicios.PuntoVenta;

public interface IInventarioPrendasServicio
{
    Task<InventarioPrendasDto> ListarAsync(InventarioFiltro filtro, CancellationToken cancelacion);
    Task<byte[]> DescargarAsync(InventarioFiltro filtro, CancellationToken cancelacion);
    Task EditarAsync(int id, EditarPrendaDto datos);
    Task<IReadOnlyList<OpcionCategoriaDto>> ListarCategoriasAsync(CancellationToken cancelacion);
    Task<IReadOnlyList<CategoriaPrendasDto>> ListarCategoriasConPrendasAsync(CancellationToken cancelacion);
    Task CrearCategoriaAsync(NombreCategoriaDto datos);
    Task RenombrarCategoriaAsync(int id, NombreCategoriaDto datos);
    Task DesactivarCategoriaAsync(int id);
    /// <summary>Etiquetas de una prenda, cuantas se pidan.</summary>
    Task<EtiquetasDto> EtiquetasAsync(int productoId, int cantidad);
    /// <summary>Etiquetas de varias prendas (o de todas con existencias si no se dicen cuáles): una por unidad.</summary>
    Task<EtiquetasDto> EtiquetasDeExistenciasAsync(IReadOnlyList<int> ids);
}
