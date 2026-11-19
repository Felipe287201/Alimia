namespace Alimia.Api.Servicios.Administracion;

public interface ISedeServicio
{
    /// <summary>Las sedes activas con sus áreas y, al final, las áreas sin sede (si hay).</summary>
    Task<IReadOnlyList<SedeConAreasDto>> ListarAsync(CancellationToken cancelacion);
    Task<IReadOnlyList<SedeDto>> ListarSedesAsync(CancellationToken cancelacion);
    Task<SedeDto> ObtenerSedeAsync(int id, CancellationToken cancelacion);
    Task<AreaSedeDto> ObtenerAreaAsync(int id, CancellationToken cancelacion);
    Task CrearSedeAsync(SedeGuardarDto datos);
    Task ActualizarSedeAsync(int id, SedeGuardarDto datos);
    Task DesactivarSedeAsync(int id);
    Task CrearAreaAsync(AreaGuardarDto datos);
    Task ActualizarAreaAsync(int id, AreaGuardarDto datos);
    Task DesactivarAreaAsync(int id);
}
