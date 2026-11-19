namespace Alimia.Api.Models.Vistas;

/// <summary>Página de Resultados: el estado de resultados y el inventario valorizado del mismo período.</summary>
public record ResultadosVista(EstadoResultadosDto Estado, InventarioValorizadoDto Inventario);
