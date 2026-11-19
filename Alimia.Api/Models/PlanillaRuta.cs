namespace Alimia.Api.Models;

/// <summary>
/// Planilla de ruta de un vendedor en un día: lo que llevó (lo que le quedó ayer y los cargues) y, al cerrar, lo que
/// devolvió, cambió, le quedó y vendió a clientes (ventas aparte). Lo demás es lo vendido, al precio de su lista; con
/// los domicilios y los descuentos da el total.
/// </summary>
public class PlanillaRuta : IDeEmpresa
{
    public int EmpresaId { get; set; }
    public int Id { get; set; }
    public DateOnly Fecha { get; set; }
    public int UsuarioVendedorId { get; set; }
    public int? ListaPrecioId { get; set; }
    public byte CarguesRegistrados { get; set; }
    public bool Cerrada { get; set; }
    /// <summary>Lo vendido en la planilla más los domicilios, menos los descuentos (al cerrar).</summary>
    public decimal Total { get; set; }
    public int CantidadDomicilios { get; set; }
    public decimal ValorDomicilio { get; set; }
    public decimal Descuentos { get; set; }
    public string? MotivoDescuentos { get; set; }
    public DateTime FechaCreacion { get; set; }
    public int UsuarioRegistroId { get; set; }
    public DateTime? FechaCierre { get; set; }
    public int? UsuarioCierreId { get; set; }

    public Usuario? Vendedor { get; set; }
    public ListaPrecio? ListaPrecio { get; set; }
    public List<PlanillaRutaReferencia> Lineas { get; set; } = new();
}

public class PlanillaRutaReferencia : IDeEmpresa
{
    public int EmpresaId { get; set; }
    public int PlanillaRutaId { get; set; }
    public int ReferenciaId { get; set; }
    public decimal Ayer { get; set; }
    public decimal Cargue1 { get; set; }
    public decimal Cargue2 { get; set; }
    public decimal Cargue3 { get; set; }
    public decimal Devoluciones { get; set; }
    public decimal Cambios { get; set; }
    public decimal Queda { get; set; }
    /// <summary>Lo que salió en ventas a clientes desde la ruta (al cerrar): se cobró en esas ventas.</summary>
    public decimal VendidoClientes { get; set; }
    /// <summary>Precio de la lista al cerrar.</summary>
    public decimal PrecioUnitario { get; set; }
    /// <summary>Costo promedio de lo que llevó (ayer y cargues).</summary>
    public decimal CostoUnitario { get; set; }

    public PlanillaRuta? PlanillaRuta { get; set; }
    public Referencia? Referencia { get; set; }
}
