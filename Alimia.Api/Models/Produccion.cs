namespace Alimia.Api.Models;

/// <summary>Plan de producción de un día: cuánto producir de cada referencia frente a la capacidad del día.</summary>
public class PlanProduccion : IDeEmpresa
{
    public int EmpresaId { get; set; }
    public int Id { get; set; }
    public DateOnly Fecha { get; set; }
    /// <summary>Unidades que se pueden producir ese día.</summary>
    public decimal Capacidad { get; set; }
    public int UsuarioRegistroId { get; set; }
    public DateTime FechaCreacion { get; set; }
    public DateTime? FechaModificacion { get; set; }

    public List<PlanProduccionReferencia> Referencias { get; set; } = new();
}

/// <summary>Una referencia del plan: lo planeado y, cuando se registra, lo que salió y lo que costó cada unidad.</summary>
public class PlanProduccionReferencia : IDeEmpresa
{
    public int EmpresaId { get; set; }
    public int PlanProduccionId { get; set; }
    public int ReferenciaId { get; set; }
    public decimal CantidadPlaneada { get; set; }
    public decimal? CantidadProducida { get; set; }
    public decimal? CostoUnitario { get; set; }
    public DateTime? FechaProduccion { get; set; }
    public int? UsuarioProduccionId { get; set; }

    public PlanProduccion? PlanProduccion { get; set; }
    public Referencia? Referencia { get; set; }
}

/// <summary>Por qué entra o sale producto terminado. Deben coincidir con CK_MovimientosReferencias_Motivo.</summary>
/// <summary>
/// Entrada: Produccion, Ajuste, Anulacion (vuelve una venta anulada) o Devolucion (vuelve de la ruta).
/// Salida: Ajuste, Venta o Cargue (sale a la ruta).
/// </summary>
public enum MotivoMovimientoReferencia { Produccion, Ajuste, Venta, Anulacion, Cargue, Devolucion }

/// <summary>Historial del producto terminado: lo producido, lo vendido, lo que sale y vuelve de la ruta y los ajustes por conteo.</summary>
public class MovimientoReferencia : IDeEmpresa
{
    public int EmpresaId { get; set; }
    public int Id { get; set; }
    public int ReferenciaId { get; set; }
    public TipoMovimiento Tipo { get; set; }
    public MotivoMovimientoReferencia Motivo { get; set; }
    public decimal Cantidad { get; set; }
    public decimal CostoUnitario { get; set; }
    public DateTime FechaMovimiento { get; set; }
    public int? PlanProduccionId { get; set; }
    public int? VentaId { get; set; }
    public int? PlanillaRutaId { get; set; }
    public int UsuarioRegistroId { get; set; }

    public Referencia? Referencia { get; set; }
    public Venta? Venta { get; set; }
}
