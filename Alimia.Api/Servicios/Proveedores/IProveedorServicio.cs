namespace Alimia.Api.Servicios.Proveedores;

public interface IProveedorServicio
{
    Task<IReadOnlyList<ProveedorDto>> ListarAsync(CancellationToken cancelacion);
    Task<ProveedorDto> ObtenerAsync(int id, CancellationToken cancelacion);
    Task<ProveedorDto> CrearAsync(ProveedorGuardarDto datos);
    Task<ProveedorDto> ActualizarAsync(int id, ProveedorGuardarDto datos);
    Task DesactivarAsync(int id);
}
