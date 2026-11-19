using Alimia.Api.Data;
using Alimia.Api.Excepciones;
using Alimia.Api.Models;
using Alimia.Api.Views.Ayudantes;
using Microsoft.EntityFrameworkCore;

namespace Alimia.Api.Servicios.Cajas;

/// <summary>
/// Cuentas por cobrar y por pagar. Por cobrar: cada venta a crédito no anulada debe su total menos sus abonos; el abono
/// entra a una caja. Por pagar: cada pedido recibido (desde que existe Caja) debe su valor menos lo pagado; el pago
/// sale de una caja que la persona ve y no puede pasar de lo que hay en ella. Lo usa quien tiene la opción Caja.
/// </summary>
public class CuentaServicio : ICuentaServicio
{
    private const string RecursoCaja = "La caja";
    private const int CuentasPorPagina = 15;

    private readonly AlimiaDbContext _contexto;
    private readonly AccesoCajas _acceso;

    public CuentaServicio(AlimiaDbContext contexto, AccesoCajas acceso)
    {
        _contexto = contexto;
        _acceso = acceso;
    }

    // ---------------------------------------------------------------- Por cobrar
    /// <summary>Ventas a crédito no anuladas que aún se deben, con lo abonado (se filtra y ordena en la base).</summary>
    private IQueryable<FilaCobro> PorCobrar() => _contexto.Ventas.AsNoTracking()
        .Where(v => v.FormaPago == FormaPago.Credito && !v.Anulada)
        .Select(v => new FilaCobro
        {
            VentaId = v.Id,
            FechaVenta = v.FechaVenta,
            Cliente = v.Cliente!.Nombre,
            Vendedor = v.Vendedor!.Nombres + " " + v.Vendedor.Apellidos,
            Total = v.Total,
            Abonado = _contexto.MovimientosCaja.Where(m => m.VentaId == v.Id && m.Motivo == MotivoMovimientoCaja.Abono).Sum(m => m.Valor)
        })
        .Where(f => f.Total > f.Abonado);

    private static IQueryable<CuentaCobrarDto> ADto(IQueryable<FilaCobro> filas) =>
        filas.Select(f => new CuentaCobrarDto(f.VentaId, f.FechaVenta, f.Cliente, f.Vendedor, f.Total, f.Abonado));

    public async Task<CuentasDto<CuentaCobrarDto>> ListarPorCobrarAsync(int pagina, CancellationToken cancelacion)
    {
        var filas = PorCobrar();
        var total = await filas.SumAsync(f => f.Total - f.Abonado, cancelacion);
        return new CuentasDto<CuentaCobrarDto>(
            await PaginarAsync(filas.OrderBy(f => f.Cliente).ThenBy(f => f.FechaVenta), ADto, pagina, cancelacion), total);
    }

    public async Task<CuentaCobrarDto> ObtenerPorCobrarAsync(int ventaId, CancellationToken cancelacion) =>
        await ADto(PorCobrar().Where(f => f.VentaId == ventaId)).FirstOrDefaultAsync(cancelacion)
        ?? throw new ConflictoException($"La venta #{ventaId} no se debe: está pagada, anulada o no es a crédito.");

    /// <summary>Las cajas que ve y todas las cuentas activas.</summary>
    private IQueryable<Caja> CajasAbono()
    {
        var visibles = _acceso.Visibles().Select(c => c.Id);
        return _contexto.Cajas.Where(c => c.Activo && (c.Tipo == TipoCaja.Cuenta || visibles.Contains(c.Id)));
    }

    public async Task<IReadOnlyList<CajaDto>> ListarCajasAbonoAsync(CancellationToken cancelacion) =>
        await _acceso.Proyectar(CajasAbono()).ToListAsync(cancelacion);

    public async Task<decimal> AbonarAsync(int ventaId, PagoCuentaDto datos)
    {
        var cuenta = await ObtenerPorCobrarAsync(ventaId, CancellationToken.None);
        if (datos.Valor > cuenta.Debe)
            throw new ReglaNegocioException($"{cuenta.Cliente} debe {Formatos.Pesos(cuenta.Debe)} de esta venta: el abono no puede pasar de eso.");
        if (!await CajasAbono().AnyAsync(c => c.Id == datos.CajaId))
            throw new RecursoNoEncontradoException(RecursoCaja, datos.CajaId);

        _contexto.MovimientosCaja.Add(Movimiento(datos, TipoMovimientoCaja.Ingreso, MotivoMovimientoCaja.Abono, m => m.VentaId = ventaId));
        await _contexto.SaveChangesAsync();
        return cuenta.Debe - datos.Valor;
    }

    // ---------------------------------------------------------------- Por pagar
    /// <summary>Pedidos recibidos que aún se le deben al proveedor, con lo pagado (se filtra y ordena en la base).</summary>
    private IQueryable<FilaPago> PorPagar() => _contexto.Pedidos.AsNoTracking()
        .Where(p => p.PorPagar && p.Estado == EstadoPedido.Recibido)
        .Select(p => new FilaPago
        {
            PedidoId = p.Id,
            FechaRecepcion = p.FechaRecepcion ?? p.FechaPedido,
            Proveedor = p.Proveedor!.Nombre,
            Insumo = p.Producto!.Nombre,
            Valor = p.ValorTotal ?? 0,
            Pagado = _contexto.MovimientosCaja.Where(m => m.PedidoId == p.Id && m.Motivo == MotivoMovimientoCaja.PagoPedido).Sum(m => m.Valor)
        })
        .Where(f => f.Valor > f.Pagado);

    private static IQueryable<CuentaPagarDto> ADto(IQueryable<FilaPago> filas) =>
        filas.Select(f => new CuentaPagarDto(f.PedidoId, f.FechaRecepcion, f.Proveedor, f.Insumo, f.Valor, f.Pagado));

    public async Task<CuentasDto<CuentaPagarDto>> ListarPorPagarAsync(int pagina, CancellationToken cancelacion)
    {
        var filas = PorPagar();
        var total = await filas.SumAsync(f => f.Valor - f.Pagado, cancelacion);
        return new CuentasDto<CuentaPagarDto>(
            await PaginarAsync(filas.OrderBy(f => f.Proveedor).ThenBy(f => f.FechaRecepcion), ADto, pagina, cancelacion), total);
    }

    public async Task<CuentaPagarDto> ObtenerPorPagarAsync(int pedidoId, CancellationToken cancelacion) =>
        await ADto(PorPagar().Where(f => f.PedidoId == pedidoId)).FirstOrDefaultAsync(cancelacion)
        ?? throw new ConflictoException($"El pedido #{pedidoId} no se debe: está pagado o no se ha recibido.");

    public async Task<decimal> PagarAsync(int pedidoId, PagoCuentaDto datos)
    {
        var cuenta = await ObtenerPorPagarAsync(pedidoId, CancellationToken.None);
        if (datos.Valor > cuenta.Debe)
            throw new ReglaNegocioException($"A {cuenta.Proveedor} se le deben {Formatos.Pesos(cuenta.Debe)} de este pedido: el pago no puede pasar de eso.");
        var caja = await _acceso.VisibleAsync(datos.CajaId);
        await _acceso.ValidarAlcanzaAsync(caja, datos.Valor);

        _contexto.MovimientosCaja.Add(Movimiento(datos, TipoMovimientoCaja.Egreso, MotivoMovimientoCaja.PagoPedido, m => m.PedidoId = pedidoId));
        await _contexto.SaveChangesAsync();
        return cuenta.Debe - datos.Valor;
    }

    // ---------------------------------------------------------------- Común
    private static async Task<PaginaResultado<TDto>> PaginarAsync<TEntidad, TDto>(IQueryable<TEntidad> consulta,
        Func<IQueryable<TEntidad>, IQueryable<TDto>> proyectar, int pagina, CancellationToken cancelacion)
    {
        var cantidad = await consulta.CountAsync(cancelacion);
        var paginas = Math.Max(1, (int)Math.Ceiling(cantidad / (double)CuentasPorPagina));
        var actual = Math.Clamp(pagina, 1, paginas);
        var elementos = await proyectar(consulta.Skip((actual - 1) * CuentasPorPagina).Take(CuentasPorPagina)).ToListAsync(cancelacion);
        return new PaginaResultado<TDto>(elementos, cantidad, actual, CuentasPorPagina);
    }

    private MovimientoCaja Movimiento(PagoCuentaDto datos, TipoMovimientoCaja tipo, MotivoMovimientoCaja motivo, Action<MovimientoCaja> enlazar)
    {
        var movimiento = new MovimientoCaja
        {
            CajaId = datos.CajaId,
            Tipo = tipo,
            Motivo = motivo,
            Valor = datos.Valor,
            Fecha = DateOnly.FromDateTime(DateTime.Today),
            Descripcion = ReglasCaja.TextoOpcional(datos.Descripcion),
            UsuarioRegistroId = _acceso.UsuarioId
        };
        enlazar(movimiento);
        return movimiento;
    }

    /// <summary>Fila intermedia: con propiedades (no constructor) para que la base pueda filtrar y ordenar por ellas.</summary>
    private sealed class FilaCobro
    {
        public int VentaId { get; init; }
        public DateTime FechaVenta { get; init; }
        public string Cliente { get; init; } = string.Empty;
        public string Vendedor { get; init; } = string.Empty;
        public decimal Total { get; init; }
        public decimal Abonado { get; init; }
    }

    private sealed class FilaPago
    {
        public int PedidoId { get; init; }
        public DateTime FechaRecepcion { get; init; }
        public string Proveedor { get; init; } = string.Empty;
        public string Insumo { get; init; } = string.Empty;
        public decimal Valor { get; init; }
        public decimal Pagado { get; init; }
    }
}
