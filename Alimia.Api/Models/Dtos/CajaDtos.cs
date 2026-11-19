using System.ComponentModel.DataAnnotations;

namespace Alimia.Api.Models.Dtos;

/// <summary>Una caja con su saldo (la suma de sus movimientos) y cuándo se contó por última vez.</summary>
public record CajaDto(
    int Id, string Nombre, TipoCaja Tipo, int? ResponsableId, string? Responsable, bool Principal, decimal Saldo,
    DateTime? UltimoCuadre);

/// <summary>Caja para elegir en una lista (a dónde transferir, a qué cuenta llegó una transferencia).</summary>
public record CajaOpcionDto(int Id, string Nombre);

/// <summary>Persona que puede tener una caja a su cargo.</summary>
public record ResponsableDto(int Id, string Nombre);

public class CajaGuardarDto
{
    [Required(ErrorMessage = "Escribe el nombre."), StringLength(80, ErrorMessage = "El nombre admite hasta 80 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    [EnumDataType(typeof(TipoCaja), ErrorMessage = "Elige si es efectivo o cuenta.")]
    public TipoCaja Tipo { get; set; }

    /// <summary>Vacío: solo la maneja el administrador.</summary>
    public int? UsuarioResponsableId { get; set; }

    public bool Principal { get; set; }

    /// <summary>Solo al crearla: la plata que ya tiene.</summary>
    [Range(typeof(decimal), "0", "999999999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "El saldo inicial no puede ser negativo.")]
    public decimal SaldoInicial { get; set; }
}

public record CategoriaCajaDto(int Id, string Nombre, AreaCaja Area, ClasificacionCaja Clasificacion);

public class CategoriaCajaGuardarDto
{
    [Required(ErrorMessage = "Escribe el nombre."), StringLength(80, ErrorMessage = "El nombre admite hasta 80 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    [EnumDataType(typeof(AreaCaja), ErrorMessage = "Elige el área.")]
    public AreaCaja Area { get; set; }

    [EnumDataType(typeof(ClasificacionCaja), ErrorMessage = "Elige si es costo, gasto o ingreso.")]
    public ClasificacionCaja Clasificacion { get; set; }
}

/// <summary>Un ingreso o egreso que escribe la persona, con su categoría.</summary>
public class MovimientoManualDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Elige la caja.")]
    public int CajaId { get; set; }

    [EnumDataType(typeof(TipoMovimientoCaja), ErrorMessage = "Elige si entra o sale plata.")]
    public TipoMovimientoCaja Tipo { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Elige la categoría.")]
    public int CategoriaCajaId { get; set; }

    [Range(typeof(decimal), "1", "999999999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "El valor debe ser mayor que cero.")]
    public decimal Valor { get; set; }

    public DateOnly Fecha { get; set; }

    [StringLength(250, ErrorMessage = "El detalle admite hasta 250 caracteres.")]
    public string? Descripcion { get; set; }
}

/// <summary>Pasar plata de una caja a otra (ej.: el vendedor entrega el efectivo en la principal).</summary>
public class TransferenciaCajaDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Elige de qué caja sale.")]
    public int CajaOrigenId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Elige a qué caja va.")]
    public int CajaDestinoId { get; set; }

    [Range(typeof(decimal), "1", "999999999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "El valor debe ser mayor que cero.")]
    public decimal Valor { get; set; }

    [StringLength(250, ErrorMessage = "El detalle admite hasta 250 caracteres.")]
    public string? Descripcion { get; set; }
}

public class CuadreCajaDto
{
    [Range(typeof(decimal), "0", "999999999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "Escribe cuánta plata hay (0 o más).")]
    public decimal SaldoContado { get; set; }

    [StringLength(250, ErrorMessage = "La observación admite hasta 250 caracteres.")]
    public string? Observacion { get; set; }
}

/// <summary>Resultado del conteo: positivo, sobra; negativo, falta.</summary>
public record CuadreResultadoDto(string Caja, decimal SaldoSistema, decimal SaldoContado)
{
    public decimal Diferencia => SaldoContado - SaldoSistema;
}

/// <summary>Un movimiento en la lista: el concepto ya viene escrito (categoría, venta, transferencia…).</summary>
public record MovimientoCajaDto(
    int Id, DateTime FechaRegistro, string Caja, TipoMovimientoCaja Tipo, string Concepto, string? Descripcion,
    string Registro, decimal Valor);

/// <summary>Los movimientos de un día (una página) y lo que entró y salió ese día.</summary>
public record MovimientosDiaDto(DateOnly Fecha, PaginaResultado<MovimientoCajaDto> Movimientos, decimal Ingresos, decimal Egresos);

/// <summary>Una venta a crédito que el cliente aún debe: su total menos lo abonado.</summary>
public record CuentaCobrarDto(int VentaId, DateTime FechaVenta, string Cliente, string Vendedor, decimal Total, decimal Abonado)
{
    public decimal Debe => Total - Abonado;
}

/// <summary>Un pedido recibido que aún se le debe al proveedor: su valor menos lo pagado.</summary>
public record CuentaPagarDto(int PedidoId, DateTime FechaRecepcion, string Proveedor, string Insumo, decimal Valor, decimal Pagado)
{
    public decimal Debe => Valor - Pagado;
}

/// <summary>Lo que se debe (una página) y el total de todo lo que se debe.</summary>
public record CuentasDto<T>(PaginaResultado<T> Cuentas, decimal Total);

/// <summary>Un abono del cliente o un pago al proveedor: cuánto y en qué caja.</summary>
public class PagoCuentaDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Elige la caja.")]
    public int CajaId { get; set; }

    [Range(typeof(decimal), "1", "999999999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "El valor debe ser mayor que cero.")]
    public decimal Valor { get; set; }

    [StringLength(250, ErrorMessage = "El detalle admite hasta 250 caracteres.")]
    public string? Descripcion { get; set; }
}

/// <summary>Un adelanto a un vendedor: sale de una caja y se descuenta de su quincena.</summary>
public class ValeDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Elige la caja.")]
    public int CajaId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Elige el vendedor.")]
    public int UsuarioVendedorId { get; set; }

    [Range(typeof(decimal), "1", "999999999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "El valor debe ser mayor que cero.")]
    public decimal Valor { get; set; }

    [StringLength(250, ErrorMessage = "El detalle admite hasta 250 caracteres.")]
    public string? Descripcion { get; set; }
}
