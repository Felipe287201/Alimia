namespace Alimia.Api.Servicios.Ventas;

public interface IComisionServicio
{
    /// <summary>Lo vendido y la comisión de cada vendedor en la quincena. El vendedor solo se ve a sí mismo.</summary>
    Task<QuincenaDto> ObtenerQuincenaAsync(int anio, int mes, int numero, CancellationToken cancelacion);
    /// <summary>Un vendedor en una quincena, para pagarle.</summary>
    Task<ComisionQuincenaDto> ObtenerComisionAsync(int vendedorId, int anio, int mes, int numero, CancellationToken cancelacion);
    /// <summary>Quien vende (tiene la opción Ventas y no es administrador), activo: a quién se le da un vale.</summary>
    Task<IReadOnlyList<VendedorDto>> ListarVendedoresAsync(CancellationToken cancelacion);
    Task<FormaVendedorDto> ObtenerFormaAsync(int vendedorId, CancellationToken cancelacion);
    Task GuardarFormaAsync(int vendedorId, ComisionGuardarDto datos);
    /// <summary>Paga la quincena (si hay qué pagar, desde una caja) y guarda cómo se calculó. Devuelve lo pagado.</summary>
    Task<ComisionQuincenaDto> PagarAsync(PagarComisionDto datos);
}
