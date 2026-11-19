namespace Alimia.Api.Servicios.PuntoVenta;

public interface IPuntoVentaServicio
{
    /// <param name="paraVender">Si es una sola prenda, exige que tenga precio de venta y existencias.</param>
    Task<BusquedaPrendaDto> BuscarAsync(string texto, bool paraVender, CancellationToken cancelacion);
    Task<VentaPuntoDto> VenderAsync(VenderDto datos);
    Task<VentaParaDevolverDto> ParaDevolverAsync(string tiquete, CancellationToken cancelacion);
    Task<DevolucionRegistradaDto> DevolverAsync(DevolverVentaDto datos);
    Task<MovimientoRegistradoDto> DarEntradaAsync(EntradaPrendaDto datos);
    Task<PrendaCreadaDto> CrearPrendaAsync(PrendaNuevaDto datos);
    Task<IReadOnlyList<string>> ListarCategoriasAsync(CancellationToken cancelacion);
    Task<TiqueteDto> TiqueteAsync(int ventaId, decimal? recibido, CancellationToken cancelacion);
    Task<ResumenPuntoDto> ResumenAsync(CancellationToken cancelacion);
    Task<IReadOnlyList<CajaOpcionDto>> ListarCuentasAsync(CancellationToken cancelacion);
}
