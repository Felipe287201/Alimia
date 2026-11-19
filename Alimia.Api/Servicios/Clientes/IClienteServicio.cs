namespace Alimia.Api.Servicios.Clientes;

public interface IClienteServicio
{
    Task<IReadOnlyList<ClienteDto>> ListarAsync(CancellationToken cancelacion);
    Task<ClienteDto> ObtenerAsync(int id, CancellationToken cancelacion);
    Task<ClienteDto> CrearAsync(ClienteGuardarDto datos);
    Task<ClienteDto> ActualizarAsync(int id, ClienteGuardarDto datos);
    Task DesactivarAsync(int id);

    Task<IReadOnlyList<ListaPrecioDto>> ListarListasAsync(CancellationToken cancelacion);
    /// <summary>Sin id: una lista nueva (sin descuento ni precios especiales) con todas las referencias.</summary>
    Task<ListaPrecioDetalleDto> ObtenerListaAsync(int? id, CancellationToken cancelacion);
    Task<ListaPrecioDto> CrearListaAsync(ListaPrecioGuardarDto datos);
    Task<ListaPrecioDto> ActualizarListaAsync(int id, ListaPrecioGuardarDto datos);
    Task DesactivarListaAsync(int id);
}
