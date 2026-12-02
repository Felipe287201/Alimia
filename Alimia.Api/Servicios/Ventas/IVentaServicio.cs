namespace Alimia.Api.Servicios.Ventas;

public interface IVentaServicio
{
    Task<IReadOnlyList<ClienteVentaDto>> ListarClientesAsync(CancellationToken cancelacion);
    /// <summary>Si quien vende tiene su planilla de ruta de hoy abierta (puede vender desde ahí).</summary>
    Task<bool> TieneRutaHoyAsync(CancellationToken cancelacion);
    /// <summary>Sin cliente: precio base. Desde la ruta: solo lo que lleva en su planilla de hoy, con lo que le queda.</summary>
    Task<PreciosVentaDto> ObtenerPreciosAsync(int? clienteId, bool desdeRuta, CancellationToken cancelacion);
    Task<VentaRegistradaDto> RegistrarAsync(RegistrarVentaDto datos);
    /// <summary>El vendedor ve las suyas; el administrador, todas.</summary>
    Task<VentasDiaDto> ListarDelDiaAsync(DateOnly fecha, int pagina, CancellationToken cancelacion);
    Task<VentaDetalleDto> ObtenerAsync(int id, CancellationToken cancelacion);
    /// <summary>Punto de venta (equipo compartido): el tiquete de cualquier venta, sea quien sea el vendedor.</summary>
    Task<VentaDetalleDto> ObtenerTiqueteAsync(int id, CancellationToken cancelacion);
    /// <summary>Las personas activas de la empresa, para escoger quién vendió en el Punto de venta.</summary>
    Task<IReadOnlyList<OpcionVendedorDto>> ListarVendedoresAsync(CancellationToken cancelacion);
    Task AnularAsync(int id, string motivo);
    /// <summary>El tiquete con lo que aún se puede devolver de cada prenda.</summary>
    Task<VentaParaDevolverDto> ParaDevolverAsync(int ventaId, CancellationToken cancelacion);
    /// <summary>Le devuelve la plata al cliente por donde pagó; las prendas vuelven al inventario y la venta baja.</summary>
    Task<DevolucionRegistradaDto> DevolverAsync(DevolverVentaDto datos);
    /// <summary>Cambio: lo devuelto se descuenta de la venta nueva; se guardan juntas o nada.</summary>
    Task<VentaRegistradaDto> CambiarAsync(DevolverVentaDto devolucion, RegistrarVentaDto nueva);
}
