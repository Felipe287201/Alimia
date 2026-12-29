namespace Alimia.Api.Servicios.PuntoVenta;

public interface IPuntoVentaServicio
{
    /// <param name="paraVender">Si es una sola prenda, exige que tenga precio de venta y existencias.</param>
    Task<BusquedaPrendaDto> BuscarAsync(string texto, bool paraVender, CancellationToken cancelacion);
    Task<VentaPuntoDto> VenderAsync(VenderDto datos);
    Task<VentaParaDevolverDto> ParaDevolverAsync(int ventaId, CancellationToken cancelacion);
    Task<DevolucionRegistradaDto> DevolverAsync(DevolverVentaDto datos);
    Task<PrendaCreadaDto> CrearPrendaAsync(PrendaNuevaDto datos);
    Task<PrendaExistenteDto?> BuscarExistenteAsync(string nombre, string? talla, string? color, CancellationToken cancelacion);
    /// <summary>Las prendas que ya existen, por nombre, color, talla o código (cada palabra debe coincidir). Sin texto, las primeras por nombre.</summary>
    Task<PrendasExistentesDto> BuscarExistentesAsync(string? texto, CancellationToken cancelacion);
    Task<IReadOnlyList<ColorPrendaDto>> ColoresAsync(int id, CancellationToken cancelacion);
    Task<ExistenciasPrendaDto> SumarUnidadesAsync(int id, SumarUnidadesDto datos);
    /// <summary>Prendas ingresadas: las nuevas, las que se sumaron a una que ya existía y las correcciones, la más reciente primero.</summary>
    Task<PrendasIngresadasDto> IngresadasAsync(DateOnly desde, DateOnly hasta, int pagina, CancellationToken cancelacion);
    Task<ExistenciasPrendaDto> QuitarUnidadesAsync(int id, QuitarUnidadesDto datos);
    Task<ExistenciasPrendaDto> CorregirExistenciasAsync(int id, CorregirExistenciasDto datos);
    Task<IReadOnlyList<string>> ListarCategoriasAsync(CancellationToken cancelacion);
    Task<TiqueteDto> TiqueteAsync(int ventaId, decimal? recibido, CancellationToken cancelacion);
    Task<ResumenPuntoDto> ResumenAsync(CancellationToken cancelacion);
    /// <summary>Resumen: quién vende más y qué se vende más entre dos fechas (incluidas).</summary>
    Task<VendidoPeriodoDto> VendidoEntreAsync(DateOnly desde, DateOnly hasta, CancellationToken cancelacion);
    Task<MetasVendedoresDto> MetasVendedoresAsync(DateOnly desde, DateOnly hasta, CancellationToken cancelacion);
    /// <summary>Ventas del día: cada prenda vendida ese día y quién la vendió, la más reciente primero.</summary>
    Task<PrendasDiaDto> PrendasDelDiaAsync(DateOnly dia, CancellationToken cancelacion);
    /// <summary>Ventas del día › Buscar por prenda: en qué fechas se vendió, por su código o parte de su nombre, agrupado por referencia. Sin fechas busca en todas.</summary>
    Task<SalidasPrendaDto> SalidasDePrendaAsync(string texto, DateOnly? desde, DateOnly? hasta, int pagina, CancellationToken cancelacion);
    Task<IReadOnlyList<MetaVentaDto>> ListarMetasAsync(CancellationToken cancelacion);
    Task GuardarMetasAsync(IReadOnlyList<MetaVentaDto> metas);
    Task<IReadOnlyList<CajaOpcionDto>> ListarCuentasAsync(CancellationToken cancelacion);
    /// <summary>Quita una venta registrada por error: las prendas vuelven al inventario y la plata sale de la caja.</summary>
    Task EliminarVentaAsync(int id, string motivo);
    Task<IReadOnlyList<OpcionVendedorDto>> ListarVendedoresAsync(CancellationToken cancelacion);
}
