using Alimia.Api.Data;
using Alimia.Api.Excepciones;
using Alimia.Api.Models;
using Alimia.Api.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace Alimia.Api.Servicios.Asistencia;

/// <summary>
/// Entrada y salida del personal, desde una tablet autorizada (con la cédula) o desde el celular (con su sesión).
/// La hora es siempre la del servidor. La foto de la entrada solo se guarda mientras dura el turno.
/// </summary>
public class AsistenciaServicio : IAsistenciaServicio
{
    public const int TamanoMaximoFotoBytes = 1024 * 1024;
    private static readonly string[] TiposFoto = [ImagenesSubidas.Jpg, ImagenesSubidas.Png];
    // Pasado este tiempo sin salida, el turno se da por terminado (alguien olvidó marcarla).
    private static readonly TimeSpan DuracionMaximaTurno = TimeSpan.FromHours(16);
    // Evita marcar la salida por error justo después de la entrada (doble toque).
    private static readonly TimeSpan TiempoMinimoEntreMarcas = TimeSpan.FromMinutes(2);
    private const int ConsultasPorIp = 30;
    private static readonly TimeSpan VentanaConsultas = TimeSpan.FromMinutes(5);

    private readonly AlimiaDbContext _contexto;
    private readonly IHttpContextAccessor _http;
    private readonly ProteccionIntentos _proteccion;
    private readonly Auditoria _auditoria;
    private readonly ContextoEmpresa _empresa;

    public AsistenciaServicio(AlimiaDbContext contexto, IHttpContextAccessor http, ProteccionIntentos proteccion, Auditoria auditoria,
        ContextoEmpresa empresa)
    {
        _empresa = empresa;
        _contexto = contexto;
        _http = http;
        _proteccion = proteccion;
        _auditoria = auditoria;
    }

    private HttpContext Http => _http.HttpContext ?? throw new InvalidOperationException("Sin petición HTTP.");
    private static DateTime InicioTurnosVigentes => DateTime.Now - DuracionMaximaTurno;

    // ---------------------------------------------------------------- Desde el celular

    public async Task<EstadoMarcacionDto> ObtenerMiEstadoAsync() =>
        await EstadoDeAsync(await UsuarioActivoAsync(u => u.Id == Http.User.UsuarioId()));

    public async Task<ResultadoMarcacionDto> MarcarDesdeCelularAsync(MarcarDesdeCelularDto datos)
    {
        var usuario = await UsuarioActivoAsync(u => u.Id == Http.User.UsuarioId());
        return await MarcarAsync(usuario, datos.Foto, MediosMarcacion.Celular, puntoMarcacionId: null);
    }

    // ---------------------------------------------------------------- Quién trabaja hoy

    public async Task<IReadOnlyList<AsistenciaHoyDto>> ListarHoyAsync(CancellationToken cancelacion)
    {
        await BorrarFotosVencidasAsync();
        var hoy = DateTime.Today;
        var vigentes = InicioTurnosVigentes;
        return await _contexto.RegistrosAsistencia.AsNoTracking()
            .Where(r => r.Usuario!.Rol!.NivelAcceso < NivelesAcceso.Supervisor)
            .Where(r => r.FechaEntrada >= hoy || (r.FechaSalida == null && r.FechaEntrada >= vigentes))
            .OrderBy(r => r.Usuario!.AreaTrabajo!.Nombre).ThenBy(r => r.FechaEntrada)
            .Select(r => new AsistenciaHoyDto(
                r.Id, r.UsuarioId, r.Usuario!.Nombres + " " + r.Usuario.Apellidos, r.Usuario.Cargo!.Nombre, r.Usuario.AreaTrabajo!.Nombre, r.Usuario.AreaTrabajo.Sede!.Nombre,
                r.FechaEntrada, r.FechaSalida, r.FechaSalida == null && r.FechaEntrada >= vigentes,
                r.MedioEntrada, r.Foto != null))
            .ToListAsync(cancelacion);
    }

    // Las sedes salen en el orden en que se crearon; las áreas sin sede, al final.
    public async Task<IReadOnlyList<AreaPlanoDto>> ListarAreasPlanoAsync(CancellationToken cancelacion) =>
        await _contexto.AreasTrabajo.AsNoTracking().Where(a => a.Activo)
            .OrderBy(a => a.SedeId == null).ThenBy(a => a.SedeId).ThenBy(a => a.Nombre)
            .Select(a => new AreaPlanoDto(a.Nombre, a.Sede == null ? null : a.Sede.Nombre, a.Escena))
            .ToListAsync(cancelacion);

    public async Task<FotoAsistenciaDto> ObtenerFotoAsync(int id, CancellationToken cancelacion)
    {
        await BorrarFotosVencidasAsync();
        return await _contexto.FotosAsistencia.AsNoTracking()
                   .Where(f => f.RegistroAsistenciaId == id)
                   .Select(f => new FotoAsistenciaDto(f.Imagen, f.TipoContenido))
                   .FirstOrDefaultAsync(cancelacion)
               ?? throw new RecursoNoEncontradoException("La foto (se borra al terminar el turno)", id);
    }

    // ---------------------------------------------------------------- Desde la tablet

    public async Task<EstadoPuntoDto> ObtenerEstadoTabletAsync()
    {
        var punto = await PuntoDelEquipoAsync();
        return new EstadoPuntoDto(punto is not null, punto?.Nombre);
    }

    public async Task<EstadoMarcacionDto> ConsultarEnTabletAsync(CedulaDto datos)
    {
        await PuntoAutorizadoAsync();
        return await EstadoDeAsync(await UsuarioPorCedulaAsync(datos.Cedula));
    }

    public async Task<ResultadoMarcacionDto> MarcarEnTabletAsync(MarcarEnTabletDto datos)
    {
        var punto = await PuntoAutorizadoAsync();
        var usuario = await UsuarioPorCedulaAsync(datos.Cedula);
        return await MarcarAsync(usuario, datos.Foto, MediosMarcacion.Tablet, punto.Id);
    }

    /// <summary>La tablet no tiene sesión: la petición trabaja con la empresa de su cookie (y solo si la huella es de ella).</summary>
    private async Task<PuntoMarcacion?> PuntoDelEquipoAsync()
    {
        if (PuntosMarcacion.DelEquipo(Http) is not { } equipo) return null;
        _empresa.Usar(equipo.EmpresaId);
        var huella = equipo.Huella;
        return await _contexto.PuntosMarcacion.AsNoTracking().FirstOrDefaultAsync(p => p.TokenHash == huella && p.Activo);
    }

    /// <summary>Sin sesión no pasa por las políticas de acceso: la membresía de la empresa se revisa aquí.</summary>
    private async Task<PuntoMarcacion> PuntoAutorizadoAsync()
    {
        var punto = await PuntoDelEquipoAsync()
            ?? throw new AccesoDenegadoException("Este equipo no está autorizado para marcar asistencia. Un administrador debe autorizarlo desde Asistencia.");
        var hasta = await _contexto.Empresas.Where(e => e.Id == punto.EmpresaId).Select(e => e.MembresiaHasta).FirstOrDefaultAsync();
        return Membresia.Vencida(hasta) ? throw new MembresiaVencidaException() : punto;
    }

    /// <summary>La tablet no tiene sesión: se limita por IP para que no se pueda probar cédulas sin fin.</summary>
    private async Task<Usuario> UsuarioPorCedulaAsync(string cedula)
    {
        if (!_proteccion.ConsumirCupo($"asistencia:{DatosPeticion.Ip(Http)}", ConsultasPorIp, VentanaConsultas))
            throw new DemasiadosIntentosException();
        var limpia = cedula.Trim();
        // La cuenta de un local no es una persona: no marca asistencia.
        return await UsuarioActivoAsync(u => u.Cedula == limpia && u.Ingreso != FormaIngreso.CodigoLocal);
    }

    // ---------------------------------------------------------------- Tablets autorizadas (Administrador)

    public async Task<IReadOnlyList<PuntoMarcacionDto>> ListarPuntosAsync(CancellationToken cancelacion)
    {
        var huella = PuntosMarcacion.DelEquipo(Http)?.Huella;
        return await _contexto.PuntosMarcacion.AsNoTracking()
            .OrderByDescending(p => p.Activo).ThenBy(p => p.Nombre)
            .Select(p => new PuntoMarcacionDto(p.Id, p.Nombre, p.Activo, p.FechaCreacion,
                p.CreadoPor!.Nombres + " " + p.CreadoPor.Apellidos, p.TokenHash == huella))
            .ToListAsync(cancelacion);
    }

    public async Task<PuntoMarcacionDto> AutorizarEsteEquipoAsync(CrearPuntoMarcacionDto datos)
    {
        var token = PuntosMarcacion.NuevoToken();
        var punto = new PuntoMarcacion
        {
            Nombre = datos.Nombre.Trim(),
            TokenHash = PuntosMarcacion.Huella(token),
            CreadoPorId = Http.User.UsuarioId()
        };
        _contexto.PuntosMarcacion.Add(punto);
        _auditoria.Registrar(EventosAuditoria.PuntoMarcacionActivado, true, detalle: $"«{punto.Nombre}» por el usuario {punto.CreadoPorId}");
        await _contexto.SaveChangesAsync();

        PuntosMarcacion.Guardar(Http, punto.EmpresaId, token);
        return new PuntoMarcacionDto(punto.Id, punto.Nombre, punto.Activo, DateTime.Now, Http.User.Identity?.Name ?? "", EsEsteEquipo: true);
    }

    public async Task DesactivarPuntoAsync(int id)
    {
        var punto = await _contexto.PuntosMarcacion.FirstOrDefaultAsync(p => p.Id == id)
                    ?? throw new RecursoNoEncontradoException("La tablet", id);
        punto.Activo = false;
        _auditoria.Registrar(EventosAuditoria.PuntoMarcacionDesactivado, true, detalle: $"«{punto.Nombre}» por el usuario {Http.User.UsuarioId()}");
        await _contexto.SaveChangesAsync();
    }

    // ---------------------------------------------------------------- Reglas comunes

    /// <summary>Quien marca: activo y por debajo de Administrador (los que supervisan no marcan).</summary>
    private async Task<Usuario> UsuarioActivoAsync(System.Linq.Expressions.Expression<Func<Usuario, bool>> filtro)
    {
        var usuario = await _contexto.Usuarios.Include(u => u.Cargo).Include(u => u.Rol).Where(u => u.Activo).FirstOrDefaultAsync(filtro)
                      ?? throw new ReglaNegocioException("No encontramos una persona activa con esa cédula.");
        if (usuario.TieneAcceso(NivelesAcceso.Supervisor))
            throw new ReglaNegocioException("Los administradores no marcan asistencia.");
        return usuario;
    }

    private Task<RegistroAsistencia?> TurnoAbiertoAsync(int usuarioId)
    {
        var vigentes = InicioTurnosVigentes;
        return _contexto.RegistrosAsistencia
            .Where(r => r.UsuarioId == usuarioId && r.FechaSalida == null && r.FechaEntrada >= vigentes)
            .OrderByDescending(r => r.FechaEntrada)
            .FirstOrDefaultAsync();
    }

    private async Task<EstadoMarcacionDto> EstadoDeAsync(Usuario usuario)
    {
        var abierto = await TurnoAbiertoAsync(usuario.Id);
        return new EstadoMarcacionDto(usuario.NombreCompleto, usuario.Cargo?.Nombre ?? "", abierto is not null, abierto?.FechaEntrada);
    }

    /// <summary>Si está en turno, marca la salida y borra la foto; si no, marca la entrada con foto.</summary>
    private async Task<ResultadoMarcacionDto> MarcarAsync(Usuario usuario, IFormFile? foto, string medio, int? puntoMarcacionId)
    {
        await BorrarFotosVencidasAsync();
        var ahora = DateTime.Now;
        var abierto = await TurnoAbiertoAsync(usuario.Id);

        if (abierto is not null)
        {
            if (ahora - abierto.FechaEntrada < TiempoMinimoEntreMarcas)
                throw new ReglaNegocioException("Acabas de marcar la entrada. Espera unos minutos para marcar la salida.");
            abierto.FechaSalida = ahora;
            abierto.MedioSalida = medio;
            await _contexto.FotosAsistencia.Where(f => f.RegistroAsistenciaId == abierto.Id).ExecuteDeleteAsync();
            await _contexto.SaveChangesAsync();
            return new ResultadoMarcacionDto(usuario.NombreCompleto, TiposMarcacion.Salida, ahora);
        }

        if (foto is null) throw new ReglaNegocioException("Tómate la foto para marcar la entrada.");
        var imagen = await ImagenesSubidas.LeerAsync(foto, TamanoMaximoFotoBytes, TiposFoto);
        _contexto.RegistrosAsistencia.Add(new RegistroAsistencia
        {
            UsuarioId = usuario.Id,
            FechaEntrada = ahora,
            MedioEntrada = medio,
            PuntoMarcacionId = puntoMarcacionId,
            Foto = new FotoAsistencia { Imagen = imagen.Contenido, TipoContenido = imagen.TipoContenido }
        });
        await _contexto.SaveChangesAsync();
        return new ResultadoMarcacionDto(usuario.NombreCompleto, TiposMarcacion.Entrada, ahora);
    }

    /// <summary>La foto solo vive mientras dura el turno: se borra al marcar la salida o cuando el turno vence.</summary>
    private Task BorrarFotosVencidasAsync()
    {
        var vigentes = InicioTurnosVigentes;
        return _contexto.FotosAsistencia
            .Where(f => _contexto.RegistrosAsistencia.Any(r => r.Id == f.RegistroAsistenciaId
                                                              && (r.FechaSalida != null || r.FechaEntrada < vigentes)))
            .ExecuteDeleteAsync();
    }
}
