namespace Alimia.Api.Models.Vistas;

/// <summary>La guía «Primeros pasos» que se abre desde la ayuda «?»: los pasos y cuántos obligatorios van hechos.</summary>
public record PrimerosPasosVista(IReadOnlyList<PasoInicioDto> Pasos)
{
    public int Hechos => Pasos.Count(p => p.Hecho && !p.Opcional);
    public int Obligatorios => Pasos.Count(p => !p.Opcional);
    public bool Terminada => Hechos == Obligatorios;
}
