namespace Alimia.Api.Servicios.Empresas;

public interface IEmpresaServicio
{
    Task<IReadOnlyList<EmpresaDto>> ListarAsync(CancellationToken cancelacion);
    Task<EmpresaCreadaDto> CrearAsync(CrearEmpresaDto datos);
    Task CambiarActivaAsync(int id, CambiarActivoDto datos);
    Task<MembresiaRenovadaDto> RenovarAsync(int id);
    Task EliminarAsync(int id);
    Task EntrarAsync(int id);
    Task SalirAsync();
    Task<EmpresaEdicionDto> ObtenerAsync(int id, CancellationToken cancelacion);
    Task EditarAsync(int id, DatosEmpresaDto datos);
}
