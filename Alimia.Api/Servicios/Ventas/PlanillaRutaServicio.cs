using Alimia.Api.Data;
using Alimia.Api.Excepciones;
using Alimia.Api.Models;
using Alimia.Api.Seguridad;
using Alimia.Api.Views.Ayudantes;
using Microsoft.EntityFrameworkCore;

namespace Alimia.Api.Servicios.Ventas;

/// <summary>
/// Planilla de ruta: el vendedor abre la del día (con lo que le quedó ayer), registra hasta 3 cargues (sacan producto
/// terminado de la planta), puede venderle a clientes desde ahí (Ventas) y al cerrar anota devoluciones (vuelven a la
/// planta), cambios, lo que le queda, domicilios, descuentos y a dónde fue la plata. Lo demás es lo vendido, al precio
/// de la lista. El vendedor maneja las suyas; el administrador, todas, y puede reabrir.
/// </summary>
public class PlanillaRutaServicio : IPlanillaRutaServicio
{
    private const string RecursoPlanilla = "La planilla";
    private const string RecursoVendedor = "El vendedor";
    private const string RecursoLista = "La lista de precios";

    private readonly AlimiaDbContext _contexto;
    private readonly IHttpContextAccessor _http;
    private readonly ICajaVentas _caja;

    public PlanillaRutaServicio(AlimiaDbContext contexto, IHttpContextAccessor http, ICajaVentas caja)
    {
        _contexto = contexto;
        _http = http;
        _caja = caja;
    }

    private System.Security.Claims.ClaimsPrincipal Usuario =>
        (_http.HttpContext ?? throw new InvalidOperationException("Sin petición HTTP.")).User;
    private int UsuarioId => Usuario.UsuarioId();
    private bool EsAdministrador => Usuario.NivelAcceso() >= NivelesAcceso.Total;

    /// <summary>Las planillas que esta persona puede ver y manejar.</summary>
    private IQueryable<PlanillaRuta> Visibles(IQueryable<PlanillaRuta> planillas)
    {
        if (EsAdministrador) return planillas;
        var usuarioId = UsuarioId;
        return planillas.Where(p => p.UsuarioVendedorId == usuarioId);
    }

    // ---------------------------------------------------------------- Vendedores
    /// <summary>Quien tiene Ventas (o es administrador) y está por debajo del nivel de quien consulta, más él mismo.</summary>
    private IQueryable<Usuario> Vendedores()
    {
        var usuarioId = UsuarioId;
        if (!EsAdministrador) return _contexto.Usuarios.Where(u => u.Id == usuarioId);
        var nivel = Usuario.NivelAcceso();
        return _contexto.Usuarios.Where(u => u.Id == usuarioId || (u.Activo && u.Ingreso != FormaIngreso.CodigoLocal && u.Rol!.NivelAcceso < nivel
            && (u.Rol.NivelAcceso >= NivelesAcceso.Supervisor || u.Rol.Modulos.Any(m => m.Modulo == ModulosSistema.Ventas))));
    }

    public async Task<IReadOnlyList<VendedorDto>> ListarVendedoresAsync(CancellationToken cancelacion) =>
        await Vendedores().AsNoTracking().OrderBy(u => u.Nombres).ThenBy(u => u.Apellidos)
            .Select(u => new VendedorDto(u.Id, u.Nombres + " " + u.Apellidos)).ToListAsync(cancelacion);

    private async Task<VendedorDto> VendedorAsync(int? vendedorId, CancellationToken cancelacion)
    {
        var id = vendedorId ?? UsuarioId;
        if (id != UsuarioId && !EsAdministrador)
            throw new AccesoDenegadoException("Solo el administrador maneja la planilla de otro vendedor.");
        return await Vendedores().AsNoTracking().Where(u => u.Id == id)
                   .Select(u => new VendedorDto(u.Id, u.Nombres + " " + u.Apellidos)).FirstOrDefaultAsync(cancelacion)
               ?? throw new RecursoNoEncontradoException(RecursoVendedor, id);
    }

    // ---------------------------------------------------------------- Consultar
    public async Task<PlanillaDiaDto> ObtenerDiaAsync(DateOnly fecha, int? vendedorId, CancellationToken cancelacion)
    {
        var vendedor = await VendedorAsync(vendedorId, cancelacion);
        var planilla = await ProyectarAsync(_contexto.PlanillasRuta.Where(p => p.UsuarioVendedorId == vendedor.Id && p.Fecha == fecha), cancelacion);
        if (planilla is not null)
            return new PlanillaDiaDto(fecha, vendedor, planilla, [], null,
                EsAdministrador && planilla.Cerrada && await PosteriorAsync(vendedor.Id, fecha, cancelacion) is null);

        var listas = await _contexto.ListasPrecios.AsNoTracking().Where(l => l.Activo).OrderBy(l => l.Nombre)
            .Select(l => new ListaPrecioOpcionDto(l.Id, l.Nombre)).ToListAsync(cancelacion);
        return new PlanillaDiaDto(fecha, vendedor, null, listas, await BloqueoParaAbrirAsync(vendedor.Id, fecha, cancelacion), false);
    }

    public async Task<DatosCierreDto> ObtenerCierreAsync(int id, CancellationToken cancelacion)
    {
        var planilla = await ProyectarAsync(_contexto.PlanillasRuta.Where(p => p.Id == id), cancelacion)
                       ?? throw new RecursoNoEncontradoException(RecursoPlanilla, id);
        if (planilla.Cerrada) throw new ConflictoException("La planilla ya está cerrada.");
        return new DatosCierreDto(planilla, planilla.ValorDomicilio > 0
            ? planilla.ValorDomicilio
            : await UltimoValorDomicilioAsync(id, cancelacion));
    }

    /// <summary>El valor por domicilio de la última planilla del mismo vendedor que tuvo domicilios (0 si ninguna).</summary>
    private Task<decimal> UltimoValorDomicilioAsync(int planillaId, CancellationToken cancelacion) =>
        _contexto.PlanillasRuta.AsNoTracking()
            .Where(p => p.ValorDomicilio > 0 && p.UsuarioVendedorId == _contexto.PlanillasRuta
                .Where(x => x.Id == planillaId).Select(x => x.UsuarioVendedorId).First())
            .OrderByDescending(p => p.Fecha).Select(p => p.ValorDomicilio).FirstOrDefaultAsync(cancelacion);

    public async Task<PreciosVentaDto> ObtenerCargueAsync(int id, CancellationToken cancelacion)
    {
        var planilla = await Visibles(_contexto.PlanillasRuta.AsNoTracking()).Where(p => p.Id == id)
                           .Select(p => new { p.Cerrada, p.CarguesRegistrados, p.ListaPrecioId }).FirstOrDefaultAsync(cancelacion)
                       ?? throw new RecursoNoEncontradoException(RecursoPlanilla, id);
        ValidarCargue(planilla.Cerrada, planilla.CarguesRegistrados);

        var lista = await ListaAsync(planilla.ListaPrecioId, cancelacion);
        var referencias = await _contexto.Referencias.AsNoTracking().Where(r => r.Activo).OrderBy(r => r.Nombre)
            .Select(r => new { r.Id, r.Codigo, r.Nombre, r.PrecioVenta, r.StockActual }).ToListAsync(cancelacion);
        return new PreciosVentaDto(null, PreciosLista.NombreDe(lista), referencias.Select(r => new PrecioVentaDto(
            r.Id, r.Codigo, r.Nombre, PreciosLista.Precio(lista, r.Id, r.PrecioVenta), r.StockActual)).ToList(), []);
    }

    /// <summary>
    /// La planilla con sus filas. Abierta: todas las referencias activas (para cargar o imprimir en blanco) con el precio
    /// de hoy en su lista. Cerrada: solo lo que llevó, al precio con que se cerró.
    /// </summary>
    private async Task<PlanillaRutaDto?> ProyectarAsync(IQueryable<PlanillaRuta> consulta, CancellationToken cancelacion)
    {
        var p = await Visibles(consulta.AsNoTracking())
            .Select(p => new
            {
                p.Id, p.Fecha, p.ListaPrecioId, p.CarguesRegistrados, p.Cerrada, p.FechaCierre,
                p.CantidadDomicilios, p.ValorDomicilio, p.Descuentos, p.MotivoDescuentos,
                Vendedor = p.Vendedor!.Nombres + " " + p.Vendedor.Apellidos,
                Lista = p.ListaPrecio == null ? null : p.ListaPrecio.Nombre,
                Lineas = p.Lineas.Select(l => new
                {
                    l.ReferenciaId, l.Referencia!.Codigo, l.Referencia.Nombre, l.Referencia.PrecioVenta,
                    l.Ayer, l.Cargue1, l.Cargue2, l.Cargue3, l.Devoluciones, l.Cambios, l.Queda, l.PrecioUnitario
                }).ToList()
            })
            .FirstOrDefaultAsync(cancelacion);
        if (p is null) return null;

        var aClientes = await CarroRuta.VendidoAClientesAsync(_contexto, p.Id, cancelacion);
        var filas = p.Lineas.Select(l => new FilaPlanillaDto(l.ReferenciaId, l.Codigo, l.Nombre, l.PrecioUnitario, l.Ayer,
            [l.Cargue1, l.Cargue2, l.Cargue3], l.Devoluciones, l.Cambios, l.Queda, aClientes.GetValueOrDefault(l.ReferenciaId))).ToList();
        var nombreLista = p.Lista ?? PreciosLista.PrecioBase;

        if (!p.Cerrada)
        {
            var lista = await ListaAsync(p.ListaPrecioId, cancelacion);
            nombreLista = PreciosLista.NombreDe(lista);
            var precios = p.Lineas.ToDictionary(l => l.ReferenciaId, l => l.PrecioVenta);
            var conLinea = precios.Keys.ToList();
            var otras = await _contexto.Referencias.AsNoTracking().Where(r => r.Activo && !conLinea.Contains(r.Id))
                .Select(r => new { r.Id, r.Codigo, r.Nombre, r.PrecioVenta }).ToListAsync(cancelacion);
            var sinCargues = new decimal[ReglasPlanillaRuta.CarguesPorDia];
            filas = filas.Select(f => f with { Precio = PreciosLista.Precio(lista, f.ReferenciaId, precios[f.ReferenciaId]) })
                .Concat(otras.Select(r => new FilaPlanillaDto(r.Id, r.Codigo, r.Nombre,
                    PreciosLista.Precio(lista, r.Id, r.PrecioVenta), 0, sinCargues, 0, 0, 0, 0)))
                .ToList();
        }

        var ventasClientes = await _contexto.Ventas.AsNoTracking().Where(v => v.PlanillaRutaId == p.Id && !v.Anulada)
            .SumAsync(v => v.Total, cancelacion);
        IReadOnlyList<DineroPlanillaDto> dinero = p.Cerrada ? await _caja.DineroDePlanillaAsync(p.Id, cancelacion) : [];
        return new PlanillaRutaDto(p.Id, p.Fecha, p.Vendedor, nombreLista, p.CarguesRegistrados, p.Cerrada, p.FechaCierre,
            filas.OrderBy(f => f.Nombre).ToList(), p.CantidadDomicilios, p.ValorDomicilio, p.Descuentos, p.MotivoDescuentos,
            dinero, ventasClientes);
    }

    private async Task<PreciosLista?> ListaAsync(int? listaId, CancellationToken cancelacion) =>
        listaId is { } id ? await PreciosLista.CargarAsync(_contexto.ListasPrecios.Where(l => l.Id == id), cancelacion) : null;

    /// <summary>La planilla del vendedor después de ese día, si ya hay una (null si no).</summary>
    private Task<DateOnly?> PosteriorAsync(int vendedorId, DateOnly fecha, CancellationToken cancelacion) =>
        _contexto.PlanillasRuta.Where(p => p.UsuarioVendedorId == vendedorId && p.Fecha > fecha)
            .OrderBy(p => p.Fecha).Select(p => (DateOnly?)p.Fecha).FirstOrDefaultAsync(cancelacion);

    /// <summary>Por qué no se puede abrir la planilla de ese día (null si se puede).</summary>
    private async Task<string?> BloqueoParaAbrirAsync(int vendedorId, DateOnly fecha, CancellationToken cancelacion)
    {
        if (fecha > DateOnly.FromDateTime(DateTime.Today)) return "No se abre la planilla de un día que no ha llegado.";
        var ultima = await _contexto.PlanillasRuta.Where(p => p.UsuarioVendedorId == vendedorId)
            .OrderByDescending(p => p.Fecha).Select(p => new { p.Fecha, p.Cerrada }).FirstOrDefaultAsync(cancelacion);
        if (ultima is null) return null;
        if (ultima.Fecha == fecha) return "Ya hay una planilla ese día.";
        if (ultima.Fecha > fecha) return $"Ya hay una planilla del {Formatos.Dia(ultima.Fecha)}: no se abre la de un día anterior.";
        if (!ultima.Cerrada) return $"Primero cierra la planilla del {Formatos.Dia(ultima.Fecha)}.";
        return null;
    }

    // ---------------------------------------------------------------- Abrir
    public async Task<int> AbrirAsync(AbrirPlanillaDto datos)
    {
        var vendedor = await VendedorAsync(datos.VendedorId, CancellationToken.None);
        var fecha = datos.Fecha!.Value;
        if (await BloqueoParaAbrirAsync(vendedor.Id, fecha, CancellationToken.None) is { } bloqueo)
            throw new ReglaNegocioException(bloqueo);
        if (datos.ListaPrecioId is { } listaId && !await _contexto.ListasPrecios.AnyAsync(l => l.Id == listaId && l.Activo))
            throw new RecursoNoEncontradoException(RecursoLista, listaId);

        // «Ayer»: lo que le quedó en el vehículo al cerrar su planilla anterior, al costo con que lo llevaba.
        var quedo = await _contexto.PlanillasRutaReferencias.AsNoTracking()
            .Where(l => l.Queda > 0 && l.PlanillaRuta!.UsuarioVendedorId == vendedor.Id
                        && l.PlanillaRuta.Fecha == _contexto.PlanillasRuta
                            .Where(p => p.UsuarioVendedorId == vendedor.Id).Max(p => p.Fecha))
            .Select(l => new PlanillaRutaReferencia { ReferenciaId = l.ReferenciaId, Ayer = l.Queda, CostoUnitario = l.CostoUnitario })
            .ToListAsync();

        var planilla = new PlanillaRuta
        {
            Fecha = fecha,
            UsuarioVendedorId = vendedor.Id,
            ListaPrecioId = datos.ListaPrecioId,
            UsuarioRegistroId = UsuarioId,
            Lineas = quedo
        };
        _contexto.PlanillasRuta.Add(planilla);
        await _contexto.SaveChangesAsync();
        return planilla.Id;
    }

    // ---------------------------------------------------------------- Cargues
    private static void ValidarCargue(bool cerrada, int carguesRegistrados)
    {
        if (cerrada) throw new ConflictoException("La planilla ya está cerrada.");
        if (carguesRegistrados >= ReglasPlanillaRuta.CarguesPorDia)
            throw new ReglaNegocioException($"Ya se registraron los {ReglasPlanillaRuta.CarguesPorDia} cargues del día.");
    }

    public async Task<int> RegistrarCargueAsync(int id, CarguePlanillaDto datos)
    {
        var planilla = await PlanillaParaCambiarAsync(id);
        ValidarCargue(planilla.Cerrada, planilla.CarguesRegistrados);
        if (datos.Lineas.GroupBy(l => l.ReferenciaId).Any(g => g.Count() > 1))
            throw new ReglaNegocioException("Una referencia está repetida en el cargue.");

        var ids = datos.Lineas.Select(l => l.ReferenciaId).ToList();
        var referencias = await _contexto.Referencias.Where(r => ids.Contains(r.Id) && r.Activo).ToDictionaryAsync(r => r.Id);
        if (referencias.Count != ids.Count)
            throw new ReglaNegocioException("Alguna referencia ya no se vende. Recarga la página.");
        var faltantes = datos.Lineas.Where(l => l.Cantidad > referencias[l.ReferenciaId].StockActual)
            .Select(l => $"{referencias[l.ReferenciaId].Nombre} (cargas {l.Cantidad:0.##}, hay {referencias[l.ReferenciaId].StockActual:0.##})")
            .ToList();
        if (faltantes.Count > 0)
            throw new ReglaNegocioException(
                $"En la planta no alcanza: {string.Join("; ", faltantes)}. Primero registra lo producido o cuenta en Producción.");

        var numero = ++planilla.CarguesRegistrados;
        var ahora = DateTime.Now;
        foreach (var dato in datos.Lineas)
        {
            var referencia = referencias[dato.ReferenciaId];
            var linea = planilla.Lineas.FirstOrDefault(l => l.ReferenciaId == referencia.Id);
            if (linea is null)
            {
                linea = new PlanillaRutaReferencia { ReferenciaId = referencia.Id, CostoUnitario = referencia.CostoPromedio };
                planilla.Lineas.Add(linea);
            }
            else
            {
                linea.CostoUnitario = ReglasProduccion.CostoPromedio(ReglasPlanillaRuta.Disponible(linea), linea.CostoUnitario,
                    dato.Cantidad, referencia.CostoPromedio);
            }
            ReglasPlanillaRuta.SumarCargue(linea, numero, dato.Cantidad);
            referencia.StockActual -= dato.Cantidad;
            _contexto.MovimientosReferencias.Add(Movimiento(referencia.Id, TipoMovimiento.Salida, MotivoMovimientoReferencia.Cargue,
                dato.Cantidad, referencia.CostoPromedio, ahora, planilla.Id));
        }

        // Un solo SaveChanges: el cargue y la salida del producto terminado se guardan juntos o nada.
        await _contexto.SaveChangesAsync();
        return numero;
    }

    // ---------------------------------------------------------------- Cerrar y reabrir
    public async Task<decimal> CerrarAsync(int id, CerrarPlanillaDto datos)
    {
        var planilla = await PlanillaParaCambiarAsync(id);
        if (planilla.Cerrada) throw new ConflictoException("La planilla ya está cerrada.");
        if (datos.Lineas.GroupBy(l => l.ReferenciaId).Any(g => g.Count() > 1))
            throw new ReglaNegocioException("Una referencia está repetida en el cierre.");
        var lineas = planilla.Lineas.ToDictionary(l => l.ReferenciaId);
        if (datos.Lineas.Any(d => !lineas.ContainsKey(d.ReferenciaId)))
            throw new ReglaNegocioException("Una referencia no está en la planilla. Recarga la página.");

        var descuentos = datos.Descuentos;
        var motivoDescuentos = ReglasCaja.TextoOpcional(datos.MotivoDescuentos);
        if (descuentos > 0 && motivoDescuentos is null) throw new ReglaNegocioException("Escribe el motivo de los descuentos.");

        var cierre = datos.Lineas.ToDictionary(d => d.ReferenciaId);
        var aClientes = await CarroRuta.VendidoAClientesAsync(_contexto, planilla.Id, CancellationToken.None);
        var excedidas = planilla.Lineas
            .Where(l => cierre.TryGetValue(l.ReferenciaId, out var d)
                        && d.Devoluciones + d.Cambios + d.Queda > CarroRuta.PorVender(l, aClientes))
            .Select(l => $"{l.Referencia!.Nombre} (le quedan {CarroRuta.PorVender(l, aClientes):0.##})")
            .ToList();
        if (excedidas.Count > 0)
            throw new ReglaNegocioException(
                $"Devoluciones, cambios y lo que queda no pueden pasar de lo que llevó menos lo vendido a clientes: {string.Join("; ", excedidas)}.");

        var lista = await ListaAsync(planilla.ListaPrecioId, CancellationToken.None);
        var ahora = DateTime.Now;
        foreach (var linea in planilla.Lineas)
        {
            var dato = cierre.GetValueOrDefault(linea.ReferenciaId);
            var referencia = linea.Referencia!;
            linea.Devoluciones = dato?.Devoluciones ?? 0;
            linea.Cambios = dato?.Cambios ?? 0;
            linea.Queda = dato?.Queda ?? 0;
            linea.VendidoClientes = aClientes.GetValueOrDefault(linea.ReferenciaId);
            linea.PrecioUnitario = PreciosLista.Precio(lista, referencia.Id, referencia.PrecioVenta);
            if (linea.Devoluciones <= 0) continue;

            referencia.CostoPromedio = ReglasProduccion.CostoPromedio(referencia.StockActual, referencia.CostoPromedio,
                linea.Devoluciones, linea.CostoUnitario);
            referencia.StockActual += linea.Devoluciones;
            _contexto.MovimientosReferencias.Add(Movimiento(referencia.Id, TipoMovimiento.Entrada, MotivoMovimientoReferencia.Devolucion,
                linea.Devoluciones, linea.CostoUnitario, ahora, planilla.Id));
        }
        planilla.CantidadDomicilios = datos.CantidadDomicilios;
        planilla.ValorDomicilio = datos.ValorDomicilio;
        planilla.Descuentos = descuentos;
        planilla.MotivoDescuentos = descuentos > 0 ? motivoDescuentos : null;
        planilla.Total = ReglasPlanillaRuta.Total(planilla.Lineas.Sum(l => ReglasPlanillaRuta.Vendido(l) * l.PrecioUnitario),
            planilla.CantidadDomicilios, planilla.ValorDomicilio, planilla.Descuentos);
        if (planilla.Total < 0)
            throw new ReglaNegocioException($"Los descuentos pasan de lo vendido más los domicilios ({Formatos.Pesos(planilla.Total + descuentos)}).");
        planilla.Cerrada = true;
        planilla.FechaCierre = ahora;
        planilla.UsuarioCierreId = UsuarioId;
        await _caja.RegistrarPlanillaAsync(planilla, datos.Transferencias, datos.Gastos);
        await _contexto.SaveChangesAsync();
        return planilla.Total;
    }

    /// <summary>
    /// Solo el administrador (la API lo exige). Las devoluciones salen otra vez de la planta, de vuelta a la ruta; lo
    /// vendido sale de las cajas a las que entró y los gastos de la ruta se reversan. Domicilios y descuentos quedan
    /// escritos para el próximo cierre.
    /// </summary>
    public async Task ReabrirAsync(int id)
    {
        var planilla = await PlanillaParaCambiarAsync(id);
        if (!planilla.Cerrada) throw new ConflictoException("La planilla está abierta.");
        if (await PosteriorAsync(planilla.UsuarioVendedorId, planilla.Fecha, CancellationToken.None) is { } posterior)
            throw new ConflictoException($"Ya se abrió la planilla del {Formatos.Dia(posterior)} con lo que quedó: esta no se puede reabrir.");

        var devueltas = planilla.Lineas.Where(l => l.Devoluciones > 0).ToList();
        var faltantes = devueltas.Where(l => l.Devoluciones > l.Referencia!.StockActual)
            .Select(l => $"{l.Referencia!.Nombre} (devolvió {l.Devoluciones:0.##}, hay {l.Referencia.StockActual:0.##})").ToList();
        if (faltantes.Count > 0)
            throw new ReglaNegocioException($"Lo devuelto ya no está en la planta: {string.Join("; ", faltantes)}.");

        var ahora = DateTime.Now;
        foreach (var linea in devueltas)
        {
            var referencia = linea.Referencia!;
            referencia.StockActual -= linea.Devoluciones;
            _contexto.MovimientosReferencias.Add(Movimiento(referencia.Id, TipoMovimiento.Salida, MotivoMovimientoReferencia.Cargue,
                linea.Devoluciones, referencia.CostoPromedio, ahora, planilla.Id));
        }
        foreach (var linea in planilla.Lineas) linea.VendidoClientes = 0;
        planilla.Cerrada = false;
        planilla.Total = 0;
        planilla.FechaCierre = null;
        planilla.UsuarioCierreId = null;
        await _caja.ReversarPlanillaAsync(planilla.Id);
        await _contexto.SaveChangesAsync();
    }

    private async Task<PlanillaRuta> PlanillaParaCambiarAsync(int id) =>
        await Visibles(_contexto.PlanillasRuta).Include(p => p.Lineas).ThenInclude(l => l.Referencia)
            .FirstOrDefaultAsync(p => p.Id == id)
        ?? throw new RecursoNoEncontradoException(RecursoPlanilla, id);

    private MovimientoReferencia Movimiento(int referenciaId, TipoMovimiento tipo, MotivoMovimientoReferencia motivo,
        decimal cantidad, decimal costoUnitario, DateTime fecha, int planillaId) => new()
    {
        ReferenciaId = referenciaId,
        Tipo = tipo,
        Motivo = motivo,
        Cantidad = cantidad,
        CostoUnitario = costoUnitario,
        FechaMovimiento = fecha,
        PlanillaRutaId = planillaId,
        UsuarioRegistroId = UsuarioId
    };
}
