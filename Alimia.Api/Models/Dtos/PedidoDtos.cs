using System.ComponentModel.DataAnnotations;
using Alimia.Api.Models;

namespace Alimia.Api.Models.Dtos;

public record PedidoDto(
    int Id,
    int ProductoId,
    string Producto,
    string UnidadMedida,
    int ProveedorId,
    string Proveedor,
    decimal Cantidad,
    decimal? CantidadCompra,
    string? UnidadCompra,
    EstadoPedido Estado,
    DateTime FechaPedido,
    DateTime? FechaRecepcion,
    decimal? ValorTotal);

/// <summary>Proveedor que surte un insumo y cómo lo vende (presentación, cuánto trae y precio): se muestra al pedir y al comprar.</summary>
public record ProveedorDeProductoDto(int Id, string Nombre, string? NombreContacto, string? Telefono,
    string UnidadCompra, decimal FactorCompra, decimal PrecioCompra, string UnidadMedida);

public class CrearPedidoDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Seleccione el insumo.")]
    public int ProductoId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Elige un proveedor.")]
    public int ProveedorId { get; set; }

    /// <summary>En la presentación del proveedor (bultos, bloques…): al guardar se convierte a la unidad de medida.</summary>
    // Los límites se leen con formato invariante: en es-CO el separador decimal es la coma y «0.01» fallaría.
    [Range(typeof(decimal), "0.01", "9999999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "La cantidad debe ser mayor que cero.")]
    public decimal Cantidad { get; set; }

    /// <summary>Precio de cada unidad de la presentación; si cambió, queda en la lista del proveedor.</summary>
    [Required(ErrorMessage = "Escribe el precio por unidad.")]
    [Range(typeof(decimal), "0", "9999999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "El precio no puede ser negativo.")]
    public decimal? PrecioUnitario { get; set; }

    /// <summary>Lo que cuesta todo el pedido: con eso se actualiza el costo del insumo cuando llegue.</summary>
    [Required(ErrorMessage = "Escribe el valor del pedido.")]
    [Range(typeof(decimal), "0", "9999999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "El valor del pedido no puede ser negativo.")]
    public decimal? ValorTotal { get; set; }
}
