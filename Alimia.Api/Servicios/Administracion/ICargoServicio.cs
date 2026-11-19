namespace Alimia.Api.Servicios.Administracion;

public interface ICargoServicio
{
    /// <summary>Los cargos activos (menos el de Desarrollador), con cuántas personas activas lo tienen.</summary>
    Task<IReadOnlyList<CargoDto>> ListarAsync(CancellationToken cancelacion);
    Task<CargoDto> ObtenerAsync(int id, CancellationToken cancelacion);
    Task CrearAsync(CargoGuardarDto datos);
    Task ActualizarAsync(int id, CargoGuardarDto datos);
    Task DesactivarAsync(int id);
}
