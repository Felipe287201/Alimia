namespace Alimia.Api.Models;

/// <summary>Día: el fijo se gana cada día que vendió (o tuvo planilla). Quincena: un fijo por quincena.</summary>
public enum TipoFijoComision { Dia, Quincena }

/// <summary>
/// Sobre qué se saca el porcentaje. Vendido: ventas (contado y crédito) y planillas cerradas, sin anuladas.
/// Cobrado: ventas de contado, planillas cerradas y los abonos a sus ventas a crédito.
/// </summary>
public enum BaseComision { Vendido, Cobrado }

/// <summary>Cómo se le paga a un vendedor. Lo pone el administrador; sin esto, el vendedor no gana comisión.</summary>
public class ComisionVendedor : IDeEmpresa
{
    public int EmpresaId { get; set; }
    public int UsuarioVendedorId { get; set; }
    public TipoFijoComision TipoFijo { get; set; }
    public decimal ValorFijo { get; set; }
    public decimal Porcentaje { get; set; }
    public BaseComision BasePorcentaje { get; set; }
    public DateTime FechaModificacion { get; set; }

    /// <summary>Porcentajes desde cierta base de la quincena; Porcentaje vale desde $0.</summary>
    public List<ComisionTramo> Tramos { get; set; } = new();
}

/// <summary>Desde esa base en la quincena (lo vendido o lo cobrado), el vendedor gana ese porcentaje sobre toda la base.</summary>
public class ComisionTramo : IDeEmpresa
{
    public int EmpresaId { get; set; }
    public int UsuarioVendedorId { get; set; }
    public decimal Desde { get; set; }
    public decimal Porcentaje { get; set; }
}

/// <summary>Una quincena pagada: cómo se calculó y de qué caja salió. Esa quincena ya no recibe vales.</summary>
public class LiquidacionComision : IDeEmpresa
{
    public int EmpresaId { get; set; }
    public int Id { get; set; }
    public int UsuarioVendedorId { get; set; }
    public DateOnly Desde { get; set; }
    public DateOnly Hasta { get; set; }
    public int DiasTrabajados { get; set; }
    public decimal Venta { get; set; }
    public decimal Fijo { get; set; }
    public decimal Porcentaje { get; set; }
    public decimal ValorPorcentaje { get; set; }
    public decimal Vales { get; set; }
    public decimal Total { get; set; }
    public int? CajaId { get; set; }
    public DateTime FechaRegistro { get; set; }
    public int UsuarioRegistroId { get; set; }

    public Usuario? Vendedor { get; set; }
}
