using Alimia.Api.Data;
using Alimia.Api.Excepciones;
using Alimia.Api.Models;
using Alimia.Api.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace Alimia.Api.Servicios.Produccion;

/// <summary>
/// Producción: el plan de cada día, registrar lo que salió (gasta los insumos de la receta y suma producto terminado)
/// y el producto terminado (existencias, costo promedio y conteo físico).
/// </summary>
public class ProduccionServicio : IProduccionServicio
{
    /// <summary>El producto terminado se cuenta por unidades (paquetes, porciones…).</summary>
    public const string UnidadTerminado = "und";
    private const string RecursoPlan = "El plan de producción";
    private const string RecursoReferencia = "La referencia";

    private readonly AlimiaDbContext _contexto;
    private readonly IHttpContextAccessor _http;

    public ProduccionServicio(AlimiaDbContext contexto, IHttpContextAccessor http)
    {
        _contexto = contexto;
        _http = http;
    }

    private int UsuarioId => (_http.HttpContext ?? throw new InvalidOperationException("Sin petición HTTP.")).User.UsuarioId();

    // ---------------------------------------------------------------- Plan del día

    /// <summary>
    /// Todas las referencias activas (y las del plan aunque ya no estén activas) con lo planeado y lo producido.
    /// Los insumos necesarios son los de lo que falta producir.
    /// </summary>
    public async Task<PlanDto> ObtenerPlanAsync(DateOnly fecha, CancellationToken cancelacion)
    {
        var plan = await _contexto.PlanesProduccion.AsNoTracking().Include(p => p.Referencias)
            .FirstOrDefaultAsync(p => p.Fecha == fecha, cancelacion);
        var enPlan = plan?.Referencias.Select(l => l.ReferenciaId).ToList() ?? [];
        var referencias = await _contexto.Referencias.AsNoTracking()
            .Where(r => r.Activo || enPlan.Contains(r.Id))
            .OrderBy(r => r.Nombre)
            .Select(r => new { r.Id, r.Codigo, r.Nombre })
            .ToListAsync(cancelacion);

        var lineas = referencias.Select(r =>
        {
            var linea = plan?.Referencias.FirstOrDefault(l => l.ReferenciaId == r.Id);
            return new LineaPlanDto(r.Id, r.Codigo, r.Nombre, linea?.CantidadPlaneada, linea?.CantidadProducida, linea?.CostoUnitario);
        }).ToList();

        var capacidad = plan?.Capacidad ?? await _contexto.PlanesProduccion.AsNoTracking()
            .OrderByDescending(p => p.Fecha).Select(p => (decimal?)p.Capacidad).FirstOrDefaultAsync(cancelacion);
        var porProducir = plan?.Referencias.Where(l => l.CantidadProducida is null && l.CantidadPlaneada > 0).ToList() ?? [];
        return new PlanDto(plan?.Id, fecha, capacidad, lineas, await InsumosNecesariosAsync(porProducir, cancelacion));
    }

    /// <summary>Suma lo que gasta cada referencia por producir y lo compara con lo que hay de cada insumo.</summary>
    private async Task<IReadOnlyList<InsumoNecesarioDto>> InsumosNecesariosAsync(
        IReadOnlyList<PlanProduccionReferencia> porProducir, CancellationToken cancelacion)
    {
        if (porProducir.Count == 0) return [];
        var ids = porProducir.Select(l => l.ReferenciaId).ToList();
        var referencias = await _contexto.Referencias.AsNoTracking()
            .Include(r => r.Receta).ThenInclude(l => l.Producto).ThenInclude(p => p!.UnidadMedida)
            .Where(r => ids.Contains(r.Id))
            .ToListAsync(cancelacion);

        return porProducir
            .SelectMany(l => ReglasProduccion.Gastos(referencias.First(r => r.Id == l.ReferenciaId), l.CantidadPlaneada))
            .GroupBy(g => g.Insumo.Id)
            .Select(g =>
            {
                var insumo = g.First().Insumo;
                return new InsumoNecesarioDto(insumo.Nombre, insumo.UnidadMedida!.Abreviatura, g.Sum(x => x.Cantidad), insumo.StockActual);
            })
            .OrderByDescending(i => i.Falta).ThenBy(i => i.Nombre)
            .ToList();
    }

    /// <summary>
    /// Crea o cambia el plan del día. Las referencias en 0 que aún no se producen salen del plan; las ya producidas se
    /// quedan (solo cambia lo planeado).
    /// </summary>
    public async Task GuardarPlanAsync(GuardarPlanDto datos)
    {
        var ids = datos.Lineas.Select(l => l.ReferenciaId).ToList();
        if (ids.Count != ids.Distinct().Count())
            throw new ReglaNegocioException("Una referencia está dos veces en el plan.");
        if (await _contexto.Referencias.CountAsync(r => ids.Contains(r.Id)) != ids.Count)
            throw new ReglaNegocioException("Una de las referencias del plan no existe.");

        var plan = await _contexto.PlanesProduccion.Include(p => p.Referencias).FirstOrDefaultAsync(p => p.Fecha == datos.Fecha);
        if (plan is null)
        {
            plan = new PlanProduccion { Fecha = datos.Fecha, UsuarioRegistroId = UsuarioId };
            _contexto.PlanesProduccion.Add(plan);
        }
        else
        {
            plan.FechaModificacion = DateTime.Now;
        }
        plan.Capacidad = datos.Capacidad;

        foreach (var dato in datos.Lineas)
        {
            var linea = plan.Referencias.FirstOrDefault(l => l.ReferenciaId == dato.ReferenciaId);
            if (linea is null && dato.Cantidad > 0)
                plan.Referencias.Add(new PlanProduccionReferencia { ReferenciaId = dato.ReferenciaId, CantidadPlaneada = dato.Cantidad });
            else if (linea is not null && dato.Cantidad == 0 && linea.CantidadProducida is null)
                _contexto.PlanesProduccionReferencias.Remove(linea);
            else if (linea is not null)
                linea.CantidadPlaneada = dato.Cantidad;
        }
        await _contexto.SaveChangesAsync();
    }

    // ---------------------------------------------------------------- Registrar lo producido

    /// <summary>
    /// Lo que salió de una referencia del plan: descuenta de la bodega lo que gasta según la receta (salida «Produccion»),
    /// suma esas unidades al producto terminado y les pone su costo (lo que costaron esos insumos ÷ lo producido).
    /// Si en el sistema no alcanza algún insumo no se registra nada: primero hay que poner al día la bodega.
    /// </summary>
    public async Task<ProducidoDto> RegistrarProducidoAsync(int planId, int referenciaId, decimal cantidad)
    {
        var linea = await _contexto.PlanesProduccionReferencias
                        .FirstOrDefaultAsync(l => l.PlanProduccionId == planId && l.ReferenciaId == referenciaId)
                    ?? throw new RecursoNoEncontradoException(RecursoPlan, planId);
        if (linea.CantidadProducida is not null)
            throw new ConflictoException("Lo producido de esta referencia ya está registrado. Si no cuadra, corrígelo con un conteo.");

        var referencia = await _contexto.Referencias
                             .Include(r => r.Receta).ThenInclude(l => l.Producto).ThenInclude(p => p!.UnidadMedida)
                             .FirstOrDefaultAsync(r => r.Id == referenciaId)
                         ?? throw new RecursoNoEncontradoException(RecursoReferencia, referenciaId);
        var gastos = ReglasProduccion.Gastos(referencia, cantidad);
        var faltantes = gastos.Where(g => g.Cantidad > g.Insumo.StockActual)
            .Select(g => $"{g.Insumo.Nombre} (necesita {g.Cantidad:0.##} {g.Insumo.UnidadMedida!.Abreviatura}, hay {g.Insumo.StockActual:0.##})")
            .ToList();
        if (faltantes.Count > 0)
            throw new ReglaNegocioException(
                $"En el sistema no alcanza: {string.Join("; ", faltantes)}. Registra la entrada que falta o haz un conteo en Registro.");

        var costoInsumos = 0m;
        foreach (var gasto in gastos)
        {
            costoInsumos += gasto.Cantidad * gasto.Insumo.PrecioCompra;
            var salida = ReglasInventario.RegistrarRetiro(gasto.Insumo, gasto.Cantidad, MotivoMovimiento.Produccion);
            salida.PlanProduccionId = planId;
            salida.UsuarioRegistroId = UsuarioId;
            _contexto.MovimientosInventario.Add(salida);
        }

        var costoUnitario = costoInsumos / cantidad;
        var ahora = DateTime.Now;
        referencia.CostoPromedio = ReglasProduccion.CostoPromedio(referencia.StockActual, referencia.CostoPromedio, cantidad, costoUnitario);
        referencia.StockActual += cantidad;
        _contexto.MovimientosReferencias.Add(new MovimientoReferencia
        {
            ReferenciaId = referenciaId,
            Tipo = TipoMovimiento.Entrada,
            Motivo = MotivoMovimientoReferencia.Produccion,
            Cantidad = cantidad,
            CostoUnitario = costoUnitario,
            FechaMovimiento = ahora,
            PlanProduccionId = planId,
            UsuarioRegistroId = UsuarioId
        });
        linea.CantidadProducida = cantidad;
        linea.CostoUnitario = costoUnitario;
        linea.FechaProduccion = ahora;
        linea.UsuarioProduccionId = UsuarioId;

        // Un solo SaveChanges: insumos, producto terminado y plan se guardan juntos o nada.
        await _contexto.SaveChangesAsync();
        return new ProducidoDto(referencia.Nombre, cantidad, costoUnitario);
    }

    // ---------------------------------------------------------------- Producto terminado

    public async Task<IReadOnlyList<ProductoTerminadoDto>> ListarTerminadoAsync(CancellationToken cancelacion) =>
        await _contexto.Referencias.AsNoTracking()
            .Where(r => r.Activo || r.StockActual > 0)
            .OrderBy(r => r.Nombre)
            .Select(r => new ProductoTerminadoDto(r.Id, r.Codigo, r.Nombre, r.StockActual, r.CostoPromedio))
            .ToListAsync(cancelacion);

    /// <summary>Conteo físico: las existencias quedan en lo contado y la diferencia, como ajuste con quién y cuándo.</summary>
    public async Task<ConteoRegistradoDto> ContarTerminadoAsync(ContarTerminadoDto datos)
    {
        var referencia = await _contexto.Referencias.FirstOrDefaultAsync(r => r.Id == datos.ReferenciaId)
                         ?? throw new RecursoNoEncontradoException(RecursoReferencia, datos.ReferenciaId);
        var sistema = referencia.StockActual;
        var diferencia = datos.CantidadContada - sistema;
        if (diferencia != 0)
        {
            referencia.StockActual = datos.CantidadContada;
            _contexto.MovimientosReferencias.Add(new MovimientoReferencia
            {
                ReferenciaId = referencia.Id,
                Tipo = diferencia > 0 ? TipoMovimiento.Entrada : TipoMovimiento.Salida,
                Motivo = MotivoMovimientoReferencia.Ajuste,
                Cantidad = Math.Abs(diferencia),
                CostoUnitario = referencia.CostoPromedio,
                FechaMovimiento = DateTime.Now,
                UsuarioRegistroId = UsuarioId
            });
            await _contexto.SaveChangesAsync();
        }
        return new ConteoRegistradoDto(referencia.Nombre, sistema, datos.CantidadContada, UnidadTerminado);
    }
}
