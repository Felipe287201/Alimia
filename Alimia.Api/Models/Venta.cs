namespace Alimia.Api.Models;

/// <summary>Cómo se pagó. A crédito el cliente queda debiendo (solo con cliente).</summary>
public enum FormaPago { Efectivo, Transferencia, Tarjeta, Credito }

/// <summary>
/// Una venta a un cliente (o sin cliente, a precio base). Guarda lo que se cobró y lo que costaba cada unidad en ese
/// momento. Sale de la planta o, con PlanillaRutaId, de lo que lleva el vendedor en su planilla abierta. Anularla (el
/// administrador) devuelve el producto a donde salió; no se borra. Total es lo vigente: baja si el cliente devuelve.
/// </summary>
public class Venta : IDeEmpresa
{
    public int EmpresaId { get; set; }
    public int Id { get; set; }
    public int? ClienteId { get; set; }
    /// <summary>Si pagó con varias, la primera: cuánto fue con cada una está en sus movimientos de caja.</summary>
    public FormaPago FormaPago { get; set; }
    /// <summary>Lo que cuenta como vendido: lo que se llevó, menos el descuento (y, en un cambio, menos lo devuelto).</summary>
    public decimal Total { get; set; }
    /// <summary>Lo que se le rebajó al cliente sobre el valor de lo que se llevó (Punto de venta).</summary>
    public decimal Descuento { get; set; }
    public string? Observacion { get; set; }
    public DateTime FechaVenta { get; set; }
    public int UsuarioVendedorId { get; set; }
    public bool Anulada { get; set; }
    public DateTime? FechaAnulacion { get; set; }
    public int? UsuarioAnulacionId { get; set; }
    public string? MotivoAnulacion { get; set; }
    public int? PlanillaRutaId { get; set; }
    /// <summary>Venta nueva de un cambio: el tiquete del que el cliente devolvió prendas.</summary>
    public int? CambioDeVentaId { get; set; }
    /// <summary>Lo que valían las prendas devueltas en el cambio: se descontó de lo que pagó el cliente.</summary>
    public decimal SaldoCambio { get; set; }
    /// <summary>Identifica el cobro en el Punto de venta: si llega dos veces (se cayó la red), la venta se guarda una sola.</summary>
    public Guid? ClaveCobro { get; set; }

    public Cliente? Cliente { get; set; }
    public Usuario? Vendedor { get; set; }
    public PlanillaRuta? PlanillaRuta { get; set; }
    public List<VentaReferencia> Lineas { get; set; } = new();
    /// <summary>Insumos vendidos (solo desde la planta).</summary>
    public List<VentaProducto> Insumos { get; set; } = new();
}

/// <summary>
/// Un insumo vendido: a su precio de venta, con su costo promedio al venderlo. Lo vigente es Cantidad menos
/// CantidadDevuelta (lo que el cliente devolvió en el Punto de venta).
/// </summary>
public class VentaProducto : IDeEmpresa
{
    public int EmpresaId { get; set; }
    public int VentaId { get; set; }
    public int ProductoId { get; set; }
    public decimal Cantidad { get; set; }
    public decimal CantidadDevuelta { get; set; }
    public decimal CantidadVigente => Cantidad - CantidadDevuelta;
    public decimal PrecioUnitario { get; set; }
    public decimal CostoUnitario { get; set; }
    /// <summary>La sección que tenía la prenda al cobrarla (Meta de vendedores); vacía en los insumos.</summary>
    public SeccionPrenda? Seccion { get; set; }

    public Venta? Venta { get; set; }
    public Producto? Producto { get; set; }
}

public class VentaReferencia : IDeEmpresa
{
    public int EmpresaId { get; set; }
    public int VentaId { get; set; }
    public int ReferenciaId { get; set; }
    public decimal Cantidad { get; set; }
    public decimal PrecioUnitario { get; set; }
    public decimal CostoUnitario { get; set; }

    public Venta? Venta { get; set; }
    public Referencia? Referencia { get; set; }
}
