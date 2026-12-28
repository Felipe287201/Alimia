using Alimia.Api.Data;
using Alimia.Api.Excepciones;
using Alimia.Api.Models;
using Alimia.Api.Views.Ayudantes;
using Microsoft.EntityFrameworkCore;

namespace Alimia.Api.Servicios.Cajas;

/// <summary>
/// Lo que las ventas mueven en la caja, sin que nadie lo escriba. El efectivo entra a la caja de efectivo del vendedor
/// (sin caja propia, a la principal); transferencia y tarjeta, a la cuenta que elige el vendedor; si pagó con varias, cada
/// parte es un movimiento. La planilla de ruta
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

    public async Task RegistrarVentaAsync(Venta venta, int? cuentaId, IReadOnlyList<PagoVentaDto> pagos)
    {
        if (pagos.Count > 0) ValidarPagos(pagos, venta.Total);
        if (venta.FormaPago == FormaPago.Credito || venta.Total <= 0) return;
        if (pagos.Count == 0) pagos = [new PagoVentaDto { FormaPago = venta.FormaPago, Valor = venta.Total, CuentaId = cuentaId }];
        foreach (var pago in pagos)
        {
            var cajaId = await CajaDeCobroAsync(pago.FormaPago, venta.UsuarioVendedorId, pago.CuentaId);
            _contexto.MovimientosCaja.Add(Nuevo(cajaId, TipoMovimientoCaja.Ingreso, MotivoMovimientoCaja.Venta, pago.Valor, m =>
            {
                m.Venta = venta;
                m.FormaPago = pago.FormaPago;
            }));
        }
    }

    private static void ValidarPagos(IReadOnlyList<PagoVentaDto> pagos, decimal total)
    {
        if (pagos.Any(p => p.FormaPago == FormaPago.Credito))
            throw new ReglaNegocioException("Una parte de la venta no puede quedar a crédito.");
        if (pagos.Select(p => p.FormaPago).Distinct().Count() != pagos.Count)
            throw new ReglaNegocioException("Una forma de pago está repetida.");
        var suma = pagos.Sum(p => p.Valor);
        if (suma != total)
            throw new ReglaNegocioException($"Lo que pagó con cada forma suma {Formatos.Pesos(suma)} y la venta es de {Formatos.Pesos(total)}.");
    }

    public async Task<IReadOnlyDictionary<int, IReadOnlyList<PagoDto>>> PagosAsync(IReadOnlyCollection<int> ventaIds, CancellationToken cancelacion)
    {
        var pagos = await _contexto.MovimientosCaja.AsNoTracking()
            .Where(m => m.VentaId != null && ventaIds.Contains(m.VentaId.Value)
                        && (m.Motivo == MotivoMovimientoCaja.Venta || m.Motivo == MotivoMovimientoCaja.Devolucion))
            .GroupBy(m => new { VentaId = m.VentaId!.Value, FormaPago = m.FormaPago ?? m.Venta!.FormaPago })
            .Select(g => new
            {
                g.Key.VentaId, g.Key.FormaPago,
                Valor = g.Sum(m => m.Tipo == TipoMovimientoCaja.Ingreso ? m.Valor : -m.Valor)
            })
            .ToListAsync(cancelacion);
        return pagos.Where(p => p.Valor > 0).GroupBy(p => p.VentaId).ToDictionary(g => g.Key,
            g => (IReadOnlyList<PagoDto>)g.OrderBy(p => p.FormaPago).Select(p => new PagoDto(p.FormaPago, p.Valor)).ToList());
    }

    public async Task<IReadOnlyList<PagoDto>> DevolverPlataAsync(Venta venta, decimal valor)
    {
        if (valor <= 0) return [new PagoDto(venta.FormaPago, 0)];
        // El movimiento queda en el tiquete que de verdad se pagó: así el cierre lo resta de la forma de pago correcta.
        var pagada = venta;
        var entradas = await EntradasAsync(pagada);
        while (entradas.Count == 0 && pagada.FormaPago != FormaPago.Efectivo && pagada.CambioDeVentaId is { } origenId)
        {
            pagada = await _contexto.Ventas.FirstAsync(v => v.Id == origenId);
            entradas = await EntradasAsync(pagada);
        }
        if (entradas.Count == 0) entradas = [new EntradaVenta(pagada.FormaPago, null, valor)];

        var ventaId = pagada.Id;
        var devueltos = Repartir(entradas, valor);
        foreach (var (entrada, parte) in devueltos)
        {
            var cajaId = entrada.FormaPago == FormaPago.Efectivo ? null : entrada.CajaId;
            _contexto.MovimientosCaja.Add(Nuevo(cajaId ?? await CajaEfectivoAsync(_acceso.UsuarioId), TipoMovimientoCaja.Egreso,
                MotivoMovimientoCaja.Devolucion, parte, m =>
                {
                    m.VentaId = ventaId;
                    m.FormaPago = entrada.FormaPago;
                }));
        }
        return devueltos.Select(d => new PagoDto(d.Entrada.FormaPago, d.Valor)).ToList();
    }

    /// <summary>Con qué se pagó la venta, a qué caja entró cada parte y cuánto queda de ella sin devolver (el efectivo, primero).</summary>
    private async Task<List<EntradaVenta>> EntradasAsync(Venta venta)
    {
        var movimientos = await _contexto.MovimientosCaja.AsNoTracking()
            .Where(m => m.VentaId == venta.Id && (m.Motivo == MotivoMovimientoCaja.Venta || m.Motivo == MotivoMovimientoCaja.Devolucion))
            .Select(m => new { m.Motivo, m.CajaId, m.Valor, FormaPago = m.FormaPago ?? venta.FormaPago })
            .ToListAsync();
        return movimientos.Where(m => m.Motivo == MotivoMovimientoCaja.Venta).OrderBy(m => m.FormaPago)
            .Select(m => new EntradaVenta(m.FormaPago, m.CajaId, m.Valor - movimientos
                .Where(d => d.Motivo == MotivoMovimientoCaja.Devolucion && d.FormaPago == m.FormaPago).Sum(d => d.Valor)))
            .ToList();
    }

    /// <summary>
    /// Saca el valor de lo que queda en cada parte, en orden. Lo que pase de lo pagado (un cambio devuelto: el resto se
    /// pagó en el tiquete original) sale por la primera.
    /// </summary>
    private static List<(EntradaVenta Entrada, decimal Valor)> Repartir(IReadOnlyList<EntradaVenta> entradas, decimal valor)
    {
        var partes = new decimal[entradas.Count];
        var falta = valor;
        for (var i = 0; i < partes.Length; i++)
        {
            partes[i] = Math.Clamp(entradas[i].Queda, 0, falta);
            falta -= partes[i];
        }
        partes[0] += falta;
        return entradas.Zip(partes).Where(p => p.Second > 0).ToList();
    }

    private sealed record EntradaVenta(FormaPago FormaPago, int? CajaId, decimal Queda);

    /// <summary>Efectivo: la caja de quien cobra; transferencia o tarjeta: la cuenta elegida.</summary>
    private async Task<int> CajaDeCobroAsync(FormaPago formaPago, int usuarioId, int? cuentaId) =>
        formaPago == FormaPago.Efectivo ? await CajaEfectivoAsync(usuarioId) : await CuentaAsync(cuentaId, "Elige a qué cuenta llegó la plata.");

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

    public async Task RegistrarRetiroAsync(RetirarCajaDto datos)
    {
        var cajaId = datos.FormaPago == FormaPago.Efectivo
            ? await CajaEfectivoAsync(_acceso.UsuarioId)
            : await CuentaAsync(datos.CuentaId, "Elige de qué cuenta sale la plata.");
        _contexto.MovimientosCaja.Add(Nuevo(cajaId, TipoMovimientoCaja.Egreso, MotivoMovimientoCaja.Retiro, datos.Valor, m =>
        {
            m.FormaPago = datos.FormaPago;
            m.UsuarioVendedorId = datos.PersonaId;
            m.Descripcion = datos.Motivo.Trim();
        }));
    }

    public void AnularRetiro(MovimientoCaja retiro, string motivo) =>
        _contexto.MovimientosCaja.Add(Nuevo(retiro.CajaId, TipoMovimientoCaja.Ingreso, MotivoMovimientoCaja.Reverso, retiro.Valor, m =>
        {
            m.MovimientoAnuladoId = retiro.Id;
            m.FormaPago = retiro.FormaPago;
            m.UsuarioVendedorId = retiro.UsuarioVendedorId;
            m.Descripcion = motivo.Trim();
        }));

    public async Task ReversarVentaAsync(int ventaId) =>
        await ReversarAsync(_contexto.MovimientosCaja.Where(m => m.VentaId == ventaId), m => m.VentaId = ventaId);

    public async Task ReversarPlanillaAsync(int planillaId) =>
        await ReversarAsync(_contexto.MovimientosCaja.Where(m => m.PlanillaRutaId == planillaId), m => m.PlanillaRutaId = planillaId);

    /// <summary>
    /// Deja en cero lo que aún tiene cada caja de esa venta o planilla (lo que entró menos lo ya reversado). Los gastos
    /// se reversan por categoría, para que tampoco cuenten en Resultados, y las ventas por forma de pago, para el cierre de caja.
    /// </summary>
    private async Task ReversarAsync(IQueryable<MovimientoCaja> movimientos, Action<MovimientoCaja> enlazar)
    {
        foreach (var g in (await NetoPorCaja(movimientos).ToListAsync()).Where(g => g.Neto != 0))
            _contexto.MovimientosCaja.Add(Nuevo(g.CajaId, g.Neto > 0 ? TipoMovimientoCaja.Egreso : TipoMovimientoCaja.Ingreso,
                MotivoMovimientoCaja.Reverso, Math.Abs(g.Neto), m =>
                {
                    enlazar(m);
                    m.CategoriaCajaId = g.CategoriaCajaId;
                    m.FormaPago = g.FormaPago;
                }));
    }

    private static IQueryable<NetoCaja> NetoPorCaja(IQueryable<MovimientoCaja> movimientos) =>
        movimientos.GroupBy(m => new { m.CajaId, m.CategoriaCajaId, FormaPago = m.FormaPago ?? (FormaPago?)m.Venta!.FormaPago })
            .Select(g => new NetoCaja(g.Key.CajaId, g.Key.CategoriaCajaId, g.Key.FormaPago,
                g.Sum(m => m.Tipo == TipoMovimientoCaja.Ingreso ? m.Valor : -m.Valor)));

    private sealed record NetoCaja(int CajaId, int? CategoriaCajaId, FormaPago? FormaPago, decimal Neto);

    /// <summary>La caja de efectivo del vendedor; si no tiene, la principal.</summary>
    private async Task<int> CajaEfectivoAsync(int vendedorId) =>
        await _contexto.Cajas.Where(c => c.Activo && c.Tipo == TipoCaja.Efectivo && c.UsuarioResponsableId == vendedorId)
            .Select(c => (int?)c.Id).FirstOrDefaultAsync()
        ?? await PrincipalAsync();

    /// <summary>La cuenta elegida. Si no hay ninguna cuenta creada, la principal.</summary>
    private async Task<int> CuentaAsync(int? cuentaId, string siFalta)
    {
        if (cuentaId is { } id)
            return await _contexto.Cajas.AnyAsync(c => c.Id == id && c.Activo && c.Tipo == TipoCaja.Cuenta)
                ? id
                : throw new ReglaNegocioException("Esa cuenta ya no existe. Recarga la página y elige otra.");
        if (await _contexto.Cajas.AnyAsync(c => c.Activo && c.Tipo == TipoCaja.Cuenta))
            throw new ReglaNegocioException(siFalta);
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
