namespace Alimia.Api.Models.Vistas;

/// <summary>Página de Producción: el plan de hoy y el producto terminado.</summary>
public record ProduccionVista(PlanVista Plan, IReadOnlyList<ProductoTerminadoDto> Terminado);

/// <summary>
/// El plan de un día. Decidir qué se produce (capacidad y lo planeado) es del administrador; el empleado lo ve,
/// registra lo que salió y cuenta.
/// </summary>
public record PlanVista(PlanDto Plan, bool PuedePlanear);
