using System.Linq.Expressions;
using Alimia.Api.Data;
using Alimia.Api.Excepciones;
using Alimia.Api.Models;
using Alimia.Api.Views.Ayudantes;
using Microsoft.EntityFrameworkCore;

namespace Alimia.Api.Servicios.Cajas;

/// <summary>
/// Caja: cajas de efectivo y cuentas con su saldo (la suma de sus movimientos), ingresos y egresos que escribe la
/// persona con su categoría, transferencias entre cajas y el cuadre (contar la plata y dejar la diferencia como ajuste).
/// Cada persona ve las cajas a su cargo; el administrador, todas, y es quien crea cajas y categorías (la API lo exige).
/// </summary>
public class CajaServicio : ICajaServicio
{
    private const string RecursoCaja = "La caja";
    private const string RecursoCategoria = "La categoría";
    private const int MovimientosPorPagina = 15;

    private readonly AlimiaDbContext _contexto;
    private readonly AccesoCajas _acceso;

    public CajaServicio(AlimiaDbContext contexto, AccesoCajas acceso)
    {
        _contexto = contexto;
        _acceso = acceso;
    }

    private int UsuarioId => _acceso.UsuarioId;

    // ---------------------------------------------------------------- Cajas
    public async Task<IReadOnlyList<CajaDto>> ListarCajasAsync(CancellationToken cancelacion) =>
        await _acceso.Proyectar(_acceso.Visibles()).ToListAsync(cancelacion);

    public async Task<CajaDto> ObtenerCajaAsync(int id, CancellationToken cancelacion) =>
        await _acceso.Proyectar(_acceso.Visibles().Where(c => c.Id == id)).FirstOrDefaultAsync(cancelacion)
        ?? throw new RecursoNoEncontradoException(RecursoCaja, id);

    public async Task<IReadOnlyList<CajaOpcionDto>> ListarDestinosAsync(CancellationToken cancelacion) =>
        await _contexto.Cajas.AsNoTracking().Where(c => c.Activo).OrderBy(c => c.Nombre)
            .Select(c => new CajaOpcionDto(c.Id, c.Nombre)).ToListAsync(cancelacion);

    /// <summary>Quien tiene la opción Caja o es administrador, activo y de la empresa (el Desarrollador global no maneja cajas).</summary>
    private IQueryable<Usuario> Responsables() => _contexto.Usuarios.Where(u => u.Activo && u.EmpresaId != null
        && (u.Rol!.NivelAcceso >= NivelesAcceso.Supervisor || u.Rol.Modulos.Any(m => m.Modulo == ModulosSistema.Caja)));

    public async Task<IReadOnlyList<ResponsableDto>> ListarResponsablesAsync(CancellationToken cancelacion) =>
        await Responsables().AsNoTracking().OrderBy(u => u.Nombres).ThenBy(u => u.Apellidos)
            .Select(u => new ResponsableDto(u.Id, u.Nombres + " " + u.Apellidos)).ToListAsync(cancelacion);

    public async Task CrearCajaAsync(CajaGuardarDto datos)
    {
        // Marcar principal quita la marca a la anterior antes de guardar: va todo junto o nada.
        await using var transaccion = await _contexto.Database.BeginTransactionAsync();
        var caja = new Caja();
        await CopiarDatosAsync(datos, caja);
        _contexto.Cajas.Add(caja);
        if (datos.SaldoInicial > 0)
            _contexto.MovimientosCaja.Add(new MovimientoCaja
            {
                Caja = caja,
                Tipo = TipoMovimientoCaja.Ingreso,
                Motivo = MotivoMovimientoCaja.Apertura,
                Valor = datos.SaldoInicial,
                Fecha = DateOnly.FromDateTime(DateTime.Today),
                UsuarioRegistroId = UsuarioId
            });
        await _contexto.SaveChangesAsync();
        await transaccion.CommitAsync();
    }

    public async Task ActualizarCajaAsync(int id, CajaGuardarDto datos)
    {
        await using var transaccion = await _contexto.Database.BeginTransactionAsync();
        var caja = await _contexto.Cajas.FirstOrDefaultAsync(c => c.Id == id && c.Activo)
                   ?? throw new RecursoNoEncontradoException(RecursoCaja, id);
        if (caja.Principal && !datos.Principal)
            throw new ReglaNegocioException("Siempre hay una caja principal: para quitársela a esta, marca otra como principal.");
        await CopiarDatosAsync(datos, caja);
        caja.FechaModificacion = DateTime.Now;
        await _contexto.SaveChangesAsync();
        await transaccion.CommitAsync();
    }

    /// <summary>No se puede la principal ni una con plata: primero se transfiere lo que tiene.</summary>
    public async Task DesactivarCajaAsync(int id)
    {
        var caja = await _contexto.Cajas.FirstOrDefaultAsync(c => c.Id == id && c.Activo)
                   ?? throw new RecursoNoEncontradoException(RecursoCaja, id);
        if (caja.Principal)
            throw new ConflictoException($"{caja.Nombre} es la caja principal: marca otra como principal antes de desactivarla.");
        var saldo = await _acceso.SaldoAsync(id);
        if (saldo != 0)
            throw new ConflictoException($"{caja.Nombre} tiene {Formatos.Pesos(saldo)}. Transfiérelos a otra caja antes de desactivarla.");
        caja.Activo = false;
        caja.FechaModificacion = DateTime.Now;
        await _contexto.SaveChangesAsync();
    }

    private async Task CopiarDatosAsync(CajaGuardarDto datos, Caja caja)
    {
        var nombre = datos.Nombre.Trim();
        if (await _contexto.Cajas.AnyAsync(c => c.Nombre == nombre && c.Id != caja.Id))
            throw new ConflictoException($"Ya existe una caja llamada {nombre}.");
        if (datos.Principal && datos.Tipo != TipoCaja.Efectivo)
            throw new ReglaNegocioException("La caja principal es de efectivo: ahí entra el efectivo de quien no tiene caja.");
        if (datos.UsuarioResponsableId is { } responsableId)
        {
            if (!await Responsables().AnyAsync(u => u.Id == responsableId))
                throw new ReglaNegocioException("El responsable no tiene la opción Caja o ya no está activo.");
            if (datos.Tipo == TipoCaja.Efectivo && await _contexto.Cajas.Where(c => c.Activo && c.Tipo == TipoCaja.Efectivo
                    && c.UsuarioResponsableId == responsableId && c.Id != caja.Id).Select(c => c.Nombre).FirstOrDefaultAsync() is { } otra)
                throw new ConflictoException($"Esa persona ya tiene la caja de efectivo {otra}: a ella entra lo que vende en efectivo.");
        }
        if (datos.Principal && !caja.Principal)
            await _contexto.Cajas.Where(c => c.Principal && c.Activo)
                .ExecuteUpdateAsync(c => c.SetProperty(x => x.Principal, false).SetProperty(x => x.FechaModificacion, DateTime.Now));

        caja.Nombre = nombre;
        caja.Tipo = datos.Tipo;
        caja.UsuarioResponsableId = datos.UsuarioResponsableId;
        caja.Principal = datos.Principal;
    }

    // ---------------------------------------------------------------- Categorías
    public async Task<IReadOnlyList<CategoriaCajaDto>> ListarCategoriasAsync(CancellationToken cancelacion) =>
        await CategoriasActivas().OrderBy(c => c.Nombre).Select(CategoriaADto).ToListAsync(cancelacion);

    public async Task<CategoriaCajaDto> ObtenerCategoriaAsync(int id, CancellationToken cancelacion) =>
        await CategoriasActivas().Where(c => c.Id == id).Select(CategoriaADto).FirstOrDefaultAsync(cancelacion)
        ?? throw new RecursoNoEncontradoException(RecursoCategoria, id);

    public async Task CrearCategoriaAsync(CategoriaCajaGuardarDto datos)
    {
        var categoria = new CategoriaCaja();
        await CopiarDatosAsync(datos, categoria);
        _contexto.CategoriasCaja.Add(categoria);
        await _contexto.SaveChangesAsync();
    }

    public async Task ActualizarCategoriaAsync(int id, CategoriaCajaGuardarDto datos)
    {
        var categoria = await _contexto.CategoriasCaja.FirstOrDefaultAsync(c => c.Id == id && c.Activo)
                        ?? throw new RecursoNoEncontradoException(RecursoCategoria, id);
        await CopiarDatosAsync(datos, categoria);
        categoria.FechaModificacion = DateTime.Now;
        await _contexto.SaveChangesAsync();
    }

    /// <summary>Ya no se puede elegir; los movimientos que la usan la conservan.</summary>
    public async Task DesactivarCategoriaAsync(int id)
    {
        var categoria = await _contexto.CategoriasCaja.FirstOrDefaultAsync(c => c.Id == id && c.Activo)
                        ?? throw new RecursoNoEncontradoException(RecursoCategoria, id);
        categoria.Activo = false;
        categoria.FechaModificacion = DateTime.Now;
        await _contexto.SaveChangesAsync();
    }

    private IQueryable<CategoriaCaja> CategoriasActivas() => _contexto.CategoriasCaja.AsNoTracking().Where(c => c.Activo);

    private static readonly Expression<Func<CategoriaCaja, CategoriaCajaDto>> CategoriaADto =
        c => new CategoriaCajaDto(c.Id, c.Nombre, c.Area, c.Clasificacion);

    private async Task CopiarDatosAsync(CategoriaCajaGuardarDto datos, CategoriaCaja categoria)
    {
        var nombre = datos.Nombre.Trim();
        if (await _contexto.CategoriasCaja.AnyAsync(c => c.Nombre == nombre && c.Id != categoria.Id))
            throw new ConflictoException($"Ya existe una categoría llamada {nombre}.");
        categoria.Nombre = nombre;
        categoria.Area = datos.Area;
        categoria.Clasificacion = datos.Clasificacion;
    }

    // ---------------------------------------------------------------- Movimientos
    public async Task<MovimientosDiaDto> ListarMovimientosAsync(DateOnly fecha, int? cajaId, int pagina, CancellationToken cancelacion)
    {
        var cajas = _acceso.Visibles();
        if (cajaId is { } id) cajas = cajas.Where(c => c.Id == id);
        var delDia = _contexto.MovimientosCaja.AsNoTracking().Where(m => m.Fecha == fecha && cajas.Any(c => c.Id == m.CajaId));

        var ingresos = await delDia.Where(m => m.Tipo == TipoMovimientoCaja.Ingreso).SumAsync(m => m.Valor, cancelacion);
        var egresos = await delDia.Where(m => m.Tipo == TipoMovimientoCaja.Egreso).SumAsync(m => m.Valor, cancelacion);
        var cantidad = await delDia.CountAsync(cancelacion);
        var paginas = Math.Max(1, (int)Math.Ceiling(cantidad / (double)MovimientosPorPagina));
        var actual = Math.Clamp(pagina, 1, paginas);
        var filas = await delDia.OrderByDescending(m => m.FechaRegistro).ThenByDescending(m => m.Id)
            .Skip((actual - 1) * MovimientosPorPagina).Take(MovimientosPorPagina)
            .Select(m => new
            {
                m.Id, m.FechaRegistro, Caja = m.Caja!.Nombre, m.Tipo, m.Motivo, m.Descripcion, m.Valor, m.VentaId,
                Categoria = m.Categoria == null ? null : m.Categoria.Nombre,
                FechaPlanilla = m.PlanillaRuta == null ? (DateOnly?)null : m.PlanillaRuta.Fecha,
                CajaRelacionada = m.CajaRelacionada == null ? null : m.CajaRelacionada.Nombre,
                Cliente = m.Venta == null || m.Venta.Cliente == null ? null : m.Venta.Cliente.Nombre,
                m.PedidoId,
                Proveedor = m.Pedido == null ? null : m.Pedido.Proveedor!.Nombre,
                Vendedor = m.Vendedor == null ? null : m.Vendedor.Nombres + " " + m.Vendedor.Apellidos,
                Registro = m.Registro!.Nombres + " " + m.Registro.Apellidos
            })
            .ToListAsync(cancelacion);
        var movimientos = filas.Select(m => new MovimientoCajaDto(m.Id, m.FechaRegistro, m.Caja, m.Tipo,
            ReglasCaja.Concepto(new ReglasCaja.DatosConcepto(m.Tipo, m.Motivo, m.Categoria, m.VentaId,
                m.FechaPlanilla, m.CajaRelacionada, m.Cliente, m.PedidoId, m.Proveedor, m.Vendedor)),
            m.Descripcion, m.Registro, m.Valor)).ToList();

        return new MovimientosDiaDto(fecha, new PaginaResultado<MovimientoCajaDto>(movimientos, cantidad, actual, MovimientosPorPagina),
            ingresos, egresos);
    }

    public async Task RegistrarMovimientoAsync(MovimientoManualDto datos)
    {
        var hoy = DateOnly.FromDateTime(DateTime.Today);
        if (datos.Fecha > hoy) throw new ReglaNegocioException("La fecha no puede ser posterior a hoy.");
        var caja = await _acceso.VisibleAsync(datos.CajaId);
        var categoria = await _contexto.CategoriasCaja.AsNoTracking().FirstOrDefaultAsync(c => c.Id == datos.CategoriaCajaId && c.Activo)
                        ?? throw new RecursoNoEncontradoException(RecursoCategoria, datos.CategoriaCajaId);
        if (!ReglasCaja.Corresponde(datos.Tipo, categoria.Clasificacion))
            throw new ReglaNegocioException(datos.Tipo == TipoMovimientoCaja.Ingreso
                ? $"{categoria.Nombre} es de costo o gasto: elige una categoría de ingreso."
                : $"{categoria.Nombre} es de ingreso: elige una categoría de costo o gasto.");
        if (datos.Tipo == TipoMovimientoCaja.Egreso) await _acceso.ValidarAlcanzaAsync(caja, datos.Valor);

        _contexto.MovimientosCaja.Add(new MovimientoCaja
        {
            CajaId = caja.Id,
            Tipo = datos.Tipo,
            Motivo = MotivoMovimientoCaja.Manual,
            Valor = datos.Valor,
            Fecha = datos.Fecha,
            CategoriaCajaId = categoria.Id,
            Descripcion = ReglasCaja.TextoOpcional(datos.Descripcion),
            UsuarioRegistroId = UsuarioId
        });
        await _contexto.SaveChangesAsync();
    }

    public async Task TransferirAsync(TransferenciaCajaDto datos)
    {
        if (datos.CajaOrigenId == datos.CajaDestinoId) throw new ReglaNegocioException("Elige una caja distinta a la de origen.");
        var origen = await _acceso.VisibleAsync(datos.CajaOrigenId);
        var destino = await _contexto.Cajas.AsNoTracking().FirstOrDefaultAsync(c => c.Id == datos.CajaDestinoId && c.Activo)
                      ?? throw new RecursoNoEncontradoException(RecursoCaja, datos.CajaDestinoId);
        await _acceso.ValidarAlcanzaAsync(origen, datos.Valor);

        var descripcion = ReglasCaja.TextoOpcional(datos.Descripcion);
        var hoy = DateOnly.FromDateTime(DateTime.Today);
        foreach (var (cajaId, tipo, otra) in new[]
                 { (origen.Id, TipoMovimientoCaja.Egreso, destino.Id), (destino.Id, TipoMovimientoCaja.Ingreso, origen.Id) })
            _contexto.MovimientosCaja.Add(new MovimientoCaja
            {
                CajaId = cajaId,
                Tipo = tipo,
                Motivo = MotivoMovimientoCaja.Transferencia,
                Valor = datos.Valor,
                Fecha = hoy,
                Descripcion = descripcion,
                CajaRelacionadaId = otra,
                UsuarioRegistroId = UsuarioId
            });
        // Un solo SaveChanges: sale de una y entra a la otra, o nada.
        await _contexto.SaveChangesAsync();
    }

    /// <summary>Guarda el conteo y, si no cuadra, la diferencia como movimiento: así el saldo queda igual a lo contado.</summary>
    public async Task<CuadreResultadoDto> CuadrarAsync(int cajaId, CuadreCajaDto datos)
    {
        var caja = await _acceso.VisibleAsync(cajaId);
        var saldo = await _acceso.SaldoAsync(caja.Id);
        var cuadre = new CuadreCaja
        {
            CajaId = caja.Id,
            SaldoSistema = saldo,
            SaldoContado = datos.SaldoContado,
            Observacion = ReglasCaja.TextoOpcional(datos.Observacion),
            UsuarioRegistroId = UsuarioId
        };
        _contexto.CuadresCaja.Add(cuadre);
        var diferencia = datos.SaldoContado - saldo;
        if (diferencia != 0)
            _contexto.MovimientosCaja.Add(new MovimientoCaja
            {
                CajaId = caja.Id,
                Tipo = diferencia > 0 ? TipoMovimientoCaja.Ingreso : TipoMovimientoCaja.Egreso,
                Motivo = MotivoMovimientoCaja.Cuadre,
                Valor = Math.Abs(diferencia),
                Fecha = DateOnly.FromDateTime(DateTime.Today),
                Descripcion = cuadre.Observacion,
                Cuadre = cuadre,
                UsuarioRegistroId = UsuarioId
            });
        await _contexto.SaveChangesAsync();
        return new CuadreResultadoDto(caja.Nombre, saldo, datos.SaldoContado);
    }

    public async Task DarValeAsync(ValeDto datos)
    {
        var vendedor = await _contexto.Usuarios.AsNoTracking().Where(u => u.Id == datos.UsuarioVendedorId && u.Activo)
                           .Select(u => u.Nombres + " " + u.Apellidos).FirstOrDefaultAsync()
                       ?? throw new RecursoNoEncontradoException("El vendedor", datos.UsuarioVendedorId);
        var hoy = DateOnly.FromDateTime(DateTime.Today);
        var (desde, hasta) = ReglasComision.QuincenaDe(hoy);
        if (await _contexto.LiquidacionesComision.AnyAsync(l => l.UsuarioVendedorId == datos.UsuarioVendedorId && l.Desde == desde))
            throw new ConflictoException($"La quincena de {vendedor} ya se pagó. Desde el {Formatos.Dia(hasta.AddDays(1))} el vale cuenta para la siguiente.");
        var caja = await _acceso.VisibleAsync(datos.CajaId);
        await _acceso.ValidarAlcanzaAsync(caja, datos.Valor);

        _contexto.MovimientosCaja.Add(new MovimientoCaja
        {
            CajaId = caja.Id,
            Tipo = TipoMovimientoCaja.Egreso,
            Motivo = MotivoMovimientoCaja.Vale,
            Valor = datos.Valor,
            Fecha = hoy,
            Descripcion = ReglasCaja.TextoOpcional(datos.Descripcion),
            UsuarioVendedorId = datos.UsuarioVendedorId,
            UsuarioRegistroId = UsuarioId
        });
        await _contexto.SaveChangesAsync();
    }
}
