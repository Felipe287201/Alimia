using System.Security.Cryptography;
using System.Text;
using Alimia.Api.Data;
using Alimia.Api.Excepciones;
using Alimia.Api.Models;
using Alimia.Api.Seguridad;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace Alimia.Api.Servicios.MiSeguridad;

/// <summary>Lo que cada usuario administra de su propia cuenta: contraseña, passkeys y avisos.</summary>
public class MiSeguridadServicio : IMiSeguridadServicio
{
    /// <summary>Tras confirmar con la app, hay 3 minutos para agregar o quitar passkeys sin pedir otro código.</summary>
    private static readonly TimeSpan VentanaReconfirmacion = TimeSpan.FromMinutes(3);
    private static readonly TimeSpan VigenciaRetoRegistro = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan PosponerAvisoPasskey = TimeSpan.FromDays(7);

    private readonly AlimiaDbContext _contexto;
    private readonly IHttpContextAccessor _http;
    private readonly IMemoryCache _cache;
    private readonly ProteccionIntentos _proteccion;
    private readonly ConfiguracionSeguridad _configuracion;
    private readonly SecretosTotp _secretos;
    private readonly Auditoria _auditoria;
    private readonly Notificador _notificador;
    private readonly PoliticaClaves _politica;
    private readonly AccesosModulos _accesos;

    public MiSeguridadServicio(AlimiaDbContext contexto, IHttpContextAccessor http, IMemoryCache cache, ProteccionIntentos proteccion,
        ConfiguracionSeguridad configuracion, SecretosTotp secretos, Auditoria auditoria, Notificador notificador, PoliticaClaves politica,
        AccesosModulos accesos)
    {
        _contexto = contexto;
        _http = http;
        _cache = cache;
        _proteccion = proteccion;
        _configuracion = configuracion;
        _secretos = secretos;
        _auditoria = auditoria;
        _notificador = notificador;
        _politica = politica;
        _accesos = accesos;
    }

    private HttpContext Http => _http.HttpContext ?? throw new InvalidOperationException("Sin petición HTTP.");
    private int UsuarioId => Http.User.UsuarioId();

    public async Task<SesionDto> ObtenerSesionAsync()
    {
        var usuario = await UsuarioActualAsync();
        var parametros = await _configuracion.ObtenerAsync();
        var cantidadPasskeys = await _contexto.UsuarioPasskeys.CountAsync(p => p.UsuarioId == usuario.Id);
        var nivel = usuario.Rol?.NivelAcceso ?? 0;
        var empresaId = Http.User.EmpresaId();
        var empresa = await _contexto.Empresas.Where(e => e.Id == empresaId).Select(e => new { e.Nombre, e.MembresiaHasta }).FirstOrDefaultAsync();

        var avisoPospuesto = usuario.PasskeyAviso == "MasTarde" && usuario.PasskeyAvisoHasta > DateTime.Now;
        // Las passkeys se agregan en Mi cuenta y seguridad, que es solo de Administrador y Desarrollador.
        var mostrarAviso = parametros.PasskeysHabilitado && nivel >= NivelesAcceso.Total && usuario.TotpActivo && cantidadPasskeys == 0
                           && usuario.PasskeyAviso != "NoMostrar" && !avisoPospuesto;

        return new SesionDto(
            usuario.Id,
            usuario.NombreCompleto,
            usuario.Rol?.Nombre ?? "",
            nivel,
            usuario.DebeCambiarClave,
            usuario.TotpActivo,
            parametros.PasskeysHabilitado,
            cantidadPasskeys,
            mostrarAviso,
            await _contexto.Notificaciones.CountAsync(n => n.UsuarioId == usuario.Id && !n.Leida),
            nivel >= NivelesAcceso.Total
                ? await _contexto.SolicitudesReinicioAuth.CountAsync(s => s.Estado == EstadosSolicitud.Pendiente && s.Usuario!.Rol!.NivelAcceso < nivel)
                : 0,
            (int)Sesiones.Inactividad.TotalMinutes,
            await _accesos.ModulosDeAsync(Http.User),
            empresa?.Nombre,
            empresa?.MembresiaHasta);
    }

    public async Task CambiarClaveAsync(CambiarClaveDto datos)
    {
        if (_proteccion.IpBloqueada(DatosPeticion.Ip(Http))) throw new DemasiadosIntentosException();
        var usuario = await UsuarioActualAsync();

        if (!Claves.Verificar(datos.ClaveActual, usuario.ClaveHash))
        {
            _proteccion.RegistrarFallo(DatosPeticion.Ip(Http));
            await _auditoria.RegistrarYGuardarAsync(EventosAuditoria.ClaveIncorrecta, false, usuario, "Al cambiar la contraseña");
            throw new ReglaNegocioException("La contraseña actual no es correcta.");
        }

        await _politica.ValidarNuevaAsync(usuario, datos.ClaveNueva);
        PoliticaClaves.Asignar(usuario, datos.ClaveNueva, debeCambiarla: false);

        _auditoria.Registrar(EventosAuditoria.ClaveCambiada, true, usuario);
        _notificador.AvisarUsuario(usuario, "Tu contraseña cambió",
            "Tu contraseña de Alimia se cambió. Se cerraron las demás sesiones abiertas.");
        await _contexto.SaveChangesAsync();

        // El sello cambió: se renueva la sesión actual y las demás quedan cerradas.
        await Sesiones.IniciarAsync(Http, usuario, Http.User.EmpresaId());
    }

    public async Task ReconfirmarAsync(CodigoDto datos)
    {
        var ip = DatosPeticion.Ip(Http);
        if (_proteccion.IpBloqueada(ip)) throw new DemasiadosIntentosException();

        var usuario = await UsuarioActualAsync();
        if (!usuario.TotpActivo || usuario.TotpSecreto is null)
            throw new ReglaNegocioException("Primero debes tener configurada la app autenticadora.");

        if (!Totp.Verificar(_secretos.Desproteger(usuario.TotpSecreto), datos.Codigo, usuario.TotpUltimoPaso, out var paso))
        {
            _proteccion.RegistrarFallo(ip);
            await _auditoria.RegistrarYGuardarAsync(EventosAuditoria.ReconfirmacionFallida, false, usuario);
            throw new ReglaNegocioException("Código incorrecto o ya usado.");
        }

        usuario.TotpUltimoPaso = paso;
        await _contexto.SaveChangesAsync();
        _cache.Set(ClavesCache.Reconfirmacion(usuario.Id), true, VentanaReconfirmacion);
    }

    public async Task<IReadOnlyList<PasskeyDto>> ListarPasskeysAsync(CancellationToken cancelacion) =>
        await _contexto.UsuarioPasskeys.AsNoTracking()
            .Where(p => p.UsuarioId == UsuarioId)
            .OrderBy(p => p.FechaCreacion)
            .Select(p => new PasskeyDto(p.Id, p.Nombre, p.FechaCreacion, p.FechaUltimoUso))
            .ToListAsync(cancelacion);

    public async Task<OpcionesRegistroPasskeyDto> ObtenerOpcionesRegistroAsync()
    {
        var usuario = await UsuarioActualAsync();
        var parametros = await ValidarPuedeGestionarPasskeysAsync(usuario);

        var existentes = await _contexto.UsuarioPasskeys.Where(p => p.UsuarioId == usuario.Id).Select(p => p.CredencialId).ToListAsync();
        if (existentes.Count >= parametros.PasskeysMaximoPorUsuario)
            throw new ReglaNegocioException($"Ya tienes el máximo de {parametros.PasskeysMaximoPorUsuario} passkeys. Elimina una para agregar otra.");

        var reto = RandomNumberGenerator.GetBytes(32);
        _cache.Set(ClavesCache.RetoRegistro(usuario.Id), reto, VigenciaRetoRegistro);

        return new OpcionesRegistroPasskeyDto(
            WebEncoders.Base64UrlEncode(reto),
            parametros.WebAuthnRpId,
            "Alimia",
            WebEncoders.Base64UrlEncode(IdentificadorWebAuthn(usuario.Id)),
            usuario.Cedula,
            usuario.NombreCompleto,
            existentes.Select(c => WebEncoders.Base64UrlEncode(c)).ToList(),
            120000);
    }

    public async Task<PasskeyDto> RegistrarPasskeyAsync(RegistroPasskeyDto datos)
    {
        var usuario = await UsuarioActualAsync();
        var parametros = await ValidarPuedeGestionarPasskeysAsync(usuario);

        if (!_cache.TryGetValue(ClavesCache.RetoRegistro(usuario.Id), out byte[]? reto) || reto is null)
            throw new ReglaNegocioException("La solicitud venció. Vuelve a pulsar «Agregar passkey».");
        _cache.Remove(ClavesCache.RetoRegistro(usuario.Id));

        CredencialRegistrada credencial;
        try
        {
            credencial = WebAuthn.VerificarRegistro(
                WebEncoders.Base64UrlDecode(datos.ClientDataJson), WebEncoders.Base64UrlDecode(datos.AttestationObject),
                reto, parametros.WebAuthnRpId);
        }
        catch (Exception error) when (error is ErrorWebAuthn or FormatException)
        {
            throw new ReglaNegocioException("No se pudo registrar la passkey: " + error.Message);
        }

        if (await _contexto.UsuarioPasskeys.AnyAsync(p => p.CredencialId == credencial.CredencialId))
            throw new ConflictoException("Esa passkey ya está registrada.");
        if (await _contexto.UsuarioPasskeys.CountAsync(p => p.UsuarioId == usuario.Id) >= parametros.PasskeysMaximoPorUsuario)
            throw new ReglaNegocioException($"Ya tienes el máximo de {parametros.PasskeysMaximoPorUsuario} passkeys.");

        var passkey = new UsuarioPasskey
        {
            UsuarioId = usuario.Id,
            CredencialId = credencial.CredencialId,
            ClavePublica = credencial.ClavePublicaCose,
            Contador = credencial.Contador,
            Nombre = datos.Nombre.Trim(),
            FechaCreacion = DateTime.Now
        };
        _contexto.UsuarioPasskeys.Add(passkey);
        _auditoria.Registrar(EventosAuditoria.PasskeyAgregada, true, usuario, $"«{passkey.Nombre}»");
        _notificador.AvisarUsuario(usuario, "Passkey agregada",
            $"Se agregó la passkey «{passkey.Nombre}» a tu cuenta. Si no fuiste tú, cambia tu contraseña y avisa al administrador.");
        await _contexto.SaveChangesAsync();

        return new PasskeyDto(passkey.Id, passkey.Nombre, passkey.FechaCreacion, null);
    }

    public async Task EliminarPasskeyAsync(int id)
    {
        var usuario = await UsuarioActualAsync();
        ValidarReconfirmacion(usuario.Id);

        var passkey = await _contexto.UsuarioPasskeys.FirstOrDefaultAsync(p => p.Id == id && p.UsuarioId == usuario.Id)
                      ?? throw new RecursoNoEncontradoException("La passkey", id);

        _contexto.UsuarioPasskeys.Remove(passkey);
        _auditoria.Registrar(EventosAuditoria.PasskeyEliminada, true, usuario, $"«{passkey.Nombre}»");
        _notificador.AvisarUsuario(usuario, "Passkey eliminada",
            $"Se eliminó la passkey «{passkey.Nombre}» de tu cuenta. Si no fuiste tú, avisa al administrador.");
        await _contexto.SaveChangesAsync();
    }

    public async Task GuardarAvisoPasskeyAsync(AvisoPasskeyDto datos)
    {
        var usuario = await UsuarioActualAsync();
        usuario.PasskeyAviso = datos.Accion;
        usuario.PasskeyAvisoHasta = datos.Accion == "MasTarde" ? DateTime.Now + PosponerAvisoPasskey : null;
        await _contexto.SaveChangesAsync();
    }

    public async Task<IReadOnlyList<NotificacionDto>> ListarNotificacionesAsync(CancellationToken cancelacion) =>
        await _contexto.Notificaciones.AsNoTracking()
            .Where(n => n.UsuarioId == UsuarioId)
            .OrderByDescending(n => n.Fecha)
            .Take(30)
            .Select(n => new NotificacionDto(n.Id, n.Titulo, n.Mensaje, n.Leida, n.Fecha))
            .ToListAsync(cancelacion);

    public async Task MarcarTodasLeidasAsync()
    {
        var id = UsuarioId;
        await _contexto.Notificaciones.Where(n => n.UsuarioId == id && !n.Leida)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.Leida, true));
    }

    private async Task<Usuario> UsuarioActualAsync() =>
        await _contexto.Usuarios.Include(u => u.Rol).FirstOrDefaultAsync(u => u.Id == UsuarioId && u.Activo)
        ?? throw new AccesoDenegadoException("Tu sesión ya no es válida.");

    private async Task<ParametrosSeguridad> ValidarPuedeGestionarPasskeysAsync(Usuario usuario)
    {
        var parametros = await _configuracion.ObtenerAsync();
        if (!parametros.PasskeysHabilitado) throw new ReglaNegocioException("Las passkeys no están habilitadas.");
        if (!usuario.TotpActivo) throw new ReglaNegocioException("Primero configura la app autenticadora: es el método base obligatorio.");
        ValidarReconfirmacion(usuario.Id);
        return parametros;
    }

    /// <summary>Así una sesión robada no puede registrar ni quitar passkeys sin el celular del dueño.</summary>
    private void ValidarReconfirmacion(int usuarioId)
    {
        if (!_cache.TryGetValue(ClavesCache.Reconfirmacion(usuarioId), out _))
            throw new AccesoDenegadoException("Confirma primero con el código actual de tu app autenticadora.");
    }

    /// <summary>Identificador opaco para WebAuthn: no lleva la cédula ni el nombre.</summary>
    private static byte[] IdentificadorWebAuthn(int usuarioId) =>
        SHA256.HashData(Encoding.UTF8.GetBytes($"alimia-usuario:{usuarioId}"))[..16];

}
