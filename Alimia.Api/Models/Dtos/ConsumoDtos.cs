namespace Alimia.Api.Models.Dtos;

/// <summary>Periodos de la gráfica. Son ventanas móviles que terminan hoy (no meses calendario).</summary>
public static class PeriodosConsumo
{
    public const string Semana = "semana";
    public const string Mes = "mes";
    public const string Trimestre = "trimestre";
    public const string Anio = "anio";

    public static readonly IReadOnlyDictionary<string, int> Dias = new Dictionary<string, int>
    {
        [Semana] = 7, [Mes] = 30, [Trimestre] = 91, [Anio] = 365
    };
}

/// <summary>Cómo está el consumo del periodo actual frente a lo esperado.</summary>
public static class NivelesConsumo
{
    public const string Alto = "Alto";
    public const string Normal = "Normal";
    public const string Bajo = "Bajo";
    public const string SinHistorial = "SinHistorial";
}

public record BarraConsumoDto(DateOnly Desde, DateOnly Hasta, decimal Cantidad);

public record ConsumoDto(
    int ProductoId,
    string Producto,
    string UnidadMedida,
    string Periodo,
    IReadOnlyList<BarraConsumoDto> Barras,
    decimal Esperado,
    decimal Actual,
    string Nivel,
    int Variacion);
