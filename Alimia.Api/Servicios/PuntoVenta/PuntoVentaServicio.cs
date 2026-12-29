using Alimia.Api.Data;
using Alimia.Api.Excepciones;
using Alimia.Api.Models;
using Alimia.Api.Seguridad;
using Alimia.Api.Views.Ayudantes;
using Microsoft.EntityFrameworkCore;

namespace Alimia.Api.Servicios.PuntoVenta;

/// <summary>
/// Mostrador con pistola e impresora POS. No repite reglas: vender es una venta de Ventas (descuenta el inventario y
/// entra sola a Caja) y devolver es una devolución de Ventas. Aquí solo se busca la prenda por lo que lee la pistola,
/// se crea la prenda con su código de barras (o se le suma lo que vuelve a llegar) y se arman el tiquete y el resumen. La tabla y las etiquetas: InventarioPrendasServicio.
/// </summary>
public class PuntoVentaServicio : IPuntoVentaServicio
{
    private const int CoincidenciasMaximas = 8;
    private const int DiasResumen = 7;
    private const int MasVendidasResumen = 5;
    private const int ReferenciasPorPagina = 10;
    private const int IngresosPorPagina = 15;

    private readonly AlimiaDbContext _contexto;
    private readonly IVentaServicio _ventas;
    private readonly ICajaVentas _caja;
    private readonly IProductoServicio _productos;
    private readonly IHttpContextAccessor _http;
    /// <summary>Las prendas se cuentan por unidad.</summary>
    private const string Unidad = "und";
    private const string Recurso = "La prenda";

    public PuntoVentaServicio(AlimiaDbContext contexto, IVentaServicio ventas, ICajaVentas caja, IProductoServicio productos,
        IHttpContextAccessor http)
    {
        _productos = productos;
        _http = http;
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
        consulta.Select(p => new PrendaDto(p.Id, p.Codigo, p.CodigoBarras, Tallas.ConNombre(p.Nombre, p.Talla, p.Color), p.Categoria!.Nombre, p.PrecioVenta,
            p.StockActual, p.UnidadMedida!.Abreviatura));

    /// <summary>
    /// Venta sin cliente a precio de venta (o a más, si se cobra más por una prenda). Ventas valida existencias y precios, y la pasa a Caja. Con Cambio, lo que el
    /// cliente devuelve de otro tiquete se descuenta de lo que paga.
    /// </summary>
    public async Task<VentaPuntoDto> VenderAsync(VenderDto datos)
    {
        // La misma prenda escaneada dos veces llega como dos líneas: se juntan, al precio más alto que se le puso.
        var lineas = datos.Lineas.GroupBy(l => l.ProductoId)
            .Select(g => new LineaInsumoVentaDto { ProductoId = g.Key, Cantidad = g.Sum(l => l.Cantidad), Precio = g.Max(l => l.Precio) })
            .ToList();
        var nueva = new RegistrarVentaDto
        {
            FormaPago = datos.FormaPago == FormaPago.Credito
                ? throw new ReglaNegocioException("En el punto de venta no se vende a crédito.")
                : datos.FormaPago,
            CuentaId = datos.CuentaId,
            Pagos = datos.Pagos,
            Insumos = lineas,
            VendedorId = datos.VendedorId,
            Descuento = datos.Descuento,
            ClaveCobro = datos.Clave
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
        if (await BuscarExistenteAsync(datos.Nombre, datos.Talla, datos.Color, CancellationToken.None) is { } existente)
            throw new ConflictoException($"Ya existe «{existente.Nombre}». Súmale las unidades en vez de crearla otra vez.");
        var color = await ColoresTienda.ValidarAsync(_contexto, datos.Color);
        // La prenda y sus datos de tienda (talla, color, sección, código de barras) se guardan juntos o nada.
        await using var transaccion = await _contexto.Database.BeginTransactionAsync();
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
        producto.Seccion = datos.Seccion;
        producto.Color = color;
        await _contexto.SaveChangesAsync();
        await transaccion.CommitAsync();
        return new PrendaCreadaDto(prenda.Id, datos.Cantidad);
    }

    /// <summary>La prenda activa con el mismo nombre, talla y color, si ya existe (así no se crea otra fila con otro código).</summary>
    public async Task<PrendaExistenteDto?> BuscarExistenteAsync(string nombre, string? talla, string? color, CancellationToken cancelacion)
    {
        var limpio = nombre.Trim();
        var tallaLimpia = Tallas.Limpiar(talla);
        var colorLimpio = Colores.Limpiar(color);
        return await _contexto.Productos.AsNoTracking()
            .Where(p => p.Activo && p.Nombre == limpio && p.Talla == tallaLimpia && p.Color == colorLimpio)
            .Select(p => new PrendaExistenteDto(p.Id, Tallas.ConNombre(p.Nombre, p.Talla, p.Color), p.StockActual, p.PrecioVenta))
            .FirstOrDefaultAsync(cancelacion);
    }

    public async Task<PrendasExistentesDto> BuscarExistentesAsync(string? texto, CancellationToken cancelacion)
    {
        var consulta = _contexto.Productos.AsNoTracking().Where(p => p.Activo);
        // Del nombre y el color cuenta el comienzo de cada palabra: así «camisa m» deja la talla M y no todo lo que tiene una eme.
        foreach (var palabra in (texto ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var otraPalabra = $" {palabra}";
            consulta = consulta.Where(p => p.Nombre.StartsWith(palabra) || p.Nombre.Contains(otraPalabra)
                || p.Color!.StartsWith(palabra) || p.Color.Contains(otraPalabra)
                || p.Talla == palabra || p.Codigo == palabra || p.CodigoBarras == palabra);
        }
        var prendas = await consulta.OrderBy(p => p.Nombre).ThenBy(p => p.Color).ThenBy(p => p.Talla).Take(CoincidenciasMaximas)
            .Select(p => new PrendaExistenteDto(p.Id, Tallas.ConNombre(p.Nombre, p.Talla, p.Color), p.StockActual, p.PrecioVenta))
            .ToListAsync(cancelacion);
        return new PrendasExistentesDto(prendas, await consulta.CountAsync(cancelacion));
    }

    /// <summary>
    /// Consultar: cuántas hay de cada color de la prenda (mismo nombre y talla), para ver todas juntas. Vacío si la leída no tiene color.
    /// </summary>
    public async Task<IReadOnlyList<ColorPrendaDto>> ColoresAsync(int id, CancellationToken cancelacion)
    {
        var prenda = await _contexto.Productos.AsNoTracking().Where(p => p.Id == id)
            .Select(p => new { p.Nombre, p.Talla, p.Color }).FirstAsync(cancelacion);
        if (prenda.Color is null) return [];
        return await _contexto.Productos.AsNoTracking()
            .Where(p => p.Activo && p.Nombre == prenda.Nombre && p.Talla == prenda.Talla && p.Color != null)
            .OrderBy(p => p.Color)
            .Select(p => new ColorPrendaDto(p.Color!, _contexto.ColoresPrenda.Where(c => c.Nombre == p.Color).Select(c => c.Tono).FirstOrDefault(),
                p.StockActual))
            .ToListAsync(cancelacion);
    }

    /// <summary>
    /// Llegaron más de una prenda que ya existe: entran como compra a la misma prenda (mismo código y etiquetas). Con
    /// costo, el de la prenda queda en el promedio; con precio, cambia el de venta.
    /// </summary>
    public Task<ExistenciasPrendaDto> SumarUnidadesAsync(int id, SumarUnidadesDto datos) => Existencias.ReintentarAsync(_contexto, async () =>
    {
        var producto = await BuscarActivaAsync(id);
        if (datos.PrecioVenta is { } precio) producto.PrecioVenta = precio;
        return await GuardarMovimientoAsync(producto, ReglasInventario.RegistrarLlegada(producto, datos.Cantidad, fechaVencimiento: null,
            MotivoMovimiento.Compra, valorPagado: datos.Costo * datos.Cantidad));
    });

    /// <summary>
    /// Sale del historial de movimientos. Solo prendas del Punto de venta (las que tienen sección), no insumos de la planta. No
    /// cuenta lo que vuelve por devoluciones o ventas eliminadas: no es mercancía que llegó.
    /// </summary>
    public async Task<PrendasIngresadasDto> IngresadasAsync(DateOnly desde, DateOnly hasta, int pagina, CancellationToken cancelacion)
    {
        ExigirFechasEnOrden(desde, hasta);
        var inicio = desde.ToDateTime(TimeOnly.MinValue);
        var fin = hasta.ToDateTime(TimeOnly.MinValue).AddDays(1);
        var movimientos = _contexto.MovimientosInventario.AsNoTracking()
            .Where(m => m.FechaMovimiento >= inicio && m.FechaMovimiento < fin && m.Producto!.Seccion != null
                        && (m.Motivo == MotivoMovimiento.Inicial || m.Motivo == MotivoMovimiento.Compra || m.Motivo == MotivoMovimiento.Ajuste));
        var llegaron = await movimientos.Where(m => m.Motivo != MotivoMovimiento.Ajuste).SumAsync(m => m.Cantidad, cancelacion);
        var corregidas = await movimientos.Where(m => m.Motivo == MotivoMovimiento.Ajuste)
            .SumAsync(m => m.Tipo == TipoMovimiento.Salida ? -m.Cantidad : m.Cantidad, cancelacion);
        var total = await movimientos.CountAsync(cancelacion);
        var actual = Math.Max(pagina, 1);
        var filas = await movimientos.OrderByDescending(m => m.FechaMovimiento).ThenByDescending(m => m.Id)
            .Skip((actual - 1) * IngresosPorPagina).Take(IngresosPorPagina)
            .Select(m => new PrendaIngresadaDto(m.ProductoId, m.FechaMovimiento, Tallas.ConNombre(m.Producto!.Nombre, m.Producto.Talla, m.Producto.Color),
                m.Motivo, m.Tipo == TipoMovimiento.Salida ? -m.Cantidad : m.Cantidad,
                m.UsuarioRegistro!.Nombres + " " + m.UsuarioRegistro.Apellidos, m.Producto.StockActual, m.Producto.Activo))
            .ToListAsync(cancelacion);
        return new PrendasIngresadasDto(desde, hasta, new PaginaResultado<PrendaIngresadaDto>(filas, total, actual, IngresosPorPagina), llegaron, corregidas);
    }

    /// <summary>
    /// Sobran unidades (se escribió de más al registrar): se restan como ajuste, al costo de hoy, con quién lo hizo.
    /// No se puede quitar más de lo que hay.
    /// </summary>
    public Task<ExistenciasPrendaDto> QuitarUnidadesAsync(int id, QuitarUnidadesDto datos) => Existencias.ReintentarAsync(_contexto, async () =>
    {
        var producto = await BuscarActivaAsync(id);
        return await GuardarMovimientoAsync(producto, ReglasInventario.RegistrarRetiro(producto, datos.Cantidad, MotivoMovimiento.Ajuste));
    });

    /// <summary>
    /// El administrador escribe cuántas hay de verdad: «Hay» pasa a ese número y la diferencia queda como ajuste
    /// (entrada si faltaban, salida si sobraban), al costo de hoy, con quién lo hizo. Si es el mismo número no se guarda nada.
    /// </summary>
    public async Task<ExistenciasPrendaDto> CorregirExistenciasAsync(int id, CorregirExistenciasDto datos)
    {
        var producto = await BuscarActivaAsync(id);
        return ReglasInventario.RegistrarConteo(producto, datos.Hay) is { } movimiento
            ? await GuardarMovimientoAsync(producto, movimiento)
            : new ExistenciasPrendaDto(Tallas.ConNombre(producto.Nombre, producto.Talla, producto.Color), producto.StockActual);
    }

    private async Task<Producto> BuscarActivaAsync(int id) =>
        await _contexto.Productos.FirstOrDefaultAsync(p => p.Id == id && p.Activo) ?? throw new RecursoNoEncontradoException(Recurso, id);

    private async Task<ExistenciasPrendaDto> GuardarMovimientoAsync(Producto producto, MovimientoInventario movimiento)
    {
        movimiento.UsuarioRegistroId = (_http.HttpContext ?? throw new InvalidOperationException("Sin petición HTTP.")).User.UsuarioId();
        _contexto.MovimientosInventario.Add(movimiento);
        await _contexto.SaveChangesAsync();
        return new ExistenciasPrendaDto(Tallas.ConNombre(producto.Nombre, producto.Talla, producto.Color), producto.StockActual);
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
        var porDia = await _contexto.Ventas.AsNoTracking().Where(v => !v.Anulada && v.FechaVenta >= desde)
            .GroupBy(v => v.FechaVenta.Date)
            .Select(g => new { Dia = g.Key, Total = g.Sum(v => v.Total) })
            .ToDictionaryAsync(d => d.Dia, d => d.Total, cancelacion);
        var dias = Enumerable.Range(0, DiasResumen).Select(i => desde.AddDays(i))
            .Select(d => new VentaDiaDto(DateOnly.FromDateTime(d), porDia.GetValueOrDefault(d))).ToList();

        var dia = DateOnly.FromDateTime(hoy);
        return new ResumenPuntoDto(dias, await VendidoEntreAsync(dia, dia, cancelacion));
    }

    /// <summary>Solo ventas no anuladas, sin lo devuelto (el Total de la venta ya lo descuenta). Quien no vendió no sale.</summary>
    public async Task<VendidoPeriodoDto> VendidoEntreAsync(DateOnly desde, DateOnly hasta, CancellationToken cancelacion)
    {
        ExigirFechasEnOrden(desde, hasta);
        var inicio = desde.ToDateTime(TimeOnly.MinValue);
        var fin = hasta.ToDateTime(TimeOnly.MinValue).AddDays(1);

        var vendedores = await _contexto.Ventas.AsNoTracking()
            .Where(v => !v.Anulada && v.FechaVenta >= inicio && v.FechaVenta < fin)
            .GroupBy(v => new { v.UsuarioVendedorId, v.Vendedor!.Nombres, v.Vendedor.Apellidos })
            .Select(g => new { g.Key.Nombres, g.Key.Apellidos, Total = g.Sum(v => v.Total) })
            .Where(v => v.Total > 0)
            .OrderByDescending(v => v.Total)
            .Select(v => new VendedorPuntoDto(v.Nombres + " " + v.Apellidos, v.Total))
            .ToListAsync(cancelacion);

        var masVendidas = await _contexto.VentasProductos.AsNoTracking()
            .Where(l => !l.Venta!.Anulada && l.Venta.FechaVenta >= inicio && l.Venta.FechaVenta < fin)
            .GroupBy(l => new { l.Producto!.Nombre, l.Producto.Talla, l.Producto.Color })
            .Select(g => new { g.Key.Nombre, g.Key.Talla, g.Key.Color, Unidades = g.Sum(l => l.Cantidad - l.CantidadDevuelta) })
            .Where(m => m.Unidades > 0)
            .OrderByDescending(m => m.Unidades)
            .Take(MasVendidasResumen)
            .Select(m => new MasVendidaDto(Tallas.ConNombre(m.Nombre, m.Talla, m.Color), m.Unidades))
            .ToListAsync(cancelacion);
        return new VendidoPeriodoDto(desde, hasta, vendedores, masVendidas);
    }

    /// <summary>
    /// Lo que quedó vendido: sin ventas anuladas ni lo que el cliente devolvió (una prenda devuelta del todo no sale). Solo
    /// prendas del Punto de venta (las que tienen sección), no insumos de la planta.
    /// </summary>
    public async Task<PrendasDiaDto> PrendasDelDiaAsync(DateOnly dia, CancellationToken cancelacion)
    {
        var inicio = dia.ToDateTime(TimeOnly.MinValue);
        var fin = inicio.AddDays(1);
        var lineas = await _contexto.VentasProductos.AsNoTracking()
            .Where(l => !l.Venta!.Anulada && l.Venta.FechaVenta >= inicio && l.Venta.FechaVenta < fin && l.Seccion != null
                        && l.Cantidad > l.CantidadDevuelta)
            .OrderByDescending(l => l.Venta!.FechaVenta).ThenBy(l => l.Producto!.Nombre)
            .Select(l => new LineaVendida(
                new PrendaVendidaDto(l.VentaId, l.Venta!.FechaVenta, Tallas.ConNombre(l.Producto!.Nombre, l.Producto.Talla, l.Producto.Color),
                    l.Cantidad - l.CantidadDevuelta, l.PrecioUnitario, l.Venta.Vendedor!.Nombres + " " + l.Venta.Vendedor.Apellidos, 0),
                l.Venta.Descuento, l.Venta.Total,
                l.Venta.Insumos.Sum(i => i.Cantidad * i.PrecioUnitario) + l.Venta.Lineas.Sum(r => r.Cantidad * r.PrecioUnitario),
                l.Venta.CambioDeVentaId != null || _contexto.Ventas.Any(v => v.CambioDeVentaId == l.VentaId), l.Venta.FormaPago))
            .ToListAsync(cancelacion);
        var pagos = await _caja.PagosAsync(lineas.Select(l => l.Prenda.VentaId).Distinct().ToList(), cancelacion);
        var prendas = lineas.GroupBy(l => l.Prenda.VentaId).SelectMany(venta =>
        {
            var formas = FormasDe(pagos, venta.Key, venta.First().FormaPago);
            return ConDescuento(venta).Select(p => p with { Formas = formas });
        }).ToList();
        var (empresa, _) = await NombreEmpresaAsync();
        return new PrendasDiaDto(empresa, dia, prendas, await EliminadasAsync(inicio, fin, cancelacion));
    }

    /// <summary>
    /// Lo mismo que cuenta Ventas del día (sin anuladas ni lo devuelto), pero de una prenda en todas las fechas, o solo
    /// entre «desde» y «hasta» (incluidas; se puede dar una sola). También salen las prendas que ya se eliminaron del inventario: sus ventas se conservan.
    /// Se agrupa por referencia (el nombre, con todos sus colores y tallas) y se pagina por referencias: cada una trae todas sus ventas.
    /// </summary>
    public async Task<SalidasPrendaDto> SalidasDePrendaAsync(string texto, DateOnly? desde, DateOnly? hasta, int pagina, CancellationToken cancelacion)
    {
        var limpio = texto.Trim();
        if (limpio.Length == 0) throw new ReglaNegocioException("Escanea la etiqueta o escribe el nombre de la prenda.");
        ExigirFechasEnOrden(desde, hasta);
        var lineas = _contexto.VentasProductos.AsNoTracking()
            .Where(l => !l.Venta!.Anulada && l.Seccion != null && l.Cantidad > l.CantidadDevuelta
                        && (l.Producto!.CodigoBarras == limpio || l.Producto.Codigo == limpio || l.Producto.Nombre.Contains(limpio)));
        if (desde is { } primerDia)
        {
            var inicio = primerDia.ToDateTime(TimeOnly.MinValue);
            lineas = lineas.Where(l => l.Venta!.FechaVenta >= inicio);
        }
        if (hasta is { } ultimoDia)
        {
            var fin = ultimoDia.ToDateTime(TimeOnly.MinValue).AddDays(1);
            lineas = lineas.Where(l => l.Venta!.FechaVenta < fin);
        }
        var totales = lineas.GroupBy(l => l.Producto!.Nombre)
            .Select(g => new { Nombre = g.Key, Unidades = g.Sum(l => l.Cantidad - l.CantidadDevuelta) });
        var total = await totales.CountAsync(cancelacion);
        var actual = Math.Max(pagina, 1);
        var deLaPagina = await totales
            .OrderByDescending(r => r.Unidades).ThenBy(r => r.Nombre)
            .Skip((actual - 1) * ReferenciasPorPagina).Take(ReferenciasPorPagina)
            .ToListAsync(cancelacion);

        var nombres = deLaPagina.Select(r => r.Nombre).ToList();
        var ventas = await lineas.Where(l => nombres.Contains(l.Producto!.Nombre))
            .OrderByDescending(l => l.Venta!.FechaVenta).ThenByDescending(l => l.VentaId).ThenBy(l => l.ProductoId)
            .Select(l => new
            {
                l.Producto!.Nombre,
                Salida = new SalidaPrendaDto(l.VentaId, l.Venta!.FechaVenta, l.Producto.Color, l.Producto.Talla,
                    l.Cantidad - l.CantidadDevuelta, l.Venta.Vendedor!.Nombres + " " + l.Venta.Vendedor.Apellidos)
            })
            .ToListAsync(cancelacion);
        // SQL Server agrupa «Buzo» y «BUZO» como el mismo nombre: aquí se juntan igual.
        var porNombre = ventas.ToLookup(v => v.Nombre.Trim(), v => v.Salida, StringComparer.OrdinalIgnoreCase);
        var referencias = deLaPagina.Select(r => new ReferenciaVendidaDto(r.Nombre, r.Unidades, porNombre[r.Nombre.Trim()].ToList())).ToList();
        return new SalidasPrendaDto(limpio, new PaginaResultado<ReferenciaVendidaDto>(referencias, total, actual, ReferenciasPorPagina),
            PorFechas: desde is not null || hasta is not null);
    }

    private static void ExigirFechasEnOrden(DateOnly? desde, DateOnly? hasta)
    {
        if (hasta < desde) throw new ReglaNegocioException("La fecha «Hasta» no puede ser antes de «Desde».");
    }

    /// <summary>Con qué se pagó la venta; si no movió plata (ej. un cambio por el mismo valor), su forma de pago.</summary>
    private static IReadOnlyList<FormaPago> FormasDe(IReadOnlyDictionary<int, IReadOnlyList<PagoDto>> pagos, int ventaId, FormaPago formaPago) =>
        pagos.GetValueOrDefault(ventaId)?.Select(p => p.FormaPago).ToList() ?? [formaPago];

    /// <param name="Llevado">Lo que valía todo lo que se llevó, antes del descuento.</param>
    /// <param name="DeCambio">Parte de un cambio: su total no es el de sus prendas (la plata está repartida entre los dos tiquetes).</param>
    private sealed record LineaVendida(PrendaVendidaDto Prenda, decimal Descuento, decimal Total, decimal Llevado, bool DeCambio,
        FormaPago FormaPago);

    /// <summary>
    /// Reparte el descuento de una venta entre sus prendas según lo que vale cada una. Lo que sobra al redondear va en la
    /// última, para que sumen justo lo que se cobró.
    /// </summary>
    private static IEnumerable<PrendaVendidaDto> ConDescuento(IEnumerable<LineaVendida> venta)
    {
        var lineas = venta.ToList();
        var datos = lineas[0];
        if (datos.Descuento <= 0) return lineas.Select(l => l.Prenda);
        var prendas = lineas.Select(l => l.Prenda with
        {
            Descuento = Math.Round(l.Prenda.Valor * datos.Descuento / datos.Llevado, MidpointRounding.AwayFromZero)
        }).ToList();
        var diferencia = prendas.Sum(p => p.Valor) - datos.Total;
        // Solo el redondeo (a lo sumo un peso por unidad): una diferencia mayor es de otra cosa que lleva la venta.
        if (!datos.DeCambio && Math.Abs(diferencia) <= prendas.Sum(p => p.Cantidad) + prendas.Count)
            prendas[^1] = prendas[^1] with { Descuento = prendas[^1].Descuento + diferencia };
        return prendas;
    }

    /// <summary>Las ventas de prendas de esas fechas que se eliminaron (cuando sea), con quién lo hizo.</summary>
    private async Task<IReadOnlyList<VentaEliminadaDto>> EliminadasAsync(DateTime inicio, DateTime fin, CancellationToken cancelacion)
    {
        var ventas = await _contexto.Ventas.AsNoTracking()
            .Where(v => v.Anulada && v.FechaVenta >= inicio && v.FechaVenta < fin && v.Insumos.Any(l => l.Seccion != null))
            .OrderByDescending(v => v.FechaVenta)
            .Select(v => new
            {
                v.Id, v.FechaVenta, v.Total, v.FormaPago, v.UsuarioAnulacionId, v.FechaAnulacion, v.MotivoAnulacion,
                Vendedor = v.Vendedor!.Nombres + " " + v.Vendedor.Apellidos,
                Lineas = v.Insumos.Where(l => l.Cantidad > l.CantidadDevuelta).OrderBy(l => l.Producto!.Nombre)
                    .Select(l => new { l.Producto!.Nombre, l.Producto.Talla, l.Producto.Color, Cantidad = l.Cantidad - l.CantidadDevuelta }).ToList()
            }).ToListAsync(cancelacion);
        var ids = ventas.Select(v => v.UsuarioAnulacionId).Distinct().ToList();
        var personas = await _contexto.Usuarios.AsNoTracking().Where(u => ids.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.Nombres + " " + u.Apellidos, cancelacion);
        var pagos = await _caja.PagosAsync(ventas.Select(v => v.Id).ToList(), cancelacion);
        return ventas.Select(v => new VentaEliminadaDto(v.Id, v.FechaVenta,
            v.Lineas.Select(l => $"{Formatos.Numero(l.Cantidad)} × {Tallas.ConNombre(l.Nombre, l.Talla, l.Color)}").ToList(),
            v.Lineas.Sum(l => l.Cantidad), v.Total, FormasDe(pagos, v.Id, v.FormaPago), v.Vendedor,
            personas.GetValueOrDefault(v.UsuarioAnulacionId ?? 0, "—"), v.FechaAnulacion ?? v.FechaVenta, v.MotivoAnulacion)).ToList();
    }

    /// <summary>
    /// Meta de vendedores: las prendas que vendió cada vendedor entre las dos fechas (incluidas), por la sección que tenían
    /// al cobrarlas, frente a las metas de cada sección, de mayor a menor comisión (quien no vendió no sale). Solo los de
    /// perfil Consulta o Administrador, y nunca una cuenta de local (la que usan los empleados para registrar las ventas).
    /// Las metas se revisan día por día. Ya descuenta lo devuelto.
    /// </summary>
    public async Task<MetasVendedoresDto> MetasVendedoresAsync(DateOnly desde, DateOnly hasta, CancellationToken cancelacion)
    {
        ExigirFechasEnOrden(desde, hasta);
        if (hasta.Year != desde.Year)
            throw new ReglaNegocioException("Consulta un año a la vez: «Desde» y «Hasta» deben ser del mismo año.");
        var inicio = desde.ToDateTime(TimeOnly.MinValue);
        var fin = hasta.ToDateTime(TimeOnly.MinValue).AddDays(1);
        var metas = await ListarMetasAsync(cancelacion);
        var porDia = await _contexto.VentasProductos.AsNoTracking()
            .Where(l => !l.Venta!.Anulada && l.Venta.FechaVenta >= inicio && l.Venta.FechaVenta < fin && l.Seccion != null
                && l.Venta.Vendedor!.Ingreso != FormaIngreso.CodigoLocal
                && (l.Venta.Vendedor.Rol!.NivelAcceso == NivelesAcceso.Consulta || l.Venta.Vendedor.Rol.NivelAcceso == NivelesAcceso.Total))
            .GroupBy(l => new { l.Venta!.UsuarioVendedorId, l.Venta.Vendedor!.Nombres, l.Venta.Vendedor.Apellidos, l.Seccion, l.Venta.FechaVenta.Date })
            .Select(g => new
            {
                g.Key.UsuarioVendedorId, g.Key.Nombres, g.Key.Apellidos, Seccion = g.Key.Seccion!.Value,
                Prendas = g.Sum(l => l.Cantidad - l.CantidadDevuelta)
            })
            .ToListAsync(cancelacion);
        var vendedores = porDia
            .GroupBy(s => new { s.UsuarioVendedorId, s.Nombres, s.Apellidos })
            .Where(g => g.Sum(s => s.Prendas) > 0)
            .Select(g => new VendedorMetaDto($"{g.Key.Nombres} {g.Key.Apellidos}".Trim(), Enum.GetValues<SeccionPrenda>()
                .Select(seccion => AvanceMetaDto.Calcular(seccion, metas.Where(m => m.Seccion == seccion).ToList(),
                    g.Where(s => s.Seccion == seccion).Select(s => s.Prendas).ToList()))
                .ToList()))
            .OrderByDescending(v => v.Comision).ThenBy(v => v.Nombre)
            .ToList();
        return new MetasVendedoresDto(desde, hasta, metas, vendedores);
    }

    /// <summary>Las metas de todas las secciones: por sección (en el orden de <see cref="SeccionPrenda"/>) y de menos a más prendas.</summary>
    public async Task<IReadOnlyList<MetaVentaDto>> ListarMetasAsync(CancellationToken cancelacion) =>
        (await _contexto.MetasVenta.AsNoTracking().ToListAsync(cancelacion))
            .OrderBy(m => m.Seccion).ThenBy(m => m.Prendas)
            .Select(m => new MetaVentaDto { Seccion = m.Seccion, Prendas = m.Prendas, Valor = m.Valor })
            .ToList();

    /// <summary>
    /// Deja las metas tal como vienen del formulario (las que no vienen se quitan). En una sección no puede haber dos
    /// metas con las mismas prendas.
    /// </summary>
    public async Task GuardarMetasAsync(IReadOnlyList<MetaVentaDto> metas)
    {
        if (metas.GroupBy(m => (m.Seccion, m.Prendas)).FirstOrDefault(g => g.Count() > 1) is { } repetida)
            throw new ReglaNegocioException(
                $"En {SeccionesPrenda.Nombre(repetida.Key.Seccion!.Value)} hay dos metas de {repetida.Key.Prendas} prendas: deja solo una.");
        _contexto.MetasVenta.RemoveRange(await _contexto.MetasVenta.ToListAsync());
        _contexto.MetasVenta.AddRange(metas.Select(m => new MetaVenta { Seccion = m.Seccion!.Value, Prendas = m.Prendas, Valor = m.Valor }));
        await _contexto.SaveChangesAsync();
    }

    public Task<IReadOnlyList<CajaOpcionDto>> ListarCuentasAsync(CancellationToken cancelacion) => _caja.ListarCuentasAsync(cancelacion);

    // No se borra: queda anulada, con quién la quitó, cuándo y por qué. Así deja de contar en todas partes.
    public Task EliminarVentaAsync(int id, string motivo) => _ventas.AnularAsync(id, motivo);

    public Task<IReadOnlyList<OpcionVendedorDto>> ListarVendedoresAsync(CancellationToken cancelacion) => _ventas.ListarVendedoresAsync(cancelacion);

    private async Task<(string Nombre, string? Nit)> NombreEmpresaAsync()
    {
        var empresa = await Tienda.Actual(_contexto).AsNoTracking()
                          .Select(e => new { e.Nombre, e.Nit }).FirstOrDefaultAsync()
                      ?? throw new ReglaNegocioException("Primero entra a una empresa desde «Empresas».");
        return (empresa.Nombre, empresa.Nit);
    }
}
