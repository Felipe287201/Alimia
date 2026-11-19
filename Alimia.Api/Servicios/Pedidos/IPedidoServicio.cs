namespace Alimia.Api.Servicios.Pedidos;

public interface IPedidoServicio
{
    Task<IReadOnlyList<PedidoDto>> ListarAsync(string? estado, CancellationToken cancelacion);
    Task<IReadOnlyList<ProveedorDeProductoDto>> ListarProveedoresAsync(int productoId, CancellationToken cancelacion);
    Task<PedidoDto> CrearAsync(CrearPedidoDto datos);
    /// <param name="fechaVencimiento">Vencimiento de lo que llegó, si se sabe.</param>
    /// <summary>Con valor: el que llegó en la factura reemplaza al pactado (y con él se calcula el costo).</summary>
    Task<PedidoDto> ConfirmarLlegadaAsync(int id, DateOnly? fechaVencimiento = null, decimal? valorTotal = null);
}
