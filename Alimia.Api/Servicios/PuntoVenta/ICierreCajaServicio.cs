namespace Alimia.Api.Servicios.PuntoVenta;

/// <summary>La caja del Punto de venta: la base, lo que se lleva vendido y los cierres. Lo vendido nadie lo escribe.</summary>
public interface ICierreCajaServicio
{
    Task<CajaAbiertaDto> CajaAbiertaAsync(CancellationToken cancelacion);
    /// <summary>Registra (o corrige) la base de la caja abierta y quién la tiene.</summary>
    Task RegistrarBaseAsync(BaseCajaDto datos);
    /// <summary>Saca efectivo de la caja abierta, con quién y para qué. No puede pasar de lo que hay (base más efectivo vendido).</summary>
    Task RetirarAsync(RetirarCajaDto datos);
    /// <summary>Lo que se ha retirado de la caja abierta, con lo anulado.</summary>
    Task<IReadOnlyList<RetiroCajaDto>> RetirosAsync(CancellationToken cancelacion);
    /// <summary>Anula un retiro mal escrito de la caja abierta: la plata vuelve a contar. Queda quién y por qué.</summary>
    Task AnularRetiroAsync(int id, string motivo);
    /// <summary>Guarda la base y lo vendido hasta este momento; la caja vuelve a empezar desde aquí. Pide que ya se sepa quién la tiene.</summary>
    Task<int> CerrarAsync();
    /// <summary>Cierra el turno de un día anterior que quedó sin cerrar, hasta el final de ese día. No toca la caja de hoy.</summary>
    Task<int> CerrarPendienteAsync(CerrarPendienteDto datos);
    /// <summary>Los turnos que se cerraron ese día, en orden.</summary>
    Task<IReadOnlyList<TurnoCajaDto>> TurnosDelDiaAsync(DateOnly dia, CancellationToken cancelacion);
    Task<TiqueteCierreDto> TiqueteAsync(int id, CancellationToken cancelacion);
}
