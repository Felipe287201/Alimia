using Alimia.Api.Data;
using Alimia.Api.Excepciones;
using Alimia.Api.Models;
using Alimia.Api.Views.Ayudantes;
using Microsoft.EntityFrameworkCore;

namespace Alimia.Api.Servicios.Cajas;

/// <summary>
/// Lo que las ventas mueven en la caja, sin que nadie lo escriba. El efectivo entra a la caja de efectivo del vendedor
/// (sin caja propia, a la principal); transferencia y tarjeta, a la cuenta que elige el vendedor. La planilla de ruta
/// cerrada reparte su total: lo transferido a cada cuenta y el resto en efectivo; sus gastos de la ruta salen de la
/// caja del vendedor. Lo que el cliente devuelve sale de la caja (enlazado a su venta). Anular la venta o reabrir la
/// planilla reversa lo que aún queda en las mismas cajas. A crédito no mueve caja.
/// Solo agrega los movimientos: los guarda quien llama, en su mismo SaveChanges.
/// </summary>
public class CajaVentas : ICajaVentas
{
    private readonly AlimiaDbContext _contexto;
    private readonly AccesoCajas _acceso;

    public CajaVentas(AlimiaDbContext contexto, AccesoCajas acceso)
    {
        _contexto = contexto;
        _acceso = acceso;
    }

    public async Task<IReadOnlyList<CajaOpcionDto>> ListarCuentasAsync(CancellationToken cancelacion) =>
        await _contexto.Cajas.AsNoTracking().Where(c => c.Activo && c.Tipo == TipoCaja.Cuenta).OrderBy(c => c.Nombre)
            .Select(c => new CajaOpcionDto(c.Id, c.Nombre)).ToListAsync(cancelacion);

    public async Task RegistrarVentaAsync(Venta venta, int? cuentaId)
    {
        if (venta.FormaPago == FormaPago.Credito || venta.Total <= 0) return;
        var cajaId = await CajaDeCobroAsync(venta.FormaPago, venta.UsuarioVendedorId, cuentaId);
        _contexto.MovimientosCaja.Add(Nuevo(cajaId, TipoMovimientoCaja.Ingreso, MotivoMovimientoCaja.Venta, venta.Total, m => m.Venta = venta));
    }

    public async Task DevolverPlataAsync(Venta venta, decimal valor)
    {
        var cajaId = venta.FormaPago == FormaPago.Efectivo
            ? await CajaEfectivoAsync(_acceso.UsuarioId)
            : await _contexto.MovimientosCaja.Where(m => m.VentaId == venta.Id && m.Motivo == MotivoMovimientoCaja.Venta)
                .Select(m => m.CajaId).FirstAsync();
        AgregarDevolucion(cajaId, venta, valor);
    }

    public async Task DevolverEnCambioAsync(Venta venta, decimal valor, FormaPago formaPago, int? cuentaId) =>
        AgregarDevolucion(await CajaDeCobroAsync(formaPago, _acceso.UsuarioId, cuentaId), venta, valor);

    private void AgregarDevolucion(int cajaId, Venta venta, decimal valor)
    {
        if (valor > 0)
            _contexto.MovimientosCaja.Add(Nuevo(cajaId, TipoMovimientoCaja.Egreso, MotivoMovimientoCaja.Devolucion, valor, m => m.VentaId = venta.Id));
    }

    /// <summary>Efectivo: la caja de quien cobra; transferencia o tarjeta: la cuenta elegida.</summary>
    private async Task<int> CajaDeCobroAsync(FormaPago formaPago, int usuarioId, int? cuentaId) =>
        formaPago == FormaPago.Efectivo ? await CajaEfectivoAsync(usuarioId) : await CuentaAsync(cuentaId);

    public async Task RegistrarPlanillaAsync(PlanillaRuta planilla, IReadOnlyList<PagoCuentaPlanillaDto> transferencias,
        IReadOnlyList<GastoRutaDto> gastos)
    {
        var transferido = transferencias.Sum(t => t.Valor);
        var gastado = gastos.Sum(g => g.Valor);
        if (transferido + gastado > planilla.Total)
            throw new ReglaNegocioException(
                $"Las transferencias y los gastos ({Formatos.Pesos(transferido + gastado)}) pasan del total de la planilla ({Formatos.Pesos(planilla.Total)}).");
        await ValidarCuentasAsync(transferencias.Select(t => t.CuentaId));
        await ValidarCategoriasGastoAsync(gastos.Select(g => g.CategoriaCajaId));

        Action<MovimientoCaja> enlazar = m => m.PlanillaRutaId = planilla.Id;
        var cajaEfectivo = await CajaEfectivoAsync(planilla.UsuarioVendedorId);
        var efectivo = planilla.Total - transferido;
        if (efectivo > 0)
            _contexto.MovimientosCaja.Add(Nuevo(cajaEfectivo, TipoMovimientoCaja.Ingreso, MotivoMovimientoCaja.Planilla, efectivo, enlazar));
        foreach (var t in transferencias)
            _contexto.MovimientosCaja.Add(Nuevo(t.CuentaId, TipoMovimientoCaja.Ingreso, MotivoMovimientoCaja.Planilla, t.Valor, enlazar));
        foreach (var g in gastos)
            _contexto.MovimientosCaja.Add(Nuevo(cajaEfectivo, TipoMovimientoCaja.Egreso, MotivoMovimientoCaja.Manual, g.Valor, m =>
            {
                enlazar(m);
                m.CategoriaCajaId = g.CategoriaCajaId;
                m.Descripcion = ReglasCaja.TextoOpcional(g.Descripcion);
            }));
    }

    private async Task ValidarCuentasAsync(IEnumerable<int> ids)
    {
        var distintas = ids.Distinct().ToList();
        if (distintas.Count == 0) return;
        if (await _contexto.Cajas.CountAsync(c => distintas.Contains(c.Id) && c.Activo && c.Tipo == TipoCaja.Cuenta) != distintas.Count)
            throw new ReglaNegocioException("Una de las cuentas ya no existe. Recarga la página y elige otra.");
    }

    private async Task ValidarCategoriasGastoAsync(IEnumerable<int> ids)
    {
        var distintas = ids.Distinct().ToList();
        if (distintas.Count == 0) return;
        if (await _contexto.CategoriasCaja.CountAsync(c => distintas.Contains(c.Id) && c.Activo
                && c.Clasificacion != ClasificacionCaja.Ingreso) != distintas.Count)
            throw new ReglaNegocioException("Una de las categorías de gasto ya no existe. Recarga la página y elige otra.");
    }

    public async Task<IReadOnlyList<DineroPlanillaDto>> DineroDePlanillaAsync(int planillaId, CancellationToken cancelacion)
    {
        var grupos = (await NetoPorCaja(_contexto.MovimientosCaja.AsNoTracking().Where(m => m.PlanillaRutaId == planillaId))
            .ToListAsync(cancelacion)).Where(g => g.Neto != 0).ToList();
        var cajas = await _contexto.Cajas.AsNoTracking().Where(c => grupos.Select(g => g.CajaId).Contains(c.Id))
            .ToDictionaryAsync(c => c.Id, c => $"{ReglasCaja.Nombre(c.Tipo)}: {c.Nombre}", cancelacion);
        var categorias = await _contexto.CategoriasCaja.AsNoTracking().Where(c => grupos.Select(g => g.CategoriaCajaId).Contains(c.Id))
            .ToDictionaryAsync(c => c.Id, c => c.Nombre, cancelacion);
        return grupos
            .Select(g => g.CategoriaCajaId is { } categoria
                ? new DineroPlanillaDto($"Gasto: {categorias[categoria]}", -g.Neto, true)
                : new DineroPlanillaDto(cajas[g.CajaId], g.Neto, false))
            .OrderBy(d => d.Gasto).ThenBy(d => d.Concepto).ToList();
    }

    public async Task ReversarVentaAsync(int ventaId) =>
        await ReversarAsync(_contexto.MovimientosCaja.Where(m => m.VentaId == ventaId), m => m.VentaId = ventaId);

    public async Task ReversarPlanillaAsync(int planillaId) =>
        await ReversarAsync(_contexto.MovimientosCaja.Where(m => m.PlanillaRutaId == planillaId), m => m.PlanillaRutaId = planillaId);

    /// <summary>
    /// Deja en cero lo que aún tiene cada caja de esa venta o planilla (lo que entró menos lo ya reversado). Los gastos
    /// se reversan por categoría, para que tampoco cuenten en Resultados.
    /// </summary>
    private async Task ReversarAsync(IQueryable<MovimientoCaja> movimientos, Action<MovimientoCaja> enlazar)
    {
        foreach (var g in (await NetoPorCaja(movimientos).ToListAsync()).Where(g => g.Neto != 0))
            _contexto.MovimientosCaja.Add(Nuevo(g.CajaId, g.Neto > 0 ? TipoMovimientoCaja.Egreso : TipoMovimientoCaja.Ingreso,
                MotivoMovimientoCaja.Reverso, Math.Abs(g.Neto), m =>
                {
                    enlazar(m);
                    m.CategoriaCajaId = g.CategoriaCajaId;
                }));
    }

    private static IQueryable<NetoCaja> NetoPorCaja(IQueryable<MovimientoCaja> movimientos) =>
        movimientos.GroupBy(m => new { m.CajaId, m.CategoriaCajaId })
            .Select(g => new NetoCaja(g.Key.CajaId, g.Key.CategoriaCajaId,
                g.Sum(m => m.Tipo == TipoMovimientoCaja.Ingreso ? m.Valor : -m.Valor)));

    private sealed record NetoCaja(int CajaId, int? CategoriaCajaId, decimal Neto);

    /// <summary>La caja de efectivo del vendedor; si no tiene, la principal.</summary>
    private async Task<int> CajaEfectivoAsync(int vendedorId) =>
        await _contexto.Cajas.Where(c => c.Activo && c.Tipo == TipoCaja.Efectivo && c.UsuarioResponsableId == vendedorId)
            .Select(c => (int?)c.Id).FirstOrDefaultAsync()
        ?? await PrincipalAsync();

    /// <summary>La cuenta elegida. Si no hay ninguna cuenta creada, entra a la principal.</summary>
    private async Task<int> CuentaAsync(int? cuentaId)
    {
        if (cuentaId is { } id)
            return await _contexto.Cajas.AnyAsync(c => c.Id == id && c.Activo && c.Tipo == TipoCaja.Cuenta)
                ? id
                : throw new ReglaNegocioException("Esa cuenta ya no existe. Recarga la página y elige otra.");
        if (await _contexto.Cajas.AnyAsync(c => c.Activo && c.Tipo == TipoCaja.Cuenta))
            throw new ReglaNegocioException("Elige a qué cuenta llegó la plata.");
        return await PrincipalAsync();
    }

    private async Task<int> PrincipalAsync() =>
        await _contexto.Cajas.Where(c => c.Activo && c.Principal).Select(c => (int?)c.Id).FirstOrDefaultAsync()
        ?? throw new ReglaNegocioException("No hay caja principal. Pídele al administrador que marque una en Caja.");

    private MovimientoCaja Nuevo(int cajaId, TipoMovimientoCaja tipo, MotivoMovimientoCaja motivo, decimal valor,
        Action<MovimientoCaja> enlazar)
    {
        var movimiento = new MovimientoCaja
        {
            CajaId = cajaId,
            Tipo = tipo,
            Motivo = motivo,
            Valor = valor,
            Fecha = DateOnly.FromDateTime(DateTime.Today),
            UsuarioRegistroId = _acceso.UsuarioId
        };
        enlazar(movimiento);
        return movimiento;
    }
}
