using System.ComponentModel.DataAnnotations;
using Alimia.Api.Models;

namespace Alimia.Api.Models.Dtos;

/// <summary>Prenda leída con la pistola (o buscada por nombre). Sin precio de venta no se puede vender.</summary>
public record PrendaDto(int Id, string Codigo, string? CodigoBarras, string Nombre, string Categoria, decimal? PrecioVenta,
    decimal StockActual, string UnidadMedida);

/// <summary>Lo que se buscó: una prenda, varias que coinciden por nombre o ninguna.</summary>
public record BusquedaPrendaDto(string Texto, IReadOnlyList<PrendaDto> Prendas);

public class VenderDto
{
    [EnumDataType(typeof(FormaPago), ErrorMessage = "Elige cómo pagó.")]
    public FormaPago FormaPago { get; set; }

    /// <summary>Transferencia o tarjeta: a qué cuenta llegó la plata (vacío si no hay cuentas creadas).</summary>
    public int? CuentaId { get; set; }

    [MinLength(1, ErrorMessage = "Escanea al menos una prenda.")]
    public List<LineaInsumoVentaDto> Lineas { get; set; } = [];

    /// <summary>Si es un cambio: lo que el cliente devuelve de otro tiquete (se descuenta de lo que paga).</summary>
    public DevolverVentaDto? Cambio { get; set; }
}

public record VentaPuntoDto(int Id);

public class EntradaPrendaDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Escanea o busca la prenda.")]
    public int ProductoId { get; set; }

    [Range(1, 9999, ErrorMessage = "Escribe cuántas llegaron (de 1 a 9999).")]
    public int Cantidad { get; set; }

    /// <summary>Lo que se pagó por todas las que llegaron; vacío si no se sabe.</summary>
    [Range(typeof(decimal), "0", "9999999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "El valor pagado no puede ser negativo.")]
    public decimal? ValorPagado { get; set; }
}

/// <summary>Prenda creada desde el punto de venta, con las que llegaron. El código y el de barras los pone Alimia.</summary>
public class PrendaNuevaDto
{
    [Required(ErrorMessage = "Escribe el nombre."), StringLength(120, ErrorMessage = "El nombre admite hasta 120 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Si no existe en la empresa, se crea.</summary>
    [Required(ErrorMessage = "Escribe o elige la categoría."), StringLength(60, ErrorMessage = "La categoría admite hasta 60 caracteres.")]
    public string Categoria { get; set; } = string.Empty;

    [Range(typeof(decimal), "1", "9999999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "Escribe el precio de venta.")]
    public decimal PrecioVenta { get; set; }

    /// <summary>Lo que costó cada una; vacío si no se sabe.</summary>
    [Range(typeof(decimal), "0", "9999999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "El costo no puede ser negativo.")]
    public decimal? Costo { get; set; }

    [Range(0, 9999, ErrorMessage = "Escribe cuántas llegaron (de 0 a 9999).")]
    public int Cantidad { get; set; }
}

public record PrendaCreadaDto(int Id, int Cantidad);

public record OpcionCategoriaDto(int Id, string Nombre);

/// <summary>Categoría con cuántas prendas activas tiene (con prendas no se puede desactivar).</summary>
public record CategoriaPrendasDto(int Id, string Nombre, int Prendas);

public class NombreCategoriaDto
{
    [Required(ErrorMessage = "Escribe el nombre de la categoría."), StringLength(60, ErrorMessage = "La categoría admite hasta 60 caracteres.")]
    public string Nombre { get; set; } = string.Empty;
}

/// <summary>Etiquetas para pegar: por cada prenda, una por unidad (todas con su mismo código).</summary>
public record EtiquetasDto(string Empresa, IReadOnlyList<EtiquetaPrendaDto> Prendas);

public record EtiquetaPrendaDto(string Nombre, string CodigoBarras, decimal? PrecioVenta, int Cantidad);

/// <summary>Columnas de la tabla de inventario por las que se puede ordenar.</summary>
public enum OrdenInventario { Prenda, Categoria, Costo, Precio, Hay, Vendidas, Valor }

public class InventarioFiltro
{
    [StringLength(80)]
    public string? Buscar { get; set; }

    public int? CategoriaId { get; set; }

    /// <summary>Solo las que se están acabando (<see cref="FilaPrendaDto.UmbralPocas"/> o menos).</summary>
    public bool Pocas { get; set; }

    public OrdenInventario Orden { get; set; } = OrdenInventario.Prenda;
    public bool Descendente { get; set; }
}

/// <summary>Una fila de la tabla de inventario, como en su hoja de cálculo.</summary>
public record FilaPrendaDto(int Id, string Codigo, string Nombre, int CategoriaId, string Categoria, decimal Costo, decimal? Precio,
    decimal Hay, decimal VendidasMes)
{
    /// <summary>Con estas o menos sale en el filtro «Solo las que se acaban».</summary>
    public const int UmbralPocas = 2;

    public decimal Valor => Hay * (Precio ?? 0);
    public decimal ValorCosto => Hay * Costo;
    public bool Agotada => Hay <= 0;
}

/// <summary>La tabla con sus totales (de lo que se ve con el filtro).</summary>
public record InventarioPrendasDto(IReadOnlyList<FilaPrendaDto> Filas, InventarioFiltro Filtro)
{
    public decimal TotalHay => Filas.Sum(f => f.Hay);
    public decimal TotalVendidas => Filas.Sum(f => f.VendidasMes);
    public decimal TotalValor => Filas.Sum(f => f.Valor);
    public decimal TotalCosto => Filas.Sum(f => f.ValorCosto);
}

/// <summary>Lo que se cambia de una prenda desde la tabla (✏️). Sus existencias cambian con ventas y entradas.</summary>
public class EditarPrendaDto
{
    [Required(ErrorMessage = "Escribe el nombre."), StringLength(120, ErrorMessage = "El nombre admite hasta 120 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "Escribe o elige la categoría."), StringLength(60, ErrorMessage = "La categoría admite hasta 60 caracteres.")]
    public string Categoria { get; set; } = string.Empty;

    [Range(typeof(decimal), "1", "9999999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "Escribe el precio de venta.")]
    public decimal PrecioVenta { get; set; }

    [Range(typeof(decimal), "0", "9999999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "El costo no puede ser negativo.")]
    public decimal? Costo { get; set; }
}

/// <summary>Tiquete de la venta para el cliente.</summary>
public record TiqueteDto(string Empresa, string? Nit, VentaDetalleDto Venta, decimal? Recibido)
{
    public decimal? Cambio => Recibido is { } recibido && recibido >= Venta.APagar ? recibido - Venta.APagar : null;
}

/// <summary>Ventas de cada uno de los últimos días y lo que más se vendió en el mes.</summary>
public record ResumenPuntoDto(IReadOnlyList<VentaDiaDto> Dias, IReadOnlyList<MasVendidaDto> MasVendidas, decimal TotalHoy, decimal TotalMes);

public record VentaDiaDto(DateOnly Dia, decimal Total);

public record MasVendidaDto(string Nombre, decimal Unidades);
