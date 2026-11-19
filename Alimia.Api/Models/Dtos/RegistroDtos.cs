using System.ComponentModel.DataAnnotations;
using Alimia.Api.Models;

namespace Alimia.Api.Models.Dtos;

/// <summary>Insumo para elegir al registrar: sin existencias ni alertas (eso es del Inventario).</summary>
public record InsumoRegistroDto(int Id, string Codigo, string Nombre, string UnidadMedida);

public record InsumosRegistroDto(IReadOnlyList<InsumoRegistroDto> Elementos, int TotalCoincidencias);

public record MovimientoRegistradoDto(string Producto, decimal Cantidad, string UnidadMedida);

/// <summary>Resultado de un conteo: lo que decía el sistema y lo contado (la diferencia quedó como ajuste).</summary>
public record ConteoRegistradoDto(string Producto, decimal Sistema, decimal Contada, string UnidadMedida)
{
    public decimal Diferencia => Contada - Sistema;
}

public class RegistrarSalidaDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Seleccione el insumo.")]
    public int ProductoId { get; set; }

    // Los límites se leen con formato invariante: en es-CO el separador decimal es la coma.
    [Range(typeof(decimal), "0.01", "9999999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "La cantidad debe ser mayor que cero.")]
    public decimal Cantidad { get; set; }

    /// <summary>Por qué sale: se usó, se dañó o perdió, o venció.</summary>
    public MotivoMovimiento Motivo { get; set; } = MotivoMovimiento.Uso;
}

public class RegistrarEntradaDto : RegistrarSalidaDto
{
    /// <summary>Vencimiento de lo que llega; vacío si el insumo no vence.</summary>
    public DateOnly? FechaVencimiento { get; set; }

    /// <summary>
    /// A quién se le compró (de la lista del insumo). Con proveedor, la cantidad va en su presentación (bultos…) y se
    /// convierte a la unidad de medida; sin él, va en la unidad de medida.
    /// </summary>
    public int? ProveedorId { get; set; }

    /// <summary>Lo que se pagó por todo lo que llega; vacío si no se compró (una devolución).</summary>
    [Range(typeof(decimal), "0", "9999999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "El valor pagado no puede ser negativo.")]
    public decimal? ValorPagado { get; set; }
}

/// <summary>Conteo físico de un insumo: lo que hay de verdad en la bodega.</summary>
public class RegistrarConteoDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Seleccione el insumo.")]
    public int ProductoId { get; set; }

    [Range(typeof(decimal), "0", "9999999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "Escribe lo que contaste (0 o más).")]
    public decimal CantidadContada { get; set; }
}

public class RecibirPedidoDto
{
    /// <summary>Vencimiento de lo que llegó; vacío si el insumo no vence.</summary>
    public DateOnly? FechaVencimiento { get; set; }

    /// <summary>Lo que costó todo el pedido según la factura; vacío: el valor con que se pidió.</summary>
    [Range(typeof(decimal), "0", "9999999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "El valor del pedido no puede ser negativo.")]
    public decimal? ValorTotal { get; set; }
}
