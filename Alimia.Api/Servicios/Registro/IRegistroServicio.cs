namespace Alimia.Api.Servicios.Registro;

public interface IRegistroServicio
{
    Task<bool> PuedeComprarAsync(CancellationToken cancelacion);
    Task<InsumosRegistroDto> BuscarInsumosAsync(string? buscar, CancellationToken cancelacion);
    Task<MovimientoRegistradoDto> RegistrarEntradaAsync(RegistrarEntradaDto datos);
    Task<MovimientoRegistradoDto> RegistrarSalidaAsync(RegistrarSalidaDto datos);
    Task<ConteoRegistradoDto> RegistrarConteoAsync(RegistrarConteoDto datos);
}
