using Alimia.Api.Data;
using Alimia.Api.Excepciones;
using Alimia.Api.Models;
using Alimia.Api.Seguridad;
using Alimia.Api.Views.Ayudantes;
using Microsoft.EntityFrameworkCore;

namespace Alimia.Api.Servicios.Empresas;

/// <summary>
/// Empresas cliente (Administración › Empresas, solo el Desarrollador): crearlas con su primer Administrador, editar
/// sus datos, su tipo de sistema (POS, o completo con las opciones que se escojan) y las vistas de su Punto de venta, renovar su
/// membresía mensual, suspenderlas o reactivarlas, eliminarlas con todos sus datos (para las de prueba) y entrar a una para darle soporte. El Desarrollador es global: su sesión cambia de
/// empresa y todo lo que hace queda en la auditoría de esa empresa.
/// </summary>
public class EmpresaServicio : IEmpresaServicio
{
    private readonly AlimiaDbContext _contexto;
    private readonly IHttpContextAccessor _http;
    private readonly ContextoEmpresa _empresa;
    private readonly Auditoria _auditoria;

    public EmpresaServicio(AlimiaDbContext contexto, IHttpContextAccessor http, ContextoEmpresa empresa, Auditoria auditoria)
    {
        _contexto = contexto;
        _http = http;
        _empresa = empresa;
        _auditoria = auditoria;
    }

    private HttpContext Http => _http.HttpContext ?? throw new InvalidOperationException("Sin petición HTTP.");
    private int DesarrolladorId => Http.User.UsuarioId();

    public async Task<IReadOnlyList<EmpresaDto>> ListarAsync(CancellationToken cancelacion) =>
        await _contexto.Empresas.AsNoTracking().OrderBy(e => e.Nombre)
            .Select(e => new EmpresaDto(e.Id, e.Nombre, e.Nit, e.Activa, e.TipoSistema, e.FechaCreacion, e.MembresiaHasta))
            .ToListAsync(cancelacion);

    public async Task<EmpresaCreadaDto> CrearAsync(CrearEmpresaDto datos)
    {
        var cedula = datos.CedulaAdministrador.Trim();
        if (await _contexto.CedulasIngreso.AnyAsync(c => c.Cedula == cedula))
            throw new ConflictoException($"La cédula {cedula} ya tiene una cuenta en Alimia.");
        var modulos = ModulosElegidos(datos);

        var empresaSesion = _empresa.EmpresaId;
        await using var transaccion = await _contexto.Database.BeginTransactionAsync();
        var empresa = new Empresa();
        AplicarDatos(empresa, datos);
        _contexto.Empresas.Add(empresa);
        await _contexto.SaveChangesAsync();

        // Lo que sigue (datos iniciales, administrador y su auditoría) queda en la empresa nueva.
        _empresa.Usar(empresa.Id);
        var claveTemporal = Claves.GenerarTemporal();
        var administrador = new Usuario
        {
            Cedula = cedula,
            Nombres = datos.NombresAdministrador.Trim(),
            Apellidos = datos.ApellidosAdministrador.Trim(),
            Cargo = await DatosInicialesEmpresa.AgregarAsync(_contexto, datos.TipoNegocio),
            RolId = await _contexto.Roles.Where(r => r.NivelAcceso == NivelesAcceso.Total).Select(r => r.Id).FirstAsync(),
            Telefono = Limpiar(datos.TelefonoAdministrador),
            FechaIngreso = DateOnly.FromDateTime(DateTime.Today)
        };
        PoliticaClaves.Asignar(administrador, claveTemporal, debeCambiarla: true);
        _contexto.Usuarios.Add(administrador);
        _contexto.EmpresasModulos.AddRange(modulos.Select(m => new EmpresaModulo { EmpresaId = empresa.Id, Modulo = m }));
        await _contexto.SaveChangesAsync();
        await _auditoria.RegistrarYGuardarAsync(EventosAuditoria.EmpresaCreada, true, administrador,
            $"Empresa «{empresa.Nombre}» y su primer administrador, por el usuario {DesarrolladorId}");
        await transaccion.CommitAsync();
        _empresa.Usar(empresaSesion);

        return new EmpresaCreadaDto(empresa.Id, administrador.Cedula, claveTemporal);
    }

    /// <summary>Suspendida: sus sesiones se cierran en la siguiente petición y nadie de ella puede entrar. No se borra nada.</summary>
    public async Task CambiarActivaAsync(int id, CambiarActivoDto datos)
    {
        var empresa = await EmpresaAsync(id);
        empresa.Activa = datos.Activo;
        _auditoria.Registrar(datos.Activo ? EventosAuditoria.EmpresaReactivada : EventosAuditoria.EmpresaSuspendida, true,
            detalle: $"«{empresa.Nombre}» por el usuario {DesarrolladorId}");
        await _contexto.SaveChangesAsync();
    }

    /// <summary>La empresa pagó: queda activa hasta el mismo día del mes siguiente. Si estaba bloqueada, entra de inmediato.</summary>
    public async Task<MembresiaRenovadaDto> RenovarAsync(int id)
    {
        var empresa = await EmpresaAsync(id);
        if (empresa.MembresiaHasta is not { } anterior) throw new ReglaNegocioException("Esta empresa no tiene vencimiento. Ponle una fecha en «Editar».");
        var hasta = Membresia.Siguiente(anterior);
        empresa.MembresiaHasta = hasta;
        _auditoria.Registrar(EventosAuditoria.EmpresaRenovada, true,
            detalle: $"«{empresa.Nombre}»: membresía del {Formatos.Dia(anterior)} al {Formatos.Dia(hasta)}, por el usuario {DesarrolladorId}");
        await _contexto.SaveChangesAsync();
        return new MembresiaRenovadaDto(hasta);
    }

    /// <summary>
    /// Borra la empresa con todos sus datos (BaseDatos/eliminar_empresa.sql); sus sesiones se cierran en la siguiente
    /// petición. No tiene vuelta atrás. La auditoría queda en el panel general, porque la de la empresa se borra.
    /// </summary>
    public async Task EliminarAsync(int id)
    {
        var empresa = await EmpresaAsync(id);
        if (_empresa.EmpresaId == id) throw new ReglaNegocioException("Vuelve a tus empresas antes de eliminar en la que estás.");

        await _contexto.Database.ExecuteSqlInterpolatedAsync($"EXEC dbo.usp_EliminarEmpresa {id}");
        await _auditoria.RegistrarYGuardarAsync(EventosAuditoria.EmpresaEliminada, true,
            detalle: $"«{empresa.Nombre}» (Id {id}) con todos sus datos, por el usuario {DesarrolladorId}");
    }

    /// <summary>La sesión del Desarrollador pasa a trabajar con esa empresa (también si está suspendida, para revisarla).</summary>
    public async Task EntrarAsync(int id)
    {
        var empresa = await EmpresaAsync(id);
        var usuario = await _contexto.Usuarios.Include(u => u.Rol).FirstAsync(u => u.Id == DesarrolladorId);
        if (usuario.EmpresaId is not null) throw new AccesoDenegadoException("Solo las cuentas globales cambian de empresa.");

        _empresa.Usar(empresa.Id);
        await _auditoria.RegistrarYGuardarAsync(EventosAuditoria.EmpresaEntrada, true, usuario, $"Entró a «{empresa.Nombre}» para dar soporte");
        await Sesiones.IniciarAsync(Http, usuario, empresa.Id);
    }

    /// <summary>De vuelta al panel general: la sesión queda sin empresa.</summary>
    public async Task SalirAsync()
    {
        var usuario = await _contexto.Usuarios.Include(u => u.Rol).FirstAsync(u => u.Id == DesarrolladorId);
        await _auditoria.RegistrarYGuardarAsync(EventosAuditoria.EmpresaSalida, true, usuario, "Volvió a su panel general");
        _empresa.Usar(null);
        await Sesiones.IniciarAsync(Http, usuario, null);
    }

    public async Task<EmpresaEdicionDto> ObtenerAsync(int id, CancellationToken cancelacion)
    {
        var empresa = await EmpresaAsync(id);
        var modulos = await _contexto.EmpresasModulos.AsNoTracking().Where(m => m.EmpresaId == id).Select(m => m.Modulo).ToListAsync(cancelacion);
        var vistas = VistasPuntoVenta.Todas.Select(v => v.Clave).Where(v => modulos.Contains(VistasPuntoVenta.Modulo(v))).ToList();
        return new EmpresaEdicionDto(empresa.Id, empresa.Nombre, empresa.Nit, empresa.TipoSistema,
            modulos.Where(ModulosSistema.Existe).ToList(), vistas, empresa.PermiteEliminarVentas, empresa.MembresiaHasta);
    }

    /// <summary>
    /// Las opciones nuevas se aplican en la siguiente pantalla de cada persona de la empresa (el menú y los permisos se
    /// leen en cada petición).
    /// </summary>
    public async Task EditarAsync(int id, DatosEmpresaDto datos)
    {
        var empresa = await EmpresaAsync(id);
        var modulos = ModulosElegidos(datos);
        AplicarDatos(empresa, datos);

        var actuales = await _contexto.EmpresasModulos.Where(m => m.EmpresaId == id).ToListAsync();
        _contexto.EmpresasModulos.RemoveRange(actuales.Where(m => !modulos.Contains(m.Modulo)));
        _contexto.EmpresasModulos.AddRange(modulos.Where(m => actuales.All(a => a.Modulo != m))
            .Select(m => new EmpresaModulo { EmpresaId = id, Modulo = m }));
        var nombres = ModulosSistema.Todos.Where(m => modulos.Contains(m.Clave)).Select(m => m.Nombre);
        var vistas = VistasPuntoVenta.Todas.Where(v => modulos.Contains(VistasPuntoVenta.Modulo(v.Clave))).Select(v => v.Nombre);
        _auditoria.Registrar(EventosAuditoria.EmpresaEditada, true,
            detalle: $"«{empresa.Nombre}», membresía {(empresa.MembresiaHasta is { } hasta ? $"hasta el {Formatos.Dia(hasta)}" : "sin vencimiento")}, " +
                     $"{ReglasEmpresa.Nombre(empresa.TipoSistema)}: {string.Join(", ", nombres)}. " +
                     $"Vistas del Punto de venta: {string.Join(", ", vistas.DefaultIfEmpty("ninguna"))}. " +
                     $"Eliminar ventas: {(empresa.PermiteEliminarVentas ? "sí" : "no")}. Por el usuario {DesarrolladorId}");
        await _contexto.SaveChangesAsync();
    }

    private static void AplicarDatos(Empresa empresa, DatosEmpresaDto datos)
    {
        empresa.Nombre = datos.Nombre.Trim();
        empresa.Nit = Limpiar(datos.Nit);
        empresa.TipoSistema = datos.TipoSistema;
        empresa.PermiteEliminarVentas = datos.PermiteEliminarVentas;
        empresa.MembresiaHasta = datos.MembresiaHasta;
    }

    /// <summary>Las opciones del menú y, si tiene Punto de venta, sus vistas: lo que se guarda en EmpresasModulos.</summary>
    private static IReadOnlyList<string> ModulosElegidos(DatosEmpresaDto datos)
    {
        var opciones = OpcionesElegidas(datos);
        if (!opciones.Contains(ModulosSistema.PuntoVenta)) return opciones;
        var vistas = datos.Vistas.Append(VistasPuntoVenta.Vender).Distinct().ToList();
        var desconocida = vistas.FirstOrDefault(v => !VistasPuntoVenta.Existe(v));
        if (desconocida is not null) throw new ReglaNegocioException($"La vista '{desconocida}' no existe.");
        return [.. opciones, .. vistas.Select(VistasPuntoVenta.Modulo)];
    }

    /// <summary>POS: siempre las mismas. Completo: las escogidas (al menos una, y que existan).</summary>
    private static IReadOnlyList<string> OpcionesElegidas(DatosEmpresaDto datos)
    {
        if (datos.TipoSistema == TipoSistema.Pos) return ModulosSistema.SistemaPos;
        var modulos = datos.Modulos.Distinct().ToList();
        var desconocido = modulos.FirstOrDefault(m => !ModulosSistema.Existe(m));
        if (desconocido is not null) throw new ReglaNegocioException($"La opción '{desconocido}' no existe.");
        if (modulos.Count == 0) throw new ReglaNegocioException("Enciende al menos una opción del menú.");
        return modulos;
    }

    private async Task<Empresa> EmpresaAsync(int id) =>
        await _contexto.Empresas.FirstOrDefaultAsync(e => e.Id == id) ?? throw new RecursoNoEncontradoException("La empresa", id);

    private static string? Limpiar(string? texto) => string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();
}
