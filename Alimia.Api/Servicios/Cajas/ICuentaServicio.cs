namespace Alimia.Api.Servicios.Cajas;

public interface ICuentaServicio
{
    /// <summary>Ventas a crédito que aún se deben, por cliente y de la más antigua a la más reciente.</summary>
    Task<CuentasDto<CuentaCobrarDto>> ListarPorCobrarAsync(int pagina, CancellationToken cancelacion);
    Task<CuentaCobrarDto> ObtenerPorCobrarAsync(int ventaId, CancellationToken cancelacion);
    /// <summary>A dónde puede entrar un abono: las cajas que ve y todas las cuentas (el cliente puede transferir).</summary>
    Task<IReadOnlyList<CajaDto>> ListarCajasAbonoAsync(CancellationToken cancelacion);
    /// <summary>Devuelve lo que el cliente queda debiendo de esa venta.</summary>
    Task<decimal> AbonarAsync(int ventaId, PagoCuentaDto datos);

    /// <summary>Pedidos recibidos que aún se le deben al proveedor, por proveedor y del más antiguo al más reciente.</summary>
    Task<CuentasDto<CuentaPagarDto>> ListarPorPagarAsync(int pagina, CancellationToken cancelacion);
    Task<CuentaPagarDto> ObtenerPorPagarAsync(int pedidoId, CancellationToken cancelacion);
    /// <summary>Devuelve lo que se le queda debiendo al proveedor por ese pedido.</summary>
    Task<decimal> PagarAsync(int pedidoId, PagoCuentaDto datos);
}
