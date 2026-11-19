using System.ComponentModel.DataAnnotations;

namespace Alimia.Api.Models.Dtos;

/// <summary>
/// Plan de un día: las referencias activas con lo planeado y lo producido, y los insumos que aún hacen falta para lo
/// que falta producir. Sin plan guardado, Id es null y la capacidad es la del último plan (o null si nunca hubo).
/// </summary>
public record PlanDto(int? Id, DateOnly Fecha, decimal? Capacidad, IReadOnlyList<LineaPlanDto> Lineas, IReadOnlyList<InsumoNecesarioDto> Insumos)
{
    public decimal TotalPlaneado => Lineas.Sum(l => l.Planeada ?? 0);
}

public record LineaPlanDto(int ReferenciaId, string Codigo, string Nombre, decimal? Planeada, decimal? Producida, decimal? CostoUnitario);

/// <summary>Insumo que gasta lo que falta producir del plan, frente a lo que hay en bodega.</summary>
public record InsumoNecesarioDto(string Nombre, string UnidadMedida, decimal Necesita, decimal Hay)
{
    public decimal Falta => Math.Max(0, Necesita - Hay);
}

public class GuardarPlanDto
{
    public DateOnly Fecha { get; set; }

    [Range(typeof(decimal), "0.01", "9999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "Escribe la capacidad del día (mayor que cero).")]
    public decimal Capacidad { get; set; }

    public List<LineaPlanGuardarDto> Lineas { get; set; } = [];
}

public class LineaPlanGuardarDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Falta la referencia.")]
    public int ReferenciaId { get; set; }

    [Range(typeof(decimal), "0", "9999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "Lo planeado no puede ser negativo.")]
    public decimal Cantidad { get; set; }
}

public class RegistrarProducidoDto
{
    [Range(typeof(decimal), "0.01", "9999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "Escribe cuántas salieron (mayor que cero).")]
    public decimal Cantidad { get; set; }
}

/// <summary>Lo que quedó al registrar lo producido: cuánto salió y lo que costó cada unidad.</summary>
public record ProducidoDto(string Referencia, decimal Cantidad, decimal CostoUnitario);

/// <summary>Producto terminado de una referencia: existencias, costo promedio y su valor.</summary>
public record ProductoTerminadoDto(int Id, string Codigo, string Nombre, decimal Existencias, decimal CostoPromedio)
{
    public decimal Valor => Existencias * CostoPromedio;
}

public class ContarTerminadoDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Falta la referencia.")]
    public int ReferenciaId { get; set; }

    [Range(typeof(decimal), "0", "9999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "Escribe lo que contaste (0 o más).")]
    public decimal CantidadContada { get; set; }
}

/// <summary>Texto para mostrarle a la persona tras una acción (lo arma el servidor para que diga lo mismo en todas partes).</summary>
public record AvisoDto(string Mensaje);
