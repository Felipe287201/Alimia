using Alimia.Api.Excepciones;
using Alimia.Api.Models;

namespace Alimia.Api.Servicios.Productos;

public static class ReglasInventario
{
    public const int DiasAlertaVencimiento = 3;
    /// <summary>Al pedir se sugiere llegar a este múltiplo del mínimo.</summary>
    public const int FactorReposicion = 2;
    /// <summary>Productos.PrecioCompra guarda 2 decimales.</summary>
    private const int DecimalesCosto = 2;

    public const string Agotado = "Agotado";
    public const string PorVencer = "Por vencer";
    public const string PorAgotarse = "Por agotarse";
    public const string Normal = "Normal";

    public static string CalcularEstado(decimal stockActual, decimal stockMinimo, DateOnly? fechaVencimiento)
    {
        if (stockActual == 0) return Agotado;
        if (EstaPorVencer(fechaVencimiento)) return PorVencer;
        if (stockActual <= stockMinimo) return PorAgotarse;
        return Normal;
    }

    /// <summary>Cuánto pedir para llegar a FactorReposicion veces el mínimo (al menos 1).</summary>
    public static decimal CantidadSugerida(decimal stockActual, decimal stockMinimo) =>
        Math.Max(1, Math.Ceiling(stockMinimo * FactorReposicion - stockActual));

    /// <summary>Días que faltan para vencer (negativo si ya venció).</summary>
    public static int DiasParaVencer(DateOnly fechaVencimiento) =>
        fechaVencimiento.DayNumber - DateOnly.FromDateTime(DateTime.Today).DayNumber;

    public static bool EstaPorVencer(DateOnly? fechaVencimiento) =>
        fechaVencimiento.HasValue && fechaVencimiento.Value <= FechaLimiteVencimiento();

    public static DateOnly FechaLimiteVencimiento() =>
        DateOnly.FromDateTime(DateTime.Today.AddDays(DiasAlertaVencimiento));

    /// <summary>Motivos que elige quien registra una entrada o una salida (Inicial y Ajuste los pone el sistema).</summary>
    public static readonly IReadOnlyList<MotivoMovimiento> MotivosEntrada = [MotivoMovimiento.Compra, MotivoMovimiento.Devolucion];
    public static readonly IReadOnlyList<MotivoMovimiento> MotivosSalida = [MotivoMovimiento.Uso, MotivoMovimiento.Perdida, MotivoMovimiento.Vencido];

    /// <summary>
    /// Salidas que cuentan como consumo: lo que se usó, se gastó al producir o se vendió; no lo que se perdió, venció o
    /// faltó al contar.
    /// </summary>
    public static readonly IReadOnlyList<MotivoMovimiento> MotivosConsumo = [MotivoMovimiento.Uso, MotivoMovimiento.Produccion, MotivoMovimiento.Venta];

    public static void ValidarMotivo(MotivoMovimiento motivo, IReadOnlyList<MotivoMovimiento> permitidos)
    {
        if (!permitidos.Contains(motivo))
            throw new ReglaNegocioException($"Motivo «{motivo}» no válido aquí. Use: {string.Join(", ", permitidos)}.");
    }

    /// <summary>
    /// Suma lo que llega (entrada o pedido recibido). Manda el vencimiento más cercano: si aún queda de un lote
    /// que vence antes, la alerta sigue por ese. Si se dice cuánto se pagó, el costo del insumo pasa a ser el
    /// promedio entre lo que había (a su costo) y lo que llega (a lo pagado).
    /// </summary>
    public static MovimientoInventario RegistrarLlegada(Producto producto, decimal cantidad, DateOnly? fechaVencimiento,
        MotivoMovimiento motivo, decimal? valorPagado)
    {
        if (fechaVencimiento < DateOnly.FromDateTime(DateTime.Today))
            throw new ReglaNegocioException("La fecha de vencimiento ya pasó. Revisa la fecha del empaque.");
        if (fechaVencimiento is { } vence)
            producto.FechaVencimiento = producto.StockActual == 0 || producto.FechaVencimiento is not { } actual || vence < actual
                ? vence
                : actual;

        var costoUnitario = producto.PrecioCompra;
        if (valorPagado is { } valor)
        {
            costoUnitario = valor / cantidad;
            producto.PrecioCompra = Math.Round((producto.StockActual * producto.PrecioCompra + valor) / (producto.StockActual + cantidad),
                DecimalesCosto);
        }
        producto.StockActual += cantidad;
        return NuevoMovimiento(producto, TipoMovimiento.Entrada, motivo, cantidad, costoUnitario);
    }

    /// <summary>Resta lo que sale, al costo de hoy del insumo. No se puede sacar más de lo que hay.</summary>
    public static MovimientoInventario RegistrarRetiro(Producto producto, decimal cantidad, MotivoMovimiento motivo)
    {
        if (cantidad > producto.StockActual)
            throw new ReglaNegocioException($"Solo hay {producto.StockActual:0.##} en existencias; no se puede sacar {cantidad:0.##}.");
        producto.StockActual -= cantidad;
        return NuevoMovimiento(producto, TipoMovimiento.Salida, motivo, cantidad, producto.PrecioCompra);
    }

    /// <summary>
    /// Conteo físico: las existencias pasan a ser lo contado y la diferencia queda como ajuste (entrada si sobró,
    /// salida si faltó), al costo de hoy. Si cuadra no hay movimiento.
    /// </summary>
    public static MovimientoInventario? RegistrarConteo(Producto producto, decimal cantidadContada)
    {
        var diferencia = cantidadContada - producto.StockActual;
        if (diferencia == 0) return null;
        producto.StockActual = cantidadContada;
        return NuevoMovimiento(producto, diferencia > 0 ? TipoMovimiento.Entrada : TipoMovimiento.Salida,
            MotivoMovimiento.Ajuste, Math.Abs(diferencia), producto.PrecioCompra);
    }

    private static MovimientoInventario NuevoMovimiento(Producto producto, TipoMovimiento tipo, MotivoMovimiento motivo,
        decimal cantidad, decimal costoUnitario)
    {
        var ahora = DateTime.Now;
        producto.FechaModificacion = ahora;
        return new MovimientoInventario
        {
            Producto = producto,
            Tipo = tipo,
            Motivo = motivo,
            Cantidad = cantidad,
            CostoUnitario = costoUnitario,
            FechaMovimiento = ahora
        };
    }
}
