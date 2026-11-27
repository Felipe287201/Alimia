using Alimia.Api.Data;
using Alimia.Api.Excepciones;
using Alimia.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Alimia.Api.Servicios.PuntoVenta;

/// <summary>
/// Mostrador con pistola e impresora POS. No repite reglas: vender es una venta de Ventas (descuenta el inventario y
/// entra sola a Caja) y devolver es una devolución de Ventas. Aquí solo se busca la prenda por lo que lee la pistola,
/// se crea la prenda con su código de barras y se arman el tiquete y el resumen. La tabla y las etiquetas: InventarioPrendasServicio.
/// </summary>
public class PuntoVentaServicio : IPuntoVentaServicio
{
    private const int CoincidenciasMaximas = 8;
    private const int DiasResumen = 7;
    private const int MasVendidasResumen = 5;

    private readonly AlimiaDbContext _contexto;
    private readonly IVentaServicio _ventas;
    private readonly ICajaVentas _caja;
    private readonly IProductoServicio _productos;
    /// <summary>Las prendas se cuentan por unidad.</summary>
    private const string Unidad = "und";

    public PuntoVentaServicio(AlimiaDbContext contexto, IVentaServicio ventas, ICajaVentas caja, IProductoServicio productos)
    {
        _productos = productos;
        _contexto = contexto;
        _ventas = ventas;
        _caja = caja;
    }

    /// <summary>Primero el código exacto (lo que lee la pistola o el código del Inventario); si no, por nombre.</summary>
    public async Task<BusquedaPrendaDto> BuscarAsync(string texto, bool paraVender, CancellationToken cancelacion)
    {
        var limpio = texto.Trim();
        if (limpio.Length == 0) throw new ReglaNegocioException("Escanea la etiqueta o escribe el nombre de la prenda.");
        var activas = _contexto.Productos.AsNoTracking().Where(p => p.Activo);
        var codigo = limpio.ToUpperInvariant();
        var prendas = await Prendas(activas.Where(p => p.CodigoBarras == limpio || p.Codigo == codigo)).ToListAsync(cancelacion);
        if (prendas.Count == 0)
            prendas = await Prendas(activas.Where(p => p.Nombre.Contains(limpio)).OrderBy(p => p.Nombre).Take(CoincidenciasMaximas))
                .ToListAsync(cancelacion);

        if (paraVender && prendas is [var prenda])
        {
            if (prenda.PrecioVenta is null)
                throw new ReglaNegocioException($"«{prenda.Nombre}» no tiene precio de venta. Pónselo en Inventario.");
            if (prenda.StockActual <= 0)
                throw new ReglaNegocioException($"No quedan «{prenda.Nombre}» en el inventario.");
        }
        return new BusquedaPrendaDto(limpio, prendas);
    }

    private static IQueryable<PrendaDto> Prendas(IQueryable<Producto> consulta) =>
        consulta.Select(p => new PrendaDto(p.Id, p.Codigo, p.CodigoBarras, Tallas.ConNombre(p.Nombre, p.Talla), p.Categoria!.Nombre, p.PrecioVenta,
            p.StockActual, p.UnidadMedida!.Abreviatura));

    /// <summary>
    /// Venta sin cliente a precio de venta. Ventas valida existencias y precios, y la pasa a Caja. Con Cambio, lo que el
    /// cliente devuelve de otro tiquete se descuenta de lo que paga.
    /// </summary>
    public async Task<VentaPuntoDto> VenderAsync(VenderDto datos)
    {
        // La misma prenda escaneada dos veces llega como dos líneas: se juntan.
        var lineas = datos.Lineas.GroupBy(l => l.ProductoId)
            .Select(g => new LineaInsumoVentaDto { ProductoId = g.Key, Cantidad = g.Sum(l => l.Cantidad) }).ToList();
        var nueva = new RegistrarVentaDto
        {
            FormaPago = datos.FormaPago == FormaPago.Credito
                ? throw new ReglaNegocioException("En el punto de venta no se vende a crédito.")
                : datos.FormaPago,
            CuentaId = datos.CuentaId,
            Insumos = lineas,
            VendedorId = datos.VendedorId,
            Descuento = datos.Descuento
        };
        var venta = datos.Cambio is { } cambio ? await _ventas.CambiarAsync(cambio, nueva) : await _ventas.RegistrarAsync(nueva);
        return new VentaPuntoDto(venta.Id);
    }

    public Task<VentaParaDevolverDto> ParaDevolverAsync(int ventaId, CancellationToken cancelacion) =>
        _ventas.ParaDevolverAsync(ventaId, cancelacion);

    public Task<DevolucionRegistradaDto> DevolverAsync(DevolverVentaDto datos) => _ventas.DevolverAsync(datos);

    /// <summary>
    /// Se crea como un insumo del Inventario (las mismas reglas), por unidad, con lo que llegó como existencia inicial.
    /// Su código es el mismo de barras, así se reconoce igual si se escribe a mano.
    /// </summary>
    public async Task<PrendaCreadaDto> CrearPrendaAsync(PrendaNuevaDto datos)
    {
        var codigo = Ean13.Siguiente(await CodigosBarras.MayorAsync(_contexto));
        var prenda = await _productos.CrearAsync(new ProductoCrearDto
        {
            Codigo = codigo,
            Nombre = datos.Nombre,
            CategoriaId = await Categorias.IdAsync(_contexto, datos.Categoria),
            UnidadMedidaId = await _contexto.UnidadesMedida.Where(u => u.Abreviatura == Unidad).Select(u => u.Id).FirstAsync(),
            PrecioCompra = datos.Costo ?? 0,
            PrecioVenta = datos.PrecioVenta,
            CantidadInicial = datos.Cantidad
        });
        var producto = await _contexto.Productos.FirstAsync(p => p.Id == prenda.Id);
        producto.CodigoBarras = codigo;
        producto.Talla = Tallas.Limpiar(datos.Talla);
        await _contexto.SaveChangesAsync();
        return new PrendaCreadaDto(prenda.Id, datos.Cantidad);
    }

    public async Task<IReadOnlyList<string>> ListarCategoriasAsync(CancellationToken cancelacion) =>
        await _contexto.Categorias.AsNoTracking().Where(c => c.Activo).OrderBy(c => c.Nombre).Select(c => c.Nombre).ToListAsync(cancelacion);

    public async Task<TiqueteDto> TiqueteAsync(int ventaId, decimal? recibido, CancellationToken cancelacion)
    {
        var venta = await _ventas.ObtenerTiqueteAsync(ventaId, cancelacion);
        var empresa = await NombreEmpresaAsync();
        return new TiqueteDto(empresa.Nombre, empresa.Nit, venta, recibido);
    }

    /// <summary>Solo ventas no anuladas. Los días sin ventas también salen (en cero) para que la gráfica no salte.</summary>
    public async Task<ResumenPuntoDto> ResumenAsync(CancellationToken cancelacion)
    {
        var hoy = DateTime.Today;
        var desde = hoy.AddDays(1 - DiasResumen);
        var inicioMes = new DateTime(hoy.Year, hoy.Month, 1);
        var ventas = _contexto.Ventas.AsNoTracking().Where(v => !v.Anulada);

        var porDia = await ventas.Where(v => v.FechaVenta >= desde)
            .GroupBy(v => v.FechaVenta.Date)
            .Select(g => new { Dia = g.Key, Total = g.Sum(v => v.Total) })
            .ToDictionaryAsync(d => d.Dia, d => d.Total, cancelacion);
        var dias = Enumerable.Range(0, DiasResumen).Select(i => desde.AddDays(i))
            .Select(d => new VentaDiaDto(DateOnly.FromDateTime(d), porDia.GetValueOrDefault(d))).ToList();

        var masVendidas = await _contexto.VentasProductos.AsNoTracking()
            .Where(l => !l.Venta!.Anulada && l.Venta.FechaVenta >= inicioMes)
            .GroupBy(l => new { l.Producto!.Nombre, l.Producto.Talla })
            .Select(g => new { g.Key.Nombre, g.Key.Talla, Unidades = g.Sum(l => l.Cantidad - l.CantidadDevuelta) })
            .Where(m => m.Unidades > 0)
            .OrderByDescending(m => m.Unidades)
            .Take(MasVendidasResumen)
            .Select(m => new MasVendidaDto(Tallas.ConNombre(m.Nombre, m.Talla), m.Unidades))
            .ToListAsync(cancelacion);

        var totalMes = await ventas.Where(v => v.FechaVenta >= inicioMes).SumAsync(v => v.Total, cancelacion);
        return new ResumenPuntoDto(dias, masVendidas, porDia.GetValueOrDefault(hoy), totalMes,
            await VentasVendedoresAsync(DateOnly.FromDateTime(hoy), cancelacion));
    }

    /// <summary>Para pagarle a cada persona por día: lo que vendió ese día, de mayor a menor (quien no vendió no sale).</summary>
    public async Task<VentasVendedoresDto> VentasVendedoresAsync(DateOnly dia, CancellationToken cancelacion)
    {
        var desde = dia.ToDateTime(TimeOnly.MinValue);
        var hasta = desde.AddDays(1);
        var vendedores = await _contexto.Ventas.AsNoTracking()
            .Where(v => !v.Anulada && v.FechaVenta >= desde && v.FechaVenta < hasta)
            .GroupBy(v => new { v.UsuarioVendedorId, v.Vendedor!.Nombres, v.Vendedor.Apellidos })
            .Select(g => new { g.Key.Nombres, g.Key.Apellidos, Total = g.Sum(v => v.Total) })
            .Where(g => g.Total > 0)
            .OrderByDescending(g => g.Total)
            .ToListAsync(cancelacion);
        return new VentasVendedoresDto(dia, vendedores.Select(v => new VendedorDiaDto($"{v.Nombres} {v.Apellidos}".Trim(), v.Total)).ToList());
    }

    public Task<IReadOnlyList<CajaOpcionDto>> ListarCuentasAsync(CancellationToken cancelacion) => _caja.ListarCuentasAsync(cancelacion);

    public Task<IReadOnlyList<OpcionVendedorDto>> ListarVendedoresAsync(CancellationToken cancelacion) => _ventas.ListarVendedoresAsync(cancelacion);

    private async Task<(string Nombre, string? Nit)> NombreEmpresaAsync()
    {
        var empresaId = _contexto.EmpresaActual;
        var empresa = await _contexto.Empresas.AsNoTracking().Where(e => e.Id == empresaId)
                          .Select(e => new { e.Nombre, e.Nit }).FirstOrDefaultAsync()
                      ?? throw new ReglaNegocioException("Primero entra a una empresa desde «Empresas».");
        return (empresa.Nombre, empresa.Nit);
    }
}
