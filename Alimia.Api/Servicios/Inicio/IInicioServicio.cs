namespace Alimia.Api.Servicios.Inicio;

public interface IInicioServicio
{
    /// <summary>La guía «Primeros pasos» en el orden en que se registra todo, cada paso marcado según lo que ya hay.</summary>
    Task<IReadOnlyList<PasoInicioDto>> PrimerosPasosAsync(CancellationToken cancelacion = default);
}
