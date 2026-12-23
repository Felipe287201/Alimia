namespace Alimia.Api.Servicios.PuntoVenta;

/// <summary>La caja del Punto de venta: la base, lo que se lleva vendido y los cierres. Lo vendido nadie lo escribe.</summary>
public interface ICierreCajaServicio
{
    Task<CajaAbiertaDto> CajaAbiertaAsync(CancellationToken cancelacion);
    /// <summary>Registra (o corrige) la base de la caja abierta y quién la tiene.</summary>
    Task RegistrarBaseAsync(BaseCajaDto datos);
    /// <summary>Guarda la base y lo vendido hasta este momento; la caja vuelve a empezar desde aquí. Pide que ya se sepa quién la tiene.</summary>
    Task<int> CerrarAsync();
    /// <summary>Cierra el turno de un día anterior que quedó sin cerrar, hasta el final de ese día. No toca la caja de hoy.</summary>
    Task<int> CerrarPendienteAsync(CerrarPendienteDto datos);
    /// <summary>Los turnos que se cerraron ese día, en orden.</summary>
    Task<IReadOnlyList<TurnoCajaDto>> TurnosDelDiaAsync(DateOnly dia, CancellationToken cancelacion);
    Task<TiqueteCierreDto> TiqueteAsync(int id, CancellationToken cancelacion);
}
