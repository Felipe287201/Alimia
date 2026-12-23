using System.Linq.Expressions;
using Alimia.Api.Models;
using Alimia.Api.Views.Ayudantes;

namespace Alimia.Api.Servicios.Cajas;

/// <summary>Reglas de la caja que no dependen de la base: nombres para mostrar y el concepto de cada movimiento.</summary>
public static class ReglasCaja
{
    public static string Nombre(TipoCaja tipo) => tipo switch
    {
        TipoCaja.Efectivo => "Efectivo",
        TipoCaja.Cuenta => "Cuenta",
        _ => tipo.ToString()
    };

    public static string Nombre(AreaCaja area) => area switch
    {
        AreaCaja.Produccion => "Producción",
        AreaCaja.Distribucion => "Distribución",
        AreaCaja.Administracion => "Administración",
        AreaCaja.Ventas => "Ventas",
        _ => area.ToString()
    };

    public static string Nombre(ClasificacionCaja clasificacion) => clasificacion switch
    {
        ClasificacionCaja.Costo => "Costo",
        ClasificacionCaja.Gasto => "Gasto",
        ClasificacionCaja.Ingreso => "Ingreso",
        _ => clasificacion.ToString()
    };

    /// <summary>Lo que un movimiento suma (ingreso) o resta (egreso) al saldo. Es expresión: se suma en la base.</summary>
    public static readonly Expression<Func<MovimientoCaja, decimal>> ValorConSigno =
        m => m.Tipo == TipoMovimientoCaja.Ingreso ? m.Valor : -m.Valor;

    /// <summary>Detalle u observación: vacío queda en null, si no, sin espacios a los lados.</summary>
    public static string? TextoOpcional(string? texto) => string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();

    /// <summary>Un ingreso usa categorías de ingreso; un egreso, de costo o gasto.</summary>
    public static bool Corresponde(TipoMovimientoCaja tipo, ClasificacionCaja clasificacion) =>
        (tipo == TipoMovimientoCaja.Ingreso) == (clasificacion == ClasificacionCaja.Ingreso);

    /// <summary>Qué fue el movimiento, en palabras.</summary>
    public static string Concepto(DatosConcepto m)
    {
        var ingreso = m.Tipo == TipoMovimientoCaja.Ingreso;
        return m.Motivo switch
        {
            MotivoMovimientoCaja.Apertura => "Saldo inicial",
            MotivoMovimientoCaja.Manual when m.FechaPlanilla is not null => $"{m.Categoria} · ruta del {Dia(m.FechaPlanilla)}",
            MotivoMovimientoCaja.Manual => m.Categoria ?? "Sin categoría",
            MotivoMovimientoCaja.Venta => $"Venta #{m.VentaId}",
            MotivoMovimientoCaja.Planilla => $"Planilla de ruta del {Dia(m.FechaPlanilla)}",
            MotivoMovimientoCaja.Transferencia => ingreso ? $"Transferencia desde {m.CajaRelacionada}" : $"Transferencia a {m.CajaRelacionada}",
            MotivoMovimientoCaja.Cuadre => ingreso ? "Sobrante en el cuadre" : "Faltante en el cuadre",
            MotivoMovimientoCaja.Abono => $"Abono de {m.Cliente} a la venta #{m.VentaId}",
            MotivoMovimientoCaja.PagoPedido => $"Pago a {m.Proveedor} del pedido #{m.PedidoId}",
            MotivoMovimientoCaja.Vale => $"Vale a {m.Vendedor}",
            MotivoMovimientoCaja.Comision => $"Comisión de {m.Vendedor}",
            MotivoMovimientoCaja.Devolucion => $"Devolución de la venta #{m.VentaId}",
            MotivoMovimientoCaja.Retiro => $"Retiro de {m.Vendedor}",
            MotivoMovimientoCaja.Reverso when m.VentaId is not null => $"Venta #{m.VentaId} anulada",
            MotivoMovimientoCaja.Reverso when m.Vendedor is not null => $"Retiro de {m.Vendedor} anulado",
            MotivoMovimientoCaja.Reverso => $"Planilla de ruta del {Dia(m.FechaPlanilla)} reabierta",
            _ => m.Motivo.ToString()
        };
    }

    private static string Dia(DateOnly? fecha) => fecha is { } dia ? Formatos.Dia(dia) : string.Empty;

    /// <summary>Lo que hace falta para escribir el concepto de un movimiento.</summary>
    public sealed record DatosConcepto(
        TipoMovimientoCaja Tipo, MotivoMovimientoCaja Motivo, string? Categoria, int? VentaId, DateOnly? FechaPlanilla,
        string? CajaRelacionada, string? Cliente, int? PedidoId, string? Proveedor, string? Vendedor);
}
