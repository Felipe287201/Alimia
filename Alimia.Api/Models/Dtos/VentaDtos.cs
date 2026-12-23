using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Alimia.Api.Models.Dtos;

/// <summary>
/// Lo que se puede vender a un cliente: cada referencia activa con su precio (según su lista) y lo que hay, y los insumos
/// que tienen precio de venta (solo desde la planta; vacío en la ruta y en los cargues).
/// </summary>
public record PreciosVentaDto(int? ClienteId, string ListaPrecio, IReadOnlyList<PrecioVentaDto> Referencias,
    IReadOnlyList<InsumoVentaDto> Insumos);

/// <summary>Un insumo que se vende: a su precio de venta (las listas no le aplican), por unidad de medida.</summary>
public record InsumoVentaDto(int ProductoId, string Codigo, string Nombre, string Unidad, decimal Precio, decimal Existencias);

public record PrecioVentaDto(int ReferenciaId, string Codigo, string Nombre, decimal Precio, decimal Existencias);

/// <summary>Cliente para elegir al vender.</summary>
public record ClienteVentaDto(int Id, string Nombre);

/// <summary>Persona para escoger quién vendió (Punto de venta).</summary>
public record OpcionVendedorDto(int Id, string Nombre);

public class RegistrarVentaDto
{
    /// <summary>Vacío: venta sin cliente, a precio base (no se puede a crédito).</summary>
    public int? ClienteId { get; set; }

    [EnumDataType(typeof(FormaPago), ErrorMessage = "Elige cómo pagó.")]
    public FormaPago FormaPago { get; set; }

    /// <summary>Transferencia o tarjeta: a qué cuenta llegó la plata (vacío si no hay cuentas creadas).</summary>
    public int? CuentaId { get; set; }

    /// <summary>Si pagó con varias formas (solo Punto de venta): cuánto con cada una. Vacío: todo con FormaPago.</summary>
    [JsonIgnore]
    public IReadOnlyList<PagoVentaDto> Pagos { get; set; } = [];

    [StringLength(250, ErrorMessage = "La observación admite hasta 250 caracteres.")]
    public string? Observacion { get; set; }

    /// <summary>Sale de lo que lleva el vendedor en su planilla de hoy (abierta), no de la planta.</summary>
    public bool DesdeRuta { get; set; }

    /// <summary>Referencias vendidas (puede ir vacía si se venden insumos).</summary>
    public List<LineaVentaDto> Lineas { get; set; } = [];

    /// <summary>Insumos vendidos (solo desde la planta).</summary>
    public List<LineaInsumoVentaDto> Insumos { get; set; } = [];

    /// <summary>Quién vendió (Punto de venta, equipo compartido); vacío: quien tiene la sesión.</summary>
    public int? VendedorId { get; set; }

    /// <summary>Identifica el cobro (solo lo pone el Punto de venta): repetirlo devuelve la misma venta.</summary>
    [JsonIgnore]
    public Guid? ClaveCobro { get; set; }

    /// <summary>Lo que se le rebaja al cliente (Punto de venta); no puede pasar del valor de lo que se lleva.</summary>
    [Range(typeof(decimal), "0", "9999999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "El descuento no puede ser negativo.")]
    public decimal Descuento { get; set; }
}

/// <summary>Una parte de lo que pagó el cliente.</summary>
public class PagoVentaDto
{
    [EnumDataType(typeof(FormaPago), ErrorMessage = "Elige cómo pagó.")]
    public FormaPago FormaPago { get; set; }

    [Range(typeof(decimal), "1", "9999999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "Escribe cuánto pagó con cada forma de pago.")]
    public decimal Valor { get; set; }

    /// <summary>Transferencia o tarjeta: a qué cuenta llegó.</summary>
    public int? CuentaId { get; set; }
}

/// <summary>Cuánto se pagó (o se devolvió) con una forma de pago.</summary>
public record PagoDto(FormaPago FormaPago, decimal Valor);

public class LineaInsumoVentaDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Elige el insumo.")]
    public int ProductoId { get; set; }

    [Range(typeof(decimal), "0.01", "9999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "La cantidad debe ser mayor que cero.")]
    public decimal Cantidad { get; set; }

    /// <summary>A cuánto se cobra cada una (Punto de venta, si se cobra más); vacío: su precio de venta. Nunca menos (para eso está el descuento).</summary>
    [Range(typeof(decimal), "1", "9999999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "El precio debe ser mayor que cero.")]
    public decimal? Precio { get; set; }
}

public class LineaVentaDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Elige la referencia.")]
    public int ReferenciaId { get; set; }

    // Límites con formato invariante: en es-CO el separador decimal es la coma.
    [Range(typeof(decimal), "0.01", "9999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "La cantidad debe ser mayor que cero.")]
    public decimal Cantidad { get; set; }
}

public record VentaRegistradaDto(int Id, string Cliente, decimal Total, FormaPago FormaPago);

/// <summary>Venta en la lista del día.</summary>
public record VentaDto(int Id, DateTime FechaVenta, string Cliente, string Vendedor, IReadOnlyList<PagoDto> Pagos, decimal Total, bool Anulada);

/// <summary>
/// Una venta con lo que se vendió y, si se anuló, quién, cuándo y por qué. RutaDel: si salió de una planilla de ruta,
/// su día. CambioDeVentaId y SaldoCambio: si es un cambio, de qué tiquete y cuánto valía lo devuelto; su Total es solo la
/// diferencia que pagó el cliente (lo que cuenta como vendido). Descuento: lo que se le rebajó (Total ya lo trae restado).
/// Pagos: con qué se pagó, sin lo devuelto (siempre trae al menos uno).
/// </summary>
public record VentaDetalleDto(
    int Id, DateTime FechaVenta, string Cliente, string Vendedor, IReadOnlyList<PagoDto> Pagos, decimal Total,
    string? Observacion, IReadOnlyList<LineaVentaDetalleDto> Lineas,
    bool Anulada, DateTime? FechaAnulacion, string? AnuladaPor, string? MotivoAnulacion, DateOnly? RutaDel,
    int? CambioDeVentaId, decimal SaldoCambio, decimal Descuento)
{
    /// <summary>Lo que vale lo que se llevó, con el descuento (en un cambio, antes de descontar lo devuelto).</summary>
    public decimal ValorPrendas => Total + SaldoCambio;

    /// <summary>Lo que vale lo que se llevó, a precio de lista (antes del descuento).</summary>
    public decimal Subtotal => ValorPrendas + Descuento;
}

/// <summary>Cantidad: lo vigente (sin lo devuelto). Devuelta: lo que el cliente devolvió de esa línea.</summary>
public record LineaVentaDetalleDto(string Codigo, string Nombre, decimal Cantidad, decimal PrecioUnitario, decimal Devuelta = 0)
{
    public decimal Valor => Cantidad * PrecioUnitario;
}

/// <summary>Prendas que el cliente devuelve de un tiquete. Las demás líneas de la venta no cambian.</summary>
public class DevolverVentaDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Busca el tiquete de la venta.")]
    public int VentaId { get; set; }

    [MinLength(1, ErrorMessage = "Escribe cuántas devuelve de al menos una prenda.")]
    public List<LineaInsumoVentaDto> Lineas { get; set; } = [];
}

/// <summary>Un tiquete para devolver: cada prenda con lo vendido, lo ya devuelto y su precio.</summary>
public record VentaParaDevolverDto(int Id, DateTime FechaVenta, IReadOnlyList<PagoDto> Pagos, IReadOnlyList<LineaParaDevolverDto> Lineas);

public record LineaParaDevolverDto(int ProductoId, string Codigo, string Nombre, decimal Vendidas, decimal Devueltas, decimal PrecioUnitario)
{
    public decimal Quedan => Vendidas - Devueltas;
}

/// <summary>Lo que se le devolvió al cliente y por dónde (como pagó).</summary>
public record DevolucionRegistradaDto(decimal Valor, IReadOnlyList<PagoDto> Pagos);

public class AnularVentaDto
{
    [Required(ErrorMessage = "Escribe por qué se anula."), StringLength(250, ErrorMessage = "El motivo admite hasta 250 caracteres.")]
    public string Motivo { get; set; } = string.Empty;
}

/// <summary>Las ventas de un día (una página) y lo vendido ese día, sin las anuladas.</summary>
public record VentasDiaDto(DateOnly Fecha, PaginaResultado<VentaDto> Ventas, decimal Total);

/// <summary>
/// Quincena (del 1 al 15 o del 16 al fin de mes): lo vendido y la comisión de cada vendedor. Terminada: ya llegó su
/// último día y se puede pagar.
/// </summary>
public record QuincenaDto(DateOnly Desde, DateOnly Hasta, bool Terminada, IReadOnlyList<ComisionQuincenaDto> Vendedores)
{
    public decimal Vendido => Vendedores.Sum(v => v.Vendido);
    public decimal APagar => Vendedores.Sum(v => Math.Max(0, v.Total));
}

/// <summary>
/// Cómo se le paga a un vendedor: fijo (por día o por quincena) y porcentaje (sobre lo vendido o lo cobrado). El
/// porcentaje vale desde $0; los tramos dan otro porcentaje desde cierta base de la quincena.
/// </summary>
public record FormaComisionDto(TipoFijoComision TipoFijo, decimal ValorFijo, decimal Porcentaje, BaseComision Base,
    IReadOnlyList<TramoComisionDto> Tramos);

/// <summary>Desde esa base en la quincena, ese porcentaje (sobre toda la base).</summary>
public class TramoComisionDto
{
    [Range(typeof(decimal), "1", "999999999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "Cada tramo empieza desde un valor mayor que cero.")]
    public decimal Desde { get; set; }

    [Range(typeof(decimal), "0", "100", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "El porcentaje de cada tramo va de 0 a 100.")]
    public decimal Porcentaje { get; set; }
}

/// <summary>
/// Un vendedor en la quincena: lo vendido (ventas de contado, a crédito y planillas cerradas, sin anuladas), los días
/// que vendió, la base del porcentaje, el porcentaje que le toca (según el tramo) y su comisión: fijo + porcentaje −
/// vales. Pagada: los valores son los guardados.
/// </summary>
public record ComisionQuincenaDto(
    int VendedorId, string Vendedor, int Ventas, decimal Contado, decimal Credito, decimal Planillas, int Dias,
    FormaComisionDto? Forma, decimal Base, decimal Porcentaje, decimal Fijo, decimal ValorPorcentaje, decimal Vales,
    DateTime? Pagada)
{
    public decimal Vendido => Contado + Credito + Planillas;
    /// <summary>Lo que se le paga; negativo: los vales pasaron de lo que ganó.</summary>
    public decimal Total => Fijo + ValorPorcentaje - Vales;
}

public class ComisionGuardarDto
{
    [EnumDataType(typeof(TipoFijoComision), ErrorMessage = "Elige si el fijo es por día o por quincena.")]
    public TipoFijoComision TipoFijo { get; set; }

    [Range(typeof(decimal), "0", "999999999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "El fijo no puede ser negativo.")]
    public decimal ValorFijo { get; set; }

    [Range(typeof(decimal), "0", "100", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "El porcentaje va de 0 a 100.")]
    public decimal Porcentaje { get; set; }

    [EnumDataType(typeof(BaseComision), ErrorMessage = "Elige sobre qué se saca el porcentaje.")]
    public BaseComision BasePorcentaje { get; set; }

    /// <summary>Otros porcentajes desde cierta base de la quincena (vacío: siempre el porcentaje de arriba).</summary>
    public List<TramoComisionDto> Tramos { get; set; } = [];
}

public class PagarComisionDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Elige el vendedor.")]
    public int VendedorId { get; set; }

    [Range(2000, 9999, ErrorMessage = "Elige el año.")]
    public int Anio { get; set; }

    [Range(1, 12, ErrorMessage = "Elige el mes.")]
    public int Mes { get; set; }

    [Range(1, 2, ErrorMessage = "Elige la quincena.")]
    public int Numero { get; set; }

    /// <summary>De dónde sale la plata (no hace falta si no hay qué pagar).</summary>
    public int? CajaId { get; set; }
}

/// <summary>Un vendedor y su forma de pago (vacía si aún no se le ha puesto).</summary>
public record FormaVendedorDto(int VendedorId, string Vendedor, FormaComisionDto? Forma);
