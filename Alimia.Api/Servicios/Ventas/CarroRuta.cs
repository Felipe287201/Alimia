using Alimia.Api.Data;
using Alimia.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Alimia.Api.Servicios.Ventas;

/// <summary>
/// Lo que lleva el vendedor en su planilla de ruta, para venderle a un cliente desde ahí: su planilla abierta de hoy y
/// lo que ya salió en ventas a clientes (sin anuladas). Lo usan las ventas y la planilla.
/// </summary>
public static class CarroRuta
{
    /// <summary>La planilla abierta de hoy del vendedor (null si no tiene).</summary>
    public static IQueryable<PlanillaRuta> AbiertaDeHoy(AlimiaDbContext contexto, int vendedorId)
    {
        var hoy = DateOnly.FromDateTime(DateTime.Today);
        return contexto.PlanillasRuta.Where(p => p.UsuarioVendedorId == vendedorId && p.Fecha == hoy && !p.Cerrada);
    }

    /// <summary>Por referencia, lo vendido a clientes desde esa planilla.</summary>
    public static async Task<Dictionary<int, decimal>> VendidoAClientesAsync(AlimiaDbContext contexto, int planillaId,
        CancellationToken cancelacion) =>
        await contexto.VentasReferencias.AsNoTracking()
            .Where(l => l.Venta!.PlanillaRutaId == planillaId && !l.Venta.Anulada)
            .GroupBy(l => l.ReferenciaId).Select(g => new { g.Key, Cantidad = g.Sum(l => l.Cantidad) })
            .ToDictionaryAsync(x => x.Key, x => x.Cantidad, cancelacion);

    /// <summary>Lo que le queda para vender de una línea: lo que llevó menos lo ya vendido a clientes.</summary>
    public static decimal PorVender(PlanillaRutaReferencia linea, IReadOnlyDictionary<int, decimal> vendidoAClientes) =>
        ReglasPlanillaRuta.Disponible(linea) - vendidoAClientes.GetValueOrDefault(linea.ReferenciaId);
}
