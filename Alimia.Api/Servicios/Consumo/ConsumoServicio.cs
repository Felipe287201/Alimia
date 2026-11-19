using Alimia.Api.Data;
using Alimia.Api.Excepciones;
using Alimia.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Alimia.Api.Servicios.Consumo;

/// <summary>
/// Consumo de insumos: arma la gráfica de los últimos periodos con las salidas registradas.
/// «Lo esperado» es el promedio de los 4 periodos anteriores al actual.
/// </summary>
public class ConsumoServicio : IConsumoServicio
{
    private const int BarrasVisibles = 4;
    private const int PeriodosParaEsperado = 4;
    private const int DiasParaInsumoPredeterminado = 90;
    /// <summary>Más de 20 % por encima de lo esperado es «Alto»; más de 20 % por debajo, «Bajo».</summary>
    private const decimal Tolerancia = 0.20m;

    private readonly AlimiaDbContext _contexto;

    public ConsumoServicio(AlimiaDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<ConsumoDto?> ObtenerAsync(int? productoId, string periodo, CancellationToken cancelacion)
    {
        periodo = periodo.Trim().ToLowerInvariant();
        if (!PeriodosConsumo.Dias.TryGetValue(periodo, out var dias))
            throw new ReglaNegocioException($"Periodo '{periodo}' no válido. Use: {string.Join(", ", PeriodosConsumo.Dias.Keys)}.");

        if ((productoId ?? await InsumoPredeterminadoAsync(cancelacion)) is not { } id) return null;
        var producto = await _contexto.Productos.AsNoTracking()
                           .Where(p => p.Id == id && p.Activo)
                           .Select(p => new { p.Id, p.Nombre, Unidad = p.UnidadMedida!.Abreviatura })
                           .FirstOrDefaultAsync(cancelacion)
                       ?? throw new RecursoNoEncontradoException("El producto", id);

        // Ventanas móviles que terminan hoy: la 0 es el periodo actual, la 1 el anterior, y así.
        var fin = DateTime.Today.AddDays(1);
        var totalPeriodos = PeriodosParaEsperado + 1;
        var inicio = fin.AddDays(-dias * totalPeriodos);
        var salidas = await _contexto.MovimientosInventario.AsNoTracking()
            .Where(m => m.ProductoId == id && m.Tipo == TipoMovimiento.Salida && ReglasInventario.MotivosConsumo.Contains(m.Motivo)
                        && m.FechaMovimiento >= inicio && m.FechaMovimiento < fin)
            .Select(m => new { m.FechaMovimiento, m.Cantidad })
            .ToListAsync(cancelacion);

        var periodos = Enumerable.Range(0, totalPeriodos).Select(i =>
        {
            var hasta = fin.AddDays(-dias * i);
            var desde = hasta.AddDays(-dias);
            var cantidad = salidas.Where(s => s.FechaMovimiento >= desde && s.FechaMovimiento < hasta).Sum(s => s.Cantidad);
            return new BarraConsumoDto(DateOnly.FromDateTime(desde), DateOnly.FromDateTime(hasta.AddDays(-1)), cantidad);
        }).ToList();

        var actual = periodos[0].Cantidad;
        var esperado = Math.Round(periodos.Skip(1).Take(PeriodosParaEsperado).Average(p => p.Cantidad), 2);
        var (nivel, variacion) = Comparar(actual, esperado);

        // La gráfica va de la más antigua a la más reciente.
        var barras = periodos.Take(BarrasVisibles).Reverse().ToList();
        return new ConsumoDto(producto.Id, producto.Nombre, producto.Unidad, periodo, barras, esperado, actual, nivel, variacion);
    }

    private static (string Nivel, int Variacion) Comparar(decimal actual, decimal esperado)
    {
        if (esperado == 0) return (NivelesConsumo.SinHistorial, 0);
        var proporcion = actual / esperado;
        var variacion = (int)Math.Round((proporcion - 1) * 100);
        var nivel = proporcion > 1 + Tolerancia ? NivelesConsumo.Alto
            : proporcion < 1 - Tolerancia ? NivelesConsumo.Bajo
            : NivelesConsumo.Normal;
        return (nivel, variacion);
    }

    /// <summary>El insumo con más salidas recientes; si no hay ninguna, el primero por nombre.</summary>
    private async Task<int?> InsumoPredeterminadoAsync(CancellationToken cancelacion)
    {
        var desde = DateTime.Today.AddDays(-DiasParaInsumoPredeterminado);
        var masConsumido = await _contexto.MovimientosInventario.AsNoTracking()
            .Where(m => m.Tipo == TipoMovimiento.Salida && ReglasInventario.MotivosConsumo.Contains(m.Motivo)
                        && m.FechaMovimiento >= desde && m.Producto!.Activo)
            .GroupBy(m => m.ProductoId)
            .OrderByDescending(g => g.Sum(m => m.Cantidad))
            .Select(g => (int?)g.Key)
            .FirstOrDefaultAsync(cancelacion);
        return masConsumido ?? await _contexto.Productos.AsNoTracking()
            .Where(p => p.Activo).OrderBy(p => p.Nombre).Select(p => (int?)p.Id).FirstOrDefaultAsync(cancelacion);
    }
}
