using System.ComponentModel.DataAnnotations;

namespace Alimia.Api.Models.Dtos;

/// <summary>Quien puede tener planilla de ruta (para que el administrador elija a nombre de quién).</summary>
public record VendedorDto(int Id, string Nombre);

/// <summary>Lista de precios para abrir una planilla.</summary>
public record ListaPrecioOpcionDto(int Id, string Nombre);

/// <summary>
/// La planilla de un vendedor en un día. Sin planilla: las listas para abrirla, o por qué no se puede (Bloqueo).
/// </summary>
public record PlanillaDiaDto(
    DateOnly Fecha, VendedorDto Vendedor, PlanillaRutaDto? Planilla, IReadOnlyList<ListaPrecioOpcionDto> Listas,
    string? Bloqueo, bool PuedeReabrir);

/// <summary>
/// La planilla con sus filas, domicilios y descuentos. Dinero: cerrada, a dónde fue la plata (efectivo, cuentas y
/// gastos de la ruta). VentasClientes: lo vendido a clientes desde la ruta (se cobró en esas ventas, no aquí).
/// </summary>
public record PlanillaRutaDto(
    int Id, DateOnly Fecha, string Vendedor, string ListaPrecio, int CarguesRegistrados, bool Cerrada,
    DateTime? FechaCierre, IReadOnlyList<FilaPlanillaDto> Filas, int Domicilios, decimal ValorDomicilio,
    decimal Descuentos, string? MotivoDescuentos, IReadOnlyList<DineroPlanillaDto> Dinero, decimal VentasClientes)
{
    public decimal Productos => Filas.Sum(f => f.Valor);
    public decimal Vendido => Filas.Sum(f => f.Vendido);
    public decimal ValorDomicilios => ReglasPlanillaRuta.ValorDomicilios(Domicilios, ValorDomicilio);
    public decimal Total => ReglasPlanillaRuta.Total(Productos, Domicilios, ValorDomicilio, Descuentos);
}

/// <summary>A dónde fue la plata de una planilla cerrada: una caja o cuenta (ingreso) o un gasto de la ruta.</summary>
public record DineroPlanillaDto(string Concepto, decimal Valor, bool Gasto);

/// <summary>
/// Una referencia de la planilla. Abierta, el precio es el de hoy en la lista; cerrada, el que quedó. AClientes: lo
/// que salió de aquí en ventas a clientes.
/// </summary>
public record FilaPlanillaDto(
    int ReferenciaId, string Codigo, string Nombre, decimal Precio, decimal Ayer, IReadOnlyList<decimal> Cargues,
    decimal Devoluciones, decimal Cambios, decimal Queda, decimal AClientes)
{
    public decimal Disponible => Ayer + Cargues.Sum();
    /// <summary>Lo que aún puede devolver, cambiar, dejar o vender en la planilla.</summary>
    public decimal PorCerrar => Disponible - AClientes;
    public decimal Vendido => PorCerrar - Devoluciones - Cambios - Queda;
    public decimal Valor => Vendido * Precio;
}

/// <summary>Para cerrar: la planilla y el valor de cada domicilio que se sugiere (el último que usó el vendedor).</summary>
public record DatosCierreDto(PlanillaRutaDto Planilla, decimal ValorDomicilio);

public class AbrirPlanillaDto
{
    /// <summary>Vacío: la planilla es de quien la abre. Solo el administrador la abre a nombre de otro.</summary>
    public int? VendedorId { get; set; }

    [Required(ErrorMessage = "Elige el día.")]
    public DateOnly? Fecha { get; set; }

    /// <summary>Vacío: precio base.</summary>
    public int? ListaPrecioId { get; set; }
}

public class CarguePlanillaDto
{
    [MinLength(1, ErrorMessage = "Escribe cuánto cargas de al menos una referencia.")]
    public List<LineaVentaDto> Lineas { get; set; } = [];
}

public class CerrarPlanillaDto
{
    public List<LineaCierreDto> Lineas { get; set; } = [];

    [Range(0, 100000, ErrorMessage = "Los domicilios no pueden ser negativos.")]
    public int CantidadDomicilios { get; set; }

    [Range(typeof(decimal), "0", "99999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "El valor del domicilio no puede ser negativo.")]
    public decimal ValorDomicilio { get; set; }

    [Range(typeof(decimal), "0", "999999999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "Los descuentos no pueden ser negativos.")]
    public decimal Descuentos { get; set; }

    [StringLength(150, ErrorMessage = "El motivo de los descuentos admite hasta 150 caracteres.")]
    public string? MotivoDescuentos { get; set; }

    /// <summary>Lo que llegó a cada cuenta; el resto entra en efectivo a la caja del vendedor.</summary>
    public List<PagoCuentaPlanillaDto> Transferencias { get; set; } = [];

    /// <summary>Lo que el vendedor pagó en la ruta: sale de su caja.</summary>
    public List<GastoRutaDto> Gastos { get; set; } = [];
}

public class PagoCuentaPlanillaDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Elige a qué cuenta llegó la transferencia.")]
    public int CuentaId { get; set; }

    [Range(typeof(decimal), "1", "999999999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "El valor de la transferencia debe ser mayor que cero.")]
    public decimal Valor { get; set; }
}

public class GastoRutaDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Elige en qué fue el gasto.")]
    public int CategoriaCajaId { get; set; }

    [Range(typeof(decimal), "1", "999999999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "El valor del gasto debe ser mayor que cero.")]
    public decimal Valor { get; set; }

    [StringLength(250, ErrorMessage = "El detalle del gasto admite hasta 250 caracteres.")]
    public string? Descripcion { get; set; }
}

public class LineaCierreDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Elige la referencia.")]
    public int ReferenciaId { get; set; }

    [Range(typeof(decimal), "0", "9999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "Las devoluciones no pueden ser negativas.")]
    public decimal Devoluciones { get; set; }

    [Range(typeof(decimal), "0", "9999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "Los cambios no pueden ser negativos.")]
    public decimal Cambios { get; set; }

    [Range(typeof(decimal), "0", "9999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "Lo que queda no puede ser negativo.")]
    public decimal Queda { get; set; }
}
