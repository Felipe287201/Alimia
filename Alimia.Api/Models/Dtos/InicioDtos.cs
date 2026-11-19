namespace Alimia.Api.Models.Dtos;

/// <summary>Un paso de la guía «Primeros pasos»: qué hacer, dónde (Enlace) y si ya está hecho según los datos.</summary>
/// <param name="Opcional">No todas las empresas lo usan (vender en ruta, pagar comisión): no cuenta para terminar la guía.</param>
public record PasoInicioDto(string Titulo, string ComoHacerlo, string Enlace, bool Hecho, bool Opcional = false);
