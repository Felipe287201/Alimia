namespace Alimia.Api.Servicios.PuntoVenta;

/// <summary>La caja del Punto de venta: la base, lo que se lleva vendido y los cierres. Lo vendido nadie lo escribe.</summary>
public interface ICierreCajaServicio
{
    Task<CajaAbiertaDto> CajaAbiertaAsync(CancellationToken cancelacion);
    /// <summary>Registra (o corrige) la base de la caja abierta.</summary>
    Task RegistrarBaseAsync(decimal valor);
    /// <summary>Guarda la base y lo vendido hasta este momento; la caja vuelve a empezar desde aquí.</summary>
    Task<int> CerrarAsync();
    /// <summary>Los turnos que se cerraron ese día, en orden.</summary>
    Task<IReadOnlyList<TurnoCajaDto>> TurnosDelDiaAsync(DateOnly dia, CancellationToken cancelacion);
    Task<TiqueteCierreDto> TiqueteAsync(int id, CancellationToken cancelacion);
}
