namespace Alimia.Api.Servicios.Cajas;

public interface ICajaServicio
{
    /// <summary>Las cajas que esta persona ve (las suyas; el administrador, todas), con su saldo.</summary>
    Task<IReadOnlyList<CajaDto>> ListarCajasAsync(CancellationToken cancelacion);
    Task<CajaDto> ObtenerCajaAsync(int id, CancellationToken cancelacion);
    /// <summary>Todas las cajas activas: a dónde se puede transferir.</summary>
    Task<IReadOnlyList<CajaOpcionDto>> ListarDestinosAsync(CancellationToken cancelacion);
    Task<IReadOnlyList<ResponsableDto>> ListarResponsablesAsync(CancellationToken cancelacion);
    Task CrearCajaAsync(CajaGuardarDto datos);
    Task ActualizarCajaAsync(int id, CajaGuardarDto datos);
    Task DesactivarCajaAsync(int id);

    Task<IReadOnlyList<CategoriaCajaDto>> ListarCategoriasAsync(CancellationToken cancelacion);
    Task<CategoriaCajaDto> ObtenerCategoriaAsync(int id, CancellationToken cancelacion);
    Task CrearCategoriaAsync(CategoriaCajaGuardarDto datos);
    Task ActualizarCategoriaAsync(int id, CategoriaCajaGuardarDto datos);
    Task DesactivarCategoriaAsync(int id);

    /// <summary>Los movimientos de un día en las cajas que ve (o en una sola).</summary>
    Task<MovimientosDiaDto> ListarMovimientosAsync(DateOnly fecha, int? cajaId, int pagina, CancellationToken cancelacion);
    Task RegistrarMovimientoAsync(MovimientoManualDto datos);
    Task TransferirAsync(TransferenciaCajaDto datos);
    Task<CuadreResultadoDto> CuadrarAsync(int cajaId, CuadreCajaDto datos);
    /// <summary>Adelanto a un vendedor: sale de una caja y se descuenta de su quincena (si aún no se pagó).</summary>
    Task DarValeAsync(ValeDto datos);
}
