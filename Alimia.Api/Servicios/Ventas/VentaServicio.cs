using Alimia.Api.Data;
using Alimia.Api.Excepciones;
using Alimia.Api.Models;
using Alimia.Api.Seguridad;
using Alimia.Api.Views.Ayudantes;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Alimia.Api.Servicios.Ventas;

/// <summary>
/// Ventas a clientes. El precio lo pone el sistema según la lista del cliente (el vendedor no lo cambia). Vender saca
/// producto terminado de la planta o, desde la ruta, de lo que lleva el vendedor en su planilla abierta de hoy; desde
/// la planta también se venden insumos con precio de venta. Anular (el administrador) lo devuelve a donde salió. En el
/// Punto de venta el cliente puede devolver prendas de su tiquete (por su plata o en un cambio). El vendedor ve solo
/// sus ventas; el administrador, todas.
/// </summary>
public class VentaServicio : IVentaServicio
{
    private const string RecursoVenta = "La venta";
    private const string RecursoCliente = "El cliente";
    private const string SinCliente = "Sin cliente";
    private const int VentasPorPagina = 10;

    /// <summary>Errores de SQL Server al repetir un valor único.</summary>
    private const int IndiceUnicoRepetido = 2601, LlaveUnicaRepetida = 2627;

    private readonly AlimiaDbContext _contexto;
    private readonly IHttpContextAccessor _http;
    private readonly ICajaVentas _caja;

    public VentaServicio(AlimiaDbContext contexto, IHttpContextAccessor http, ICajaVentas caja)
    {
        _contexto = contexto;
        _http = http;
        _caja = caja;
    }

    private System.Security.Claims.ClaimsPrincipal Usuario =>
        (_http.HttpContext ?? throw new InvalidOperationException("Sin petición HTTP.")).User;
    private int UsuarioId => Usuario.UsuarioId();
    private bool VeTodas => Usuario.NivelAcceso() >= NivelesAcceso.Total;

    /// <summary>Las ventas que esta persona puede ver.</summary>
    private IQueryable<Venta> Visibles()
    {
        var ventas = _contexto.Ventas.AsNoTracking();
        if (VeTodas) return ventas;
        var usuarioId = UsuarioId;
        return ventas.Where(v => v.UsuarioVendedorId == usuarioId);
    }

    /// <summary>Quienes pueden quedar como vendedor: las personas activas de la empresa (no el Desarrollador, que es global).</summary>
    // La cuenta de un local no es una persona: no vende a su nombre (los empleados escogen quién vendió).
    private IQueryable<Usuario> Vendedores() =>
        _contexto.Usuarios.Where(u => u.Activo && u.EmpresaId != null && u.Ingreso != FormaIngreso.CodigoLocal);

    public async Task<IReadOnlyList<OpcionVendedorDto>> ListarVendedoresAsync(CancellationToken cancelacion) =>
        await Vendedores().AsNoTracking().OrderBy(u => u.Nombres).ThenBy(u => u.Apellidos)
            .Select(u => new OpcionVendedorDto(u.Id, u.Nombres + " " + u.Apellidos)).ToListAsync(cancelacion);

    // ---------------------------------------------------------------- Nueva venta
    public async Task<IReadOnlyList<ClienteVentaDto>> ListarClientesAsync(CancellationToken cancelacion) =>
        await _contexto.Clientes.AsNoTracking().Where(c => c.Activo).OrderBy(c => c.Nombre)
            .Select(c => new ClienteVentaDto(c.Id, c.Nombre)).ToListAsync(cancelacion);

    public Task<bool> TieneRutaHoyAsync(CancellationToken cancelacion) =>
        CarroRuta.AbiertaDeHoy(_contexto, UsuarioId).AnyAsync(cancelacion);

    public async Task<PreciosVentaDto> ObtenerPreciosAsync(int? clienteId, bool desdeRuta, CancellationToken cancelacion)
    {
        var lista = (await ClienteConListaAsync(clienteId, cancelacion))?.Lista;
        var referencias = await _contexto.Referencias.AsNoTracking().Where(r => r.Activo).OrderBy(r => r.Nombre)
            .Select(r => new { r.Id, r.Codigo, r.Nombre, r.PrecioVenta, r.StockActual }).ToListAsync(cancelacion);
        // Desde la ruta solo se ofrece lo que lleva, con lo que le queda por vender.
        var enRuta = desdeRuta ? await PorVenderEnRutaAsync(cancelacion) : null;

        IReadOnlyList<InsumoVentaDto> insumos = desdeRuta ? [] : await InsumosEnVenta().AsNoTracking().OrderBy(p => p.Nombre)
            .Select(p => new InsumoVentaDto(p.Id, p.Codigo, p.Nombre, p.UnidadMedida!.Abreviatura, p.PrecioVenta!.Value, p.StockActual))
            .ToListAsync(cancelacion);

        return new PreciosVentaDto(clienteId, PreciosLista.NombreDe(lista), referencias
            .Where(r => enRuta is null || enRuta.ContainsKey(r.Id))
            .Select(r => new PrecioVentaDto(r.Id, r.Codigo, r.Nombre, PreciosLista.Precio(lista, r.Id, r.PrecioVenta),
                enRuta is null ? r.StockActual : enRuta[r.Id]))
            .ToList(), insumos);
    }

    /// <summary>Los insumos que se venden: activos y con precio de venta.</summary>
    private IQueryable<Producto> InsumosEnVenta() => _contexto.Productos.Where(p => p.Activo && p.PrecioVenta != null);

    /// <summary>Por referencia, lo que le queda por vender en su planilla abierta de hoy.</summary>
    private async Task<Dictionary<int, decimal>> PorVenderEnRutaAsync(CancellationToken cancelacion)
    {
        var planilla = await PlanillaDeHoyAsync(cancelacion);
        var vendido = await CarroRuta.VendidoAClientesAsync(_contexto, planilla.Id, cancelacion);
        return planilla.Lineas.ToDictionary(l => l.ReferenciaId, l => CarroRuta.PorVender(l, vendido));
    }

    private async Task<PlanillaRuta> PlanillaDeHoyAsync(CancellationToken cancelacion) =>
        await CarroRuta.AbiertaDeHoy(_contexto, UsuarioId).Include(p => p.Lineas).FirstOrDefaultAsync(cancelacion)
        ?? throw new ReglaNegocioException("No tienes la planilla de ruta de hoy abierta: vende desde la planta o ábrela en «Planilla de ruta».");

    public Task<VentaRegistradaDto> RegistrarAsync(RegistrarVentaDto datos) =>
        CobrarUnaVezAsync(datos, cambioDeVentaId: null, () => GuardarVentaAsync(datos));

    /// <summary>
    /// Si ese cobro ya quedó guardado (se cayó la red antes de saberlo), devuelve esa venta en vez de crear otra. Si otra
    /// caja movió las mismas existencias, se vuelve a hacer con lo que hay ahora.
    /// </summary>
    private async Task<VentaRegistradaDto> CobrarUnaVezAsync(RegistrarVentaDto datos, int? cambioDeVentaId, Func<Task<VentaRegistradaDto>> guardar)
    {
        try
        {
            return await Existencias.ReintentarAsync(_contexto, async () => await YaCobradaAsync(datos, cambioDeVentaId) ?? await guardar());
        }
        catch (DbUpdateException error) when (datos.ClaveCobro is not null
            && error.GetBaseException() is SqlException { Number: IndiceUnicoRepetido or LlaveUnicaRepetida })
        {
            // El mismo cobro llegó dos veces a la vez: la otra petición lo guardó primero.
            _contexto.ChangeTracker.Clear();
            if (await YaCobradaAsync(datos, cambioDeVentaId) is { } guardada) return guardada;
            throw;
        }
    }

    /// <summary>La venta que ya se guardó con esa clave (null si no hay). Si se cambió algo antes de repetir el cobro, no se da por buena.</summary>
    private async Task<VentaRegistradaDto?> YaCobradaAsync(RegistrarVentaDto datos, int? cambioDeVentaId)
    {
        if (datos.ClaveCobro is not { } clave) return null;
        var venta = await _contexto.Ventas.AsNoTracking().Include(v => v.Insumos).FirstOrDefaultAsync(v => v.ClaveCobro == clave);
        if (venta is null) return null;

        var mismasPrendas = venta.Insumos.Count == datos.Insumos.Count && datos.Insumos.All(l => venta.Insumos.Any(g =>
            g.ProductoId == l.ProductoId && g.Cantidad == l.Cantidad && (l.Precio is null || g.PrecioUnitario == l.Precio)));
        if (!mismasPrendas || !await MismosPagosAsync(venta, datos) || venta.FormaPago != datos.FormaPago || venta.Descuento != datos.Descuento
            || venta.UsuarioVendedorId != (datos.VendedorId ?? UsuarioId) || venta.CambioDeVentaId != cambioDeVentaId)
            throw new ConflictoException($"Este cobro ya había quedado guardado con otros datos en el tiquete N.º {venta.Id}. " +
                                         "Revísalo y, para cobrar algo más, vacía la venta y empieza otra.");
        return new VentaRegistradaDto(venta.Id, SinCliente, venta.Total, venta.FormaPago);
    }

    /// <summary>Si la venta guardada se pagó igual que este cobro: las mismas formas, cuentas y valores.</summary>
    private async Task<bool> MismosPagosAsync(Venta venta, RegistrarVentaDto datos)
    {
        var guardados = await _contexto.MovimientosCaja.AsNoTracking()
            .Where(m => m.VentaId == venta.Id && m.Motivo == MotivoMovimientoCaja.Venta)
            .Select(m => new { FormaPago = m.FormaPago ?? venta.FormaPago, m.CajaId, m.Valor }).ToListAsync();
        if (datos.Pagos.Count == 0)
            return guardados.Count <= 1 && guardados.All(g => datos.CuentaId is null || g.CajaId == datos.CuentaId);
        return guardados.Count == datos.Pagos.Count && datos.Pagos.All(p => guardados.Any(g =>
            g.FormaPago == p.FormaPago && g.Valor == p.Valor && (p.CuentaId is null || g.CajaId == p.CuentaId)));
    }

    private async Task<VentaRegistradaDto> GuardarVentaAsync(RegistrarVentaDto datos)
    {
        var (venta, cliente) = await NuevaVentaAsync(datos);
        await _caja.RegistrarVentaAsync(venta, datos.CuentaId, datos.Pagos);

        // Un solo SaveChanges: la venta, la salida del producto terminado (de la planta) y la plata en la caja se guardan juntas o nada.
        await _contexto.SaveChangesAsync();
        return new VentaRegistradaDto(venta.Id, cliente ?? SinCliente, venta.Total, venta.FormaPago);
    }

    /// <summary>Arma la venta y saca lo vendido del inventario, sin guardar (la plata la pone quien llama).</summary>
    private async Task<(Venta Venta, string? Cliente)> NuevaVentaAsync(RegistrarVentaDto datos)
    {
        if (datos.FormaPago == FormaPago.Credito && datos.ClienteId is null)
            throw new ReglaNegocioException("A crédito solo se le vende a un cliente: elígelo o cambia la forma de pago.");
        if (datos.Lineas.Count == 0 && datos.Insumos.Count == 0)
            throw new ReglaNegocioException("Escribe cuánto vendiste de al menos una referencia o un insumo.");
        if (datos.Lineas.GroupBy(l => l.ReferenciaId).Any(g => g.Count() > 1))
            throw new ReglaNegocioException("Una referencia está repetida en la venta.");
        if (datos.Insumos.GroupBy(l => l.ProductoId).Any(g => g.Count() > 1))
            throw new ReglaNegocioException("Un insumo está repetido en la venta.");
        if (datos.DesdeRuta && datos.Insumos.Count > 0)
            throw new ReglaNegocioException("Los insumos se venden desde la planta, no desde la ruta.");
        if (datos.VendedorId is { } elegido && !await Vendedores().AnyAsync(u => u.Id == elegido))
            throw new ReglaNegocioException("Esa persona ya no está activa. Recarga la página y elige quién vendió.");

        var cliente = await ClienteConListaAsync(datos.ClienteId, CancellationToken.None);
        var ids = datos.Lineas.Select(l => l.ReferenciaId).ToList();
        var referencias = await _contexto.Referencias.Where(r => ids.Contains(r.Id) && r.Activo).ToDictionaryAsync(r => r.Id);
        if (referencias.Count != ids.Count)
            throw new ReglaNegocioException("Alguna referencia ya no se vende. Recarga la página.");

        // Desde la ruta: lo que lleva en la planilla, al costo con que lo lleva; si no, lo que hay en la planta.
        var planilla = datos.DesdeRuta ? await PlanillaDeHoyAsync(CancellationToken.None) : null;
        var enRuta = planilla is null ? null : await CarroRuta.VendidoAClientesAsync(_contexto, planilla.Id, CancellationToken.None);
        var lineasRuta = planilla?.Lineas.ToDictionary(l => l.ReferenciaId);
        decimal Hay(int referenciaId) => lineasRuta is null
            ? referencias[referenciaId].StockActual
            : lineasRuta.TryGetValue(referenciaId, out var l) ? CarroRuta.PorVender(l, enRuta!) : 0;

        var faltantes = datos.Lineas.Where(l => l.Cantidad > Hay(l.ReferenciaId))
            .Select(l => $"{referencias[l.ReferenciaId].Nombre} (vendes {l.Cantidad:0.##}, hay {Hay(l.ReferenciaId):0.##})")
            .ToList();
        if (faltantes.Count > 0)
            throw new ReglaNegocioException(planilla is null
                ? $"En el sistema no alcanza: {string.Join("; ", faltantes)}. Primero registra lo producido o cuenta en Producción."
                : $"En la ruta no alcanza: {string.Join("; ", faltantes)}. Registra un cargue o vende desde la planta.");

        var idsInsumos = datos.Insumos.Select(l => l.ProductoId).ToList();
        var insumos = await InsumosEnVenta().Where(p => idsInsumos.Contains(p.Id)).ToDictionaryAsync(p => p.Id);
        if (insumos.Count != idsInsumos.Count)
            throw new ReglaNegocioException("Algún insumo ya no se vende. Recarga la página.");
        var insumosFaltantes = datos.Insumos.Where(l => l.Cantidad > insumos[l.ProductoId].StockActual)
            .Select(l => $"{insumos[l.ProductoId].Nombre} (vendes {l.Cantidad:0.##}, hay {insumos[l.ProductoId].StockActual:0.##})")
            .ToList();
        if (insumosFaltantes.Count > 0)
            throw new ReglaNegocioException($"De insumos no alcanza: {string.Join("; ", insumosFaltantes)}.");
        var rebajados = datos.Insumos.Where(l => l.Precio < insumos[l.ProductoId].PrecioVenta)
            .Select(l => $"{insumos[l.ProductoId].Nombre} (mínimo {Formatos.Pesos(insumos[l.ProductoId].PrecioVenta!.Value)})")
            .ToList();
        if (rebajados.Count > 0)
            throw new ReglaNegocioException($"El precio no puede bajar del de venta: {string.Join("; ", rebajados)}. Para rebajar, usa el descuento.");

        var ahora = DateTime.Now;
        var venta = new Venta
        {
            ClienteId = datos.ClienteId,
            FormaPago = datos.FormaPago,
            Observacion = string.IsNullOrWhiteSpace(datos.Observacion) ? null : datos.Observacion.Trim(),
            FechaVenta = ahora,
            UsuarioVendedorId = datos.VendedorId ?? UsuarioId,
            PlanillaRutaId = planilla?.Id,
            ClaveCobro = datos.ClaveCobro
        };
        foreach (var linea in datos.Lineas)
        {
            var referencia = referencias[linea.ReferenciaId];
            venta.Lineas.Add(new VentaReferencia
            {
                ReferenciaId = referencia.Id,
                Cantidad = linea.Cantidad,
                PrecioUnitario = PreciosLista.Precio(cliente?.Lista, referencia.Id, referencia.PrecioVenta),
                CostoUnitario = lineasRuta is null ? referencia.CostoPromedio : lineasRuta[referencia.Id].CostoUnitario
            });
            // Lo de la ruta ya salió de la planta en el cargue.
            if (lineasRuta is not null) continue;
            referencia.StockActual -= linea.Cantidad;
            _contexto.MovimientosReferencias.Add(new MovimientoReferencia
            {
                ReferenciaId = referencia.Id,
                Tipo = TipoMovimiento.Salida,
                Motivo = MotivoMovimientoReferencia.Venta,
                Cantidad = linea.Cantidad,
                CostoUnitario = referencia.CostoPromedio,
                FechaMovimiento = ahora,
                Venta = venta,
                UsuarioRegistroId = UsuarioId
            });
        }
        foreach (var linea in datos.Insumos)
        {
            var insumo = insumos[linea.ProductoId];
            venta.Insumos.Add(new VentaProducto
            {
                ProductoId = insumo.Id,
                Cantidad = linea.Cantidad,
                PrecioUnitario = linea.Precio ?? insumo.PrecioVenta!.Value,
                CostoUnitario = insumo.PrecioCompra,
                Seccion = insumo.Seccion
            });
            var salida = ReglasInventario.RegistrarRetiro(insumo, linea.Cantidad, MotivoMovimiento.Venta);
            salida.UsuarioRegistroId = UsuarioId;
            salida.Venta = venta;
            _contexto.MovimientosInventario.Add(salida);
        }
        var valorPrendas = ValorLlevado(venta);
        if (datos.Descuento > valorPrendas)
            throw new ReglaNegocioException($"El descuento ({Formatos.Pesos(datos.Descuento)}) no puede pasar de lo que se lleva ({Formatos.Pesos(valorPrendas)}).");
        venta.Descuento = datos.Descuento;
        venta.Total = valorPrendas - datos.Descuento;
        _contexto.Ventas.Add(venta);
        return (venta, cliente?.Nombre);
    }

    /// <summary>Lo que vale lo que se llevó, al precio de cada línea (antes del descuento y de lo devuelto).</summary>
    private static decimal ValorLlevado(Venta venta) =>
        venta.Lineas.Sum(l => l.Cantidad * l.PrecioUnitario) + venta.Insumos.Sum(l => l.Cantidad * l.PrecioUnitario);

    /// <summary>
    /// Lo que de verdad pagó por cada peso de precio: con descuento, cada prenda lleva su parte (así se devuelve lo
    /// que pagó, no el precio de lista).
    /// </summary>
    private static decimal FactorPagado(Venta venta) =>
        venta.Descuento <= 0 ? 1 : 1 - venta.Descuento / ValorLlevado(venta);

    // ---------------------------------------------------------------- Devoluciones (Punto de venta)
    public async Task<VentaParaDevolverDto> ParaDevolverAsync(int ventaId, CancellationToken cancelacion)
    {
        var venta = await DevolvibleAsync(ventaId, _contexto.Ventas.AsNoTracking().Include(v => v.Lineas)
            .Include(v => v.Insumos).ThenInclude(l => l.Producto), cancelacion);
        var factor = FactorPagado(venta);
        var pagos = await _caja.PagosAsync([venta.Id], cancelacion);
        return new VentaParaDevolverDto(venta.Id, venta.FechaVenta, PagosDe(pagos, venta.Id, venta.FormaPago, venta.Total), venta.Insumos.OrderBy(l => l.Producto!.Nombre)
            .Select(l => new LineaParaDevolverDto(l.ProductoId, l.Producto!.Codigo, l.Producto.Nombre, l.Cantidad, l.CantidadDevuelta,
                PrecioPagado(l.PrecioUnitario, factor)))
            .ToList());
    }

    /// <summary>Con qué se pagó la venta; si no movió plata (a crédito, un cambio por el mismo valor), su forma de pago.</summary>
    private static IReadOnlyList<PagoDto> PagosDe(IReadOnlyDictionary<int, IReadOnlyList<PagoDto>> pagos, int ventaId, FormaPago formaPago, decimal total) =>
        pagos.GetValueOrDefault(ventaId) ?? [new PagoDto(formaPago, total)];

    /// <summary>Lo que pagó por una unidad, en pesos enteros.</summary>
    private static decimal PrecioPagado(decimal precio, decimal factor) => Math.Round(precio * factor, MidpointRounding.AwayFromZero);

    public Task<DevolucionRegistradaDto> DevolverAsync(DevolverVentaDto datos) => Existencias.ReintentarAsync(_contexto, async () =>
    {
        var (venta, valor) = await PrepararDevolucionAsync(datos);
        await BajarVendidoAsync(venta, valor);
        var pagos = await _caja.DevolverPlataAsync(venta, valor);
        await GuardarCambioAsync();
        return new DevolucionRegistradaDto(valor, pagos);
    });

    /// <summary>
    /// Lo devuelto deja de contar como vendido. Si el tiquete es de un cambio, solo guarda la diferencia que pagó el
    /// cliente: lo que falte sale de la venta original del cambio.
    /// </summary>
    private async Task BajarVendidoAsync(Venta venta, decimal valor)
    {
        var deEsta = Math.Min(valor, venta.Total);
        venta.Total -= deEsta;
        if (valor > deEsta && venta.CambioDeVentaId is { } origenId)
        {
            var origen = await _contexto.Ventas.FirstAsync(v => v.Id == origenId);
            origen.Total -= Math.Min(valor - deEsta, origen.Total);
        }
    }

    /// <summary>
    /// Un cambio no es una venta nueva: la venta original no baja y la nueva solo cuenta la diferencia que paga el cliente
    /// ($0 si es del mismo precio). Así las ventas de cada día no se mueven. Lo que se lleva no puede valer menos que lo
    /// devuelto: para eso está «Devolver la plata».
    /// </summary>
    public Task<VentaRegistradaDto> CambiarAsync(DevolverVentaDto devolucion, RegistrarVentaDto nueva) =>
        CobrarUnaVezAsync(nueva, devolucion.VentaId, () => GuardarCambioPrendasAsync(devolucion, nueva));

    private async Task<VentaRegistradaDto> GuardarCambioPrendasAsync(DevolverVentaDto devolucion, RegistrarVentaDto nueva)
    {
        // Primero vuelve lo devuelto: así también se puede llevar otra igual (otra talla de la misma, la misma prenda…).
        var (devuelta, valor) = await PrepararDevolucionAsync(devolucion);
        var (venta, cliente) = await NuevaVentaAsync(nueva);
        if (venta.Total < valor)
            throw new ReglaNegocioException($"En un cambio lo que se lleva debe valer al menos lo devuelto ({Formatos.Pesos(valor)}). " +
                                            "Agrega prendas o usa «Devolver la plata».");
        venta.CambioDeVentaId = devuelta.Id;
        venta.SaldoCambio = valor;
        venta.Total -= valor;
        await _caja.RegistrarVentaAsync(venta, nueva.CuentaId, nueva.Pagos);
        // Un solo SaveChanges: la devolución y la venta nueva se guardan juntas o nada.
        await GuardarCambioAsync();
        return new VentaRegistradaDto(venta.Id, cliente ?? SinCliente, venta.Total, venta.FormaPago);
    }

    /// <summary>
    /// Lo devuelto vuelve al inventario al costo con que salió y deja de contar como vendido. Sin guardar: el total de la
    /// venta y la plata los mueve quien llama. Devuelve la venta y lo que valía lo devuelto (lo que pagó, con su parte
    /// del descuento).
    /// </summary>
    private async Task<(Venta Venta, decimal Valor)> PrepararDevolucionAsync(DevolverVentaDto datos)
    {
        var lineas = datos.Lineas.GroupBy(l => l.ProductoId)
            .Select(g => new { ProductoId = g.Key, Cantidad = g.Sum(l => l.Cantidad) }).ToList();
        if (lineas.Count == 0) throw new ReglaNegocioException("Escribe cuántas devuelve de al menos una prenda.");
        var venta = await DevolvibleAsync(datos.VentaId, _contexto.Ventas.Include(v => v.Lineas)
            .Include(v => v.Insumos).ThenInclude(l => l.Producto), CancellationToken.None);
        var factor = FactorPagado(venta);
        var vendidas = venta.Insumos.ToDictionary(l => l.ProductoId);
        if (lineas.Any(l => !vendidas.ContainsKey(l.ProductoId)))
            throw new ReglaNegocioException("Una de las prendas no está en ese tiquete. Búscalo otra vez.");
        var excedidas = lineas.Where(l => l.Cantidad > vendidas[l.ProductoId].CantidadVigente)
            .Select(l => $"{vendidas[l.ProductoId].Producto!.Nombre} (devuelve {Formatos.Numero(l.Cantidad)}, quedan {Formatos.Numero(vendidas[l.ProductoId].CantidadVigente)})")
            .ToList();
        if (excedidas.Count > 0)
            throw new ReglaNegocioException($"No se puede devolver más de lo que se llevó: {string.Join("; ", excedidas)}.");

        var valor = 0m;
        foreach (var l in lineas)
        {
            var linea = vendidas[l.ProductoId];
            linea.CantidadDevuelta += l.Cantidad;
            valor += l.Cantidad * PrecioPagado(linea.PrecioUnitario, factor);
            var entrada = ReglasInventario.RegistrarLlegada(linea.Producto!, l.Cantidad, null, MotivoMovimiento.Devolucion,
                l.Cantidad * linea.CostoUnitario);
            entrada.UsuarioRegistroId = UsuarioId;
            entrada.VentaId = venta.Id;
            _contexto.MovimientosInventario.Add(entrada);
        }
        return (venta, valor);
    }

    /// <summary>Se devuelven prendas (insumos) de ventas de contado que no salieron de la ruta. Lo demás se corrige en Ventas.</summary>
    private static async Task<Venta> DevolvibleAsync(int ventaId, IQueryable<Venta> ventas, CancellationToken cancelacion)
    {
        var venta = await ventas.FirstOrDefaultAsync(v => v.Id == ventaId, cancelacion)
                    ?? throw new ReglaNegocioException($"No encontramos el tiquete N.º {ventaId}. Revisa el número.");
        if (venta.Anulada) throw YaNoExiste(ventaId);
        if (venta.FormaPago == FormaPago.Credito || venta.PlanillaRutaId is not null || venta.Insumos.Count == 0)
            throw new ReglaNegocioException($"El tiquete N.º {ventaId} no se devuelve aquí (es a crédito, salió de la ruta o no lleva prendas): corrígelo en Ventas.");
        return venta;
    }

    /// <summary>El cliente y su lista de precios (null: sin cliente; Lista null: sin lista, precio base).</summary>
    private async Task<ClienteConLista?> ClienteConListaAsync(int? clienteId, CancellationToken cancelacion)
    {
        if (clienteId is not { } id) return null;
        var cliente = await _contexto.Clientes.AsNoTracking().Where(c => c.Id == id && c.Activo)
                          .Select(c => new { c.Nombre, c.ListaPrecioId })
                          .FirstOrDefaultAsync(cancelacion)
                      ?? throw new RecursoNoEncontradoException(RecursoCliente, id);
        var lista = cliente.ListaPrecioId is { } listaId
            ? await PreciosLista.CargarAsync(_contexto.ListasPrecios.Where(l => l.Id == listaId), cancelacion)
            : null;
        return new ClienteConLista(cliente.Nombre, lista);
    }

    private sealed record ClienteConLista(string Nombre, PreciosLista? Lista);

    // ---------------------------------------------------------------- Ventas del día y detalle
    public async Task<VentasDiaDto> ListarDelDiaAsync(DateOnly fecha, int pagina, CancellationToken cancelacion)
    {
        var desde = fecha.ToDateTime(TimeOnly.MinValue);
        var hasta = desde.AddDays(1);
        var delDia = Visibles().Where(v => v.FechaVenta >= desde && v.FechaVenta < hasta);

        var total = await delDia.Where(v => !v.Anulada).SumAsync(v => (decimal?)v.Total, cancelacion) ?? 0;
        var cantidad = await delDia.CountAsync(cancelacion);
        var paginas = Math.Max(1, (int)Math.Ceiling(cantidad / (double)VentasPorPagina));
        var actual = Math.Clamp(pagina, 1, paginas);
        var ventas = await delDia.OrderByDescending(v => v.FechaVenta)
            .Skip((actual - 1) * VentasPorPagina).Take(VentasPorPagina)
            .Select(v => new
            {
                v.Id, v.FechaVenta, v.FormaPago, v.Total, v.Anulada,
                Cliente = v.Cliente == null ? SinCliente : v.Cliente.Nombre,
                Vendedor = v.Vendedor!.Nombres + " " + v.Vendedor.Apellidos
            })
            .ToListAsync(cancelacion);
        var pagos = await _caja.PagosAsync(ventas.Select(v => v.Id).ToList(), cancelacion);
        var elementos = ventas.Select(v => new VentaDto(v.Id, v.FechaVenta, v.Cliente, v.Vendedor,
            PagosDe(pagos, v.Id, v.FormaPago, v.Total), v.Total, v.Anulada)).ToList();

        return new VentasDiaDto(fecha, new PaginaResultado<VentaDto>(elementos, cantidad, actual, VentasPorPagina), total);
    }

    public Task<VentaDetalleDto> ObtenerAsync(int id, CancellationToken cancelacion) => DetalleAsync(Visibles(), id, cancelacion);

    /// <summary>
    /// En el Punto de venta el equipo es de todos y cada venta queda a nombre de quien vendió (no de la sesión): su
    /// tiquete lo puede ver e imprimir cualquiera que atienda.
    /// </summary>
    public Task<VentaDetalleDto> ObtenerTiqueteAsync(int id, CancellationToken cancelacion) =>
        DetalleAsync(_contexto.Ventas.AsNoTracking(), id, cancelacion);

    private async Task<VentaDetalleDto> DetalleAsync(IQueryable<Venta> ventas, int id, CancellationToken cancelacion)
    {
        var venta = await ventas.Where(v => v.Id == id)
                        .Select(v => new
                        {
                            v.Id, v.FechaVenta, v.FormaPago, v.Total, v.Observacion, v.Anulada, v.FechaAnulacion, v.MotivoAnulacion,
                            v.UsuarioAnulacionId, v.CambioDeVentaId, v.SaldoCambio, v.Descuento,
                            RutaDel = v.PlanillaRuta == null ? (DateOnly?)null : v.PlanillaRuta.Fecha,
                            Cliente = v.Cliente == null ? null : v.Cliente.Nombre,
                            Vendedor = v.Vendedor!.Nombres + " " + v.Vendedor.Apellidos,
                            Lineas = v.Lineas.OrderBy(l => l.Referencia!.Nombre)
                                .Select(l => new LineaVentaDetalleDto(l.Referencia!.Codigo, l.Referencia.Nombre, l.Cantidad, l.PrecioUnitario))
                                .ToList(),
                            Insumos = v.Insumos.OrderBy(l => l.Producto!.Nombre)
                                .Select(l => new LineaVentaDetalleDto(l.Producto!.Codigo,
                                    l.Producto.Nombre + " (" + l.Producto.UnidadMedida!.Abreviatura + ")", l.Cantidad - l.CantidadDevuelta,
                                    l.PrecioUnitario, l.CantidadDevuelta))
                                .ToList()
                        })
                        .FirstOrDefaultAsync(cancelacion)
                    ?? throw new RecursoNoEncontradoException(RecursoVenta, id);
        var anuladaPor = venta.UsuarioAnulacionId is { } anuloId
            ? await _contexto.Usuarios.Where(u => u.Id == anuloId).Select(u => u.Nombres + " " + u.Apellidos).FirstOrDefaultAsync(cancelacion)
            : null;
        var pagos = await _caja.PagosAsync([venta.Id], cancelacion);

        return new VentaDetalleDto(venta.Id, venta.FechaVenta, venta.Cliente ?? SinCliente, venta.Vendedor,
            PagosDe(pagos, venta.Id, venta.FormaPago, venta.Total), venta.Total, venta.Observacion, [.. venta.Lineas, .. venta.Insumos], venta.Anulada,
            venta.FechaAnulacion, anuladaPor, venta.MotivoAnulacion, venta.RutaDel, venta.CambioDeVentaId, venta.SaldoCambio,
            venta.Descuento);
    }

    /// <summary>
    /// Solo el administrador (la API lo exige). Devuelve el producto terminado al costo con que salió (desde la ruta,
    /// vuelve a la planilla, que debe estar abierta) y saca la plata de la caja a la que entró.
    /// </summary>
    public Task AnularAsync(int id, string motivo) => Existencias.ReintentarAsync(_contexto, async () =>
    {
        var venta = await _contexto.Ventas.Include(v => v.Lineas).ThenInclude(l => l.Referencia).Include(v => v.PlanillaRuta)
                        .Include(v => v.Insumos).ThenInclude(l => l.Producto)
                        .FirstOrDefaultAsync(v => v.Id == id)
                    ?? throw new RecursoNoEncontradoException(RecursoVenta, id);
        if (venta.Anulada) throw YaNoExiste(id);
        // En un cambio la plata y lo devuelto quedan repartidos entre los dos tiquetes: anular uno descuadra el otro.
        if (venta.CambioDeVentaId is not null || await _contexto.Ventas.AnyAsync(v => v.CambioDeVentaId == id && !v.Anulada))
            throw new ReglaNegocioException($"El tiquete N.º {id} es de un cambio de prendas. Para quitarlo usa «Devoluciones» › «Devolver la plata» en el Punto de venta.");
        if (venta.PlanillaRuta is { Cerrada: true } ruta)
            throw new ReglaNegocioException(
                $"Esta venta salió de la planilla de ruta del {Formatos.Dia(ruta.Fecha)}, que ya está cerrada: reábrela primero.");

        var ahora = DateTime.Now;
        // Desde la ruta, el producto vuelve a lo que lleva el vendedor (la planilla deja de contarlo como vendido).
        IReadOnlyList<VentaReferencia> vuelvenAPlanta = venta.PlanillaRutaId is null ? venta.Lineas : [];
        foreach (var linea in vuelvenAPlanta)
        {
            var referencia = linea.Referencia!;
            referencia.CostoPromedio = ReglasProduccion.CostoPromedio(referencia.StockActual, referencia.CostoPromedio, linea.Cantidad, linea.CostoUnitario);
            referencia.StockActual += linea.Cantidad;
            _contexto.MovimientosReferencias.Add(new MovimientoReferencia
            {
                ReferenciaId = referencia.Id,
                Tipo = TipoMovimiento.Entrada,
                Motivo = MotivoMovimientoReferencia.Anulacion,
                Cantidad = linea.Cantidad,
                CostoUnitario = linea.CostoUnitario,
                FechaMovimiento = ahora,
                VentaId = venta.Id,
                UsuarioRegistroId = UsuarioId
            });
        }
        // Los insumos vuelven al inventario al costo con que salieron (lo ya devuelto ya volvió).
        foreach (var linea in venta.Insumos.Where(l => l.CantidadVigente > 0))
        {
            var entrada = ReglasInventario.RegistrarLlegada(linea.Producto!, linea.CantidadVigente, null, MotivoMovimiento.Anulacion,
                linea.CantidadVigente * linea.CostoUnitario);
            entrada.UsuarioRegistroId = UsuarioId;
            entrada.VentaId = venta.Id;
            _contexto.MovimientosInventario.Add(entrada);
        }
        venta.Anulada = true;
        venta.FechaAnulacion = ahora;
        venta.UsuarioAnulacionId = UsuarioId;
        venta.MotivoAnulacion = motivo.Trim();
        await _caja.ReversarVentaAsync(venta.Id);
        await GuardarCambioAsync();
        return venta.Id;
    });

    private static ConflictoException YaNoExiste(int id) =>
        new($"La venta N.º {id} ya no existe: la eliminaron. Consulta el historial en Ventas del día.");

    /// <summary>
    /// Guarda todo o nada; si otra persona cambió la misma venta mientras tanto, no se guarda.
    /// </summary>
    private async Task GuardarCambioAsync()
    {
        try
        {
            await _contexto.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictoException("Esta venta acaba de cambiar: otra persona la eliminó o la devolvió. Consulta el historial en Ventas del día.");
        }
    }
}
