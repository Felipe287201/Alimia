namespace Alimia.Api.Servicios.Ventas;

public interface IPlanillaRutaServicio
{
    /// <summary>El administrador: él y los vendedores por debajo de su nivel; los demás, solo ellos mismos.</summary>
    Task<IReadOnlyList<VendedorDto>> ListarVendedoresAsync(CancellationToken cancelacion);
    /// <summary>Sin vendedor: la de quien consulta.</summary>
    Task<PlanillaDiaDto> ObtenerDiaAsync(DateOnly fecha, int? vendedorId, CancellationToken cancelacion);
    /// <summary>La planilla abierta, para cerrarla, con el valor por domicilio que se sugiere.</summary>
    Task<DatosCierreDto> ObtenerCierreAsync(int id, CancellationToken cancelacion);
    /// <summary>Lo que se puede cargar: cada referencia activa con el precio de la lista de la planilla y lo que hay en la planta.</summary>
    Task<PreciosVentaDto> ObtenerCargueAsync(int id, CancellationToken cancelacion);
    Task<int> AbrirAsync(AbrirPlanillaDto datos);
    /// <summary>Devuelve el número del cargue.</summary>
    Task<int> RegistrarCargueAsync(int id, CarguePlanillaDto datos);
    /// <summary>Devuelve el total de la planilla.</summary>
    Task<decimal> CerrarAsync(int id, CerrarPlanillaDto datos);
    Task ReabrirAsync(int id);
}
