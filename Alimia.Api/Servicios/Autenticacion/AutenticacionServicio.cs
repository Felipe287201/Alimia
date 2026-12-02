using System.Diagnostics;
using System.Security.Cryptography;
using Alimia.Api.Data;
using Alimia.Api.Excepciones;
using Alimia.Api.Models;
using Alimia.Api.Seguridad;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using QRCoder;

namespace Alimia.Api.Servicios.Autenticacion;

public class AutenticacionServicio : IAutenticacionServicio
{
    /// <summary>Todas las respuestas del ingreso tardan al menos esto, acierte o no.</summary>
    private static readonly TimeSpan TiempoMinimoRespuesta = TimeSpan.FromMilliseconds(900);
    /// <summary>El QR de la primera configuración se mantiene aunque el usuario vuelva a escribir la contraseña.</summary>
    private static readonly TimeSpan VigenciaQrNuevo = TimeSpan.FromMinutes(15);

    private readonly AlimiaDbContext _contexto;
    private readonly IHttpContextAccessor _http;
    private readonly ProteccionIntentos _proteccion;
    private readonly IngresosPendientes _pendientes;
    private readonly ConfiguracionSeguridad _configuracion;
    private readonly SecretosTotp _secretos;
    private readonly Auditoria _auditoria;
    private readonly Notificador _notificador;
    private readonly IMemoryCache _cache;
    private readonly ContextoEmpresa _empresa;

    public AutenticacionServicio(AlimiaDbContext contexto, IHttpContextAccessor http, ProteccionIntentos proteccion,
        IngresosPendientes pendientes, ConfiguracionSeguridad configuracion, SecretosTotp secretos, Auditoria auditoria,
        Notificador notificador, IMemoryCache cache, ContextoEmpresa empresa)
    {
        _empresa = empresa;
        _contexto = contexto;
        _http = http;
        _proteccion = proteccion;
        _pendientes = pendientes;
        _configuracion = configuracion;
        _secretos = secretos;
        _auditoria = auditoria;
        _notificador = notificador;
        _cache = cache;
    }

    private HttpContext Http => _http.HttpContext ?? throw new InvalidOperationException("Sin petición HTTP.");
    private string Ip => DatosPeticion.Ip(Http);

    // ---------------------------------------------------------------- Paso 1: cédula y contraseña

    public async Task<RespuestaIngreso> IngresarAsync(IngresoDto datos)
    {
        var cronometro = Stopwatch.StartNew();
        try
        {
            return await IngresarInternoAsync(datos);
        }
        finally
        {
            await EsperarTiempoMinimoAsync(cronometro);
        }
    }

    private async Task<RespuestaIngreso> IngresarInternoAsync(IngresoDto datos)
    {
        if (_proteccion.IpBloqueada(Ip)) throw new DemasiadosIntentosException();

        var cedula = datos.Cedula.Trim();
        var usuario = await UsuarioDelIngresoAsync(cedula, soloActivos: false);
        var bloqueada = usuario?.BloqueadoHasta > DateTime.Now;
        var puedeIntentar = usuario is { Activo: true } && !bloqueada;

        // Siempre se calcula BCrypt, aunque el usuario no exista, para que el tiempo no lo delate.
        var claveCorrecta = Claves.Verificar(datos.Clave, puedeIntentar ? usuario!.ClaveHash : null);
        if (!claveCorrecta)
        {
            await RegistrarFalloClaveAsync(usuario, bloqueada, cedula);
            throw new CredencialesInvalidasException();
        }

        usuario!.IntentosFallidos = 0;
        usuario.BloqueadoHasta = null;

        var parametros = await _configuracion.ObtenerAsync();
        if (!parametros.AplicaDobleFactor(usuario))
            return await IniciarSesionAsync(usuario, EventosAuditoria.IngresoCorrecto, "Solo contraseña (doble factor no aplica)");

        _pendientes.Crear(Http, usuario.Id, _empresa.EmpresaId);
        await _contexto.SaveChangesAsync();

        if (!usuario.TotpActivo) return new RespuestaIngreso(PasosIngreso.Configurar);

        var tienePasskeys = parametros.PasskeysHabilitado && await _contexto.UsuarioPasskeys.AnyAsync(p => p.UsuarioId == usuario.Id);
        return new RespuestaIngreso(PasosIngreso.Verificar, PasskeyDisponible: tienePasskeys);
    }

    private async Task RegistrarFalloClaveAsync(Usuario? usuario, bool bloqueada, string cedula)
    {
        if (usuario is { Activo: true } && bloqueada)
        {
            _auditoria.Registrar(EventosAuditoria.IntentoEnCuentaBloqueada, false, usuario);
        }
        else if (usuario is { Activo: true })
        {
            usuario.IntentosFallidos++;
            var bloqueo = DuracionBloqueo(usuario.IntentosFallidos);
            _auditoria.Registrar(EventosAuditoria.ClaveIncorrecta, false, usuario, $"Fallo #{usuario.IntentosFallidos}");
            if (bloqueo.HasValue)
            {
                usuario.BloqueadoHasta = DateTime.Now + bloqueo.Value;
                _auditoria.Registrar(EventosAuditoria.CuentaBloqueada, false, usuario, $"Bloqueada {bloqueo.Value.TotalMinutes:0} minutos");
            }
        }
        else
        {
            _auditoria.Registrar(EventosAuditoria.ClaveIncorrecta, false, cedula: cedula, detalle: "Usuario inexistente o inactivo");
        }

        await RegistrarFalloIpAsync();
        await _contexto.SaveChangesAsync();
    }

    /// <summary>5 fallos bloquean 15 minutos; 10, 1 hora; 15 o más, 24 horas.</summary>
    private static TimeSpan? DuracionBloqueo(int intentos) => intentos switch
    {
        _ when intentos % 5 != 0 => null,
        >= 15 => TimeSpan.FromHours(24),
        10 => TimeSpan.FromHours(1),
        _ => TimeSpan.FromMinutes(15)
    };

    private async Task RegistrarFalloIpAsync()
    {
        var (ipBloqueada, defensivo) = _proteccion.RegistrarFallo(Ip);

        // Solo se audita el momento del bloqueo, no cada intento de un bot.
        if (ipBloqueada)
            _auditoria.Registrar(EventosAuditoria.IpBloqueada, false, detalle: $"IP bloqueada {ProteccionIntentos.BloqueoIp.TotalMinutes:0} minutos");

        if (defensivo)
        {
            _auditoria.Registrar(EventosAuditoria.ModoDefensivo, false,
                detalle: $"Más de {ProteccionIntentos.FallosGlobalesParaDefensivo} fallos en {ProteccionIntentos.VentanaGlobal.TotalMinutes:0} minutos");
            await _notificador.AvisarAdministradoresAsync("Modo defensivo activado",
                $"Hay un pico de intentos fallidos de inicio de sesión. Durante {ProteccionIntentos.DuracionDefensivo.TotalMinutes:0} minutos " +
                $"cada IP queda bloqueada tras {ProteccionIntentos.FallosPorIpDefensivo} fallos. Revisa la auditoría.");
        }
    }

    // ---------------------------------------------------------------- Paso 2: app autenticadora

    public async Task<ConfiguracionTotpDto> ObtenerConfiguracionTotpAsync()
    {
        var (pendiente, usuario) = await ObtenerPendienteAsync();
        if (usuario.TotpActivo) throw new ReglaNegocioException("Tu app autenticadora ya está configurada.");

        // Si vence la verificación y vuelve a entrar, ve el mismo QR: la cuenta que ya escaneó sigue sirviendo.
        pendiente.SecretoNuevo ??= _cache.GetOrCreate(ClavesCache.QrNuevo(usuario.Id), entrada =>
        {
            entrada.AbsoluteExpirationRelativeToNow = VigenciaQrNuevo;
            return Totp.GenerarSecreto();
        })!;
        var uri = Totp.UriOtpAuth("Alimia", usuario.Cedula, pendiente.SecretoNuevo);

        using var generador = new QRCodeGenerator();
        using var datosQr = generador.CreateQrCode(uri, QRCodeGenerator.ECCLevel.M);
        var png = new PngByteQRCode(datosQr).GetGraphic(6);

        var claveManual = string.Join(" ", Totp.ABase32(pendiente.SecretoNuevo).Chunk(4).Select(g => new string(g)));
        return new ConfiguracionTotpDto("data:image/png;base64," + Convert.ToBase64String(png), claveManual);
    }

    public async Task<RespuestaIngreso> ConfirmarTotpAsync(CodigoDto datos)
    {
        var (pendiente, usuario) = await ObtenerPendienteAsync();
        if (usuario.TotpActivo) throw new ReglaNegocioException("Tu app autenticadora ya está configurada.");
        if (pendiente.SecretoNuevo is null) throw new ReglaNegocioException("Primero escanea el código QR.");

        if (!Totp.Verificar(pendiente.SecretoNuevo, datos.Codigo, null, out var paso))
            await FalloSegundoPasoAsync(pendiente, usuario, EventosAuditoria.CodigoIncorrecto, "Código incorrecto. Revisa que la hora del celular esté bien.");

        usuario.TotpSecreto = _secretos.Proteger(pendiente.SecretoNuevo);
        usuario.TotpActivo = true;
        _cache.Remove(ClavesCache.QrNuevo(usuario.Id));
        usuario.TotpUltimoPaso = paso;
        _auditoria.Registrar(EventosAuditoria.DobleFactorActivado, true, usuario);
        _notificador.AvisarUsuario(usuario, "Doble factor activado",
            "Se activó la app autenticadora en tu cuenta. Desde ahora, además de la contraseña, se te pedirá el código de 6 dígitos.");

        var parametros = await _configuracion.ObtenerAsync();
        var respuesta = await CompletarIngresoAsync(usuario, EventosAuditoria.IngresoCorrecto, "Primer ingreso con app autenticadora");
        // Las passkeys se agregan en Mi cuenta y seguridad, que es solo de Administrador y Desarrollador.
        return respuesta with { OfrecerPasskey = parametros.PasskeysHabilitado && usuario.TieneAcceso(NivelesAcceso.Total) };
    }

    public async Task<RespuestaIngreso> VerificarCodigoAsync(CodigoDto datos)
    {
        var (pendiente, usuario) = await ObtenerPendienteAsync();
        if (!usuario.TotpActivo || usuario.TotpSecreto is null) throw new IngresoVencidoException();

        if (!Totp.Verificar(_secretos.Desproteger(usuario.TotpSecreto), datos.Codigo, usuario.TotpUltimoPaso, out var paso))
            await FalloSegundoPasoAsync(pendiente, usuario, EventosAuditoria.CodigoIncorrecto, "Código incorrecto o ya usado.");

        usuario.TotpUltimoPaso = paso;
        return await CompletarIngresoAsync(usuario, EventosAuditoria.IngresoCorrecto, "Con app autenticadora");
    }

    // ---------------------------------------------------------------- Paso 2: passkey

    public async Task<OpcionesPasskeyIngresoDto> ObtenerOpcionesPasskeyAsync()
    {
        var (pendiente, usuario) = await ObtenerPendienteAsync();
        var parametros = await _configuracion.ObtenerAsync();
        if (!parametros.PasskeysHabilitado) throw new ReglaNegocioException("Las passkeys no están habilitadas.");

        var credenciales = await _contexto.UsuarioPasskeys.Where(p => p.UsuarioId == usuario.Id).Select(p => p.CredencialId).ToListAsync();
        if (credenciales.Count == 0) throw new ReglaNegocioException("No tienes passkeys registradas.");

        pendiente.RetoPasskey = RandomNumberGenerator.GetBytes(32);
        return new OpcionesPasskeyIngresoDto(
            WebEncoders.Base64UrlEncode(pendiente.RetoPasskey),
            parametros.WebAuthnRpId,
            credenciales.Select(c => WebEncoders.Base64UrlEncode(c)).ToList(),
            60000);
    }

    public async Task<RespuestaIngreso> VerificarPasskeyAsync(AsercionPasskeyDto datos)
    {
        var (pendiente, usuario) = await ObtenerPendienteAsync();
        var parametros = await _configuracion.ObtenerAsync();
        var reto = pendiente.RetoPasskey ?? throw new ReglaNegocioException("Primero pulsa «Usar passkey».");
        pendiente.RetoPasskey = null;   // cada reto sirve una sola vez

        try
        {
            if (!parametros.PasskeysHabilitado) throw new ErrorWebAuthn("Las passkeys no están habilitadas.");
            var credencialId = Decodificar(datos.Id);
            var passkey = await _contexto.UsuarioPasskeys
                              .FirstOrDefaultAsync(p => p.UsuarioId == usuario.Id && p.CredencialId == credencialId)
                          ?? throw new ErrorWebAuthn("Esa passkey no está registrada en tu cuenta.");

            passkey.Contador = WebAuthn.VerificarAutenticacion(
                Decodificar(datos.ClientDataJson), Decodificar(datos.AuthenticatorData), Decodificar(datos.Signature),
                reto, parametros.WebAuthnRpId, passkey.ClavePublica, passkey.Contador);
            passkey.FechaUltimoUso = DateTime.Now;

            return await CompletarIngresoAsync(usuario, EventosAuditoria.IngresoConPasskey, $"Passkey «{passkey.Nombre}»");
        }
        catch (ErrorWebAuthn error)
        {
            await FalloSegundoPasoAsync(pendiente, usuario, EventosAuditoria.PasskeyFallida, error.Message);
            throw;   // inalcanzable: FalloSegundoPasoAsync siempre lanza
        }
    }

    // ---------------------------------------------------------------- Perdí mis métodos

    public async Task SolicitarReinicioAsync(SolicitudReinicioDto datos)
    {
        var (_, usuario) = await ObtenerPendienteAsync();
        var nivel = usuario.Rol?.NivelAcceso ?? 0;

        // Por encima del Desarrollador no hay nadie: él usa el comando de emergencia en el servidor.
        if (nivel >= NivelesAcceso.Desarrollador)
            throw new ReglaNegocioException("Como Desarrollador, nadie dentro de la app puede reiniciar tus métodos. " +
                                            "Usa el comando de emergencia en el servidor: dotnet run -- reiniciar-metodos <tu cédula>.");

        // Una sola solicitud pendiente por usuario: pedir varias veces no genera más avisos.
        var yaExiste = await _contexto.SolicitudesReinicioAuth.AnyAsync(s =>
            s.UsuarioId == usuario.Id && s.Tipo == TiposSolicitud.Metodos && s.Estado == EstadosSolicitud.Pendiente);
        if (!yaExiste)
        {
            _contexto.SolicitudesReinicioAuth.Add(new SolicitudReinicioAuth
            {
                UsuarioId = usuario.Id,
                Tipo = TiposSolicitud.Metodos,
                Telefono = datos.Telefono.Trim(),
                Mensaje = datos.Mensaje?.Trim(),
                Ip = Ip,
                Navegador = DatosPeticion.Navegador(Http),
                FechaSolicitud = DateTime.Now
            });
            _auditoria.Registrar(EventosAuditoria.SolicitudReinicio, true, usuario);
            await _notificador.AvisarAdministradoresAsync("Nueva solicitud de seguridad",
                $"{usuario.NombreCompleto} pidió reiniciar sus métodos de autenticación. Verifica su identidad por teléfono " +
                "y resuelve la solicitud desde «Solicitudes de seguridad» dentro de Alimia.", excepto: usuario.Id, nivelSolicitante: nivel);
        }

        _pendientes.Descartar(Http);
        await _contexto.SaveChangesAsync();
    }

    // ---------------------------------------------------------------- Olvidé mi contraseña

    /// <summary>
    /// Las contraseñas las administra la empresa: el usuario solo deja la solicitud y un administrador,
    /// tras verificar su identidad por teléfono, le asigna una contraseña temporal.
    /// La respuesta es la misma, y tarda lo mismo, exista o no la cédula.
    /// </summary>
    public async Task SolicitarCambioClaveAsync(SolicitudClaveDto datos)
    {
        var cronometro = Stopwatch.StartNew();
        try
        {
            if (!_proteccion.ConsumirCupo("solicitud-clave:" + Ip, 5, TimeSpan.FromHours(1))) throw new DemasiadosIntentosException();

            var cedula = datos.Cedula.Trim();
            var usuario = await UsuarioDelIngresoAsync(cedula, soloActivos: true);
            if (usuario is null)
            {
                await _auditoria.RegistrarYGuardarAsync(EventosAuditoria.SolicitudCambioClave, false, cedula: cedula,
                    detalle: "Cédula inexistente o inactiva");
                return;
            }

            // El Desarrollador no tiene a nadie por encima: se registra, pero no se crea solicitud (usa la consola).
            // La respuesta sigue siendo la misma para no revelar quién es el Desarrollador.
            var nivel = usuario.Rol?.NivelAcceso ?? 0;
            if (nivel >= NivelesAcceso.Desarrollador)
            {
                await _auditoria.RegistrarYGuardarAsync(EventosAuditoria.SolicitudCambioClave, false, usuario,
                    "Rol Desarrollador: se recupera con el comando de emergencia del servidor");
                return;
            }

            // Una sola solicitud pendiente por usuario: pedir varias veces no genera más avisos.
            var yaExiste = await _contexto.SolicitudesReinicioAuth.AnyAsync(s =>
                s.UsuarioId == usuario.Id && s.Tipo == TiposSolicitud.Clave && s.Estado == EstadosSolicitud.Pendiente);
            if (yaExiste) return;

            _contexto.SolicitudesReinicioAuth.Add(new SolicitudReinicioAuth
            {
                UsuarioId = usuario.Id,
                Tipo = TiposSolicitud.Clave,
                Telefono = datos.Telefono.Trim(),
                Mensaje = datos.Mensaje?.Trim(),
                Ip = Ip,
                Navegador = DatosPeticion.Navegador(Http),
                FechaSolicitud = DateTime.Now
            });
            _auditoria.Registrar(EventosAuditoria.SolicitudCambioClave, true, usuario);
            await _notificador.AvisarAdministradoresAsync("Solicitud de cambio de contraseña",
                $"{usuario.NombreCompleto} olvidó su contraseña y pidió una nueva. Llámalo al teléfono que dejó para verificar " +
                "su identidad y resuelve la solicitud desde «Solicitudes de seguridad» dentro de Alimia.", excepto: usuario.Id, nivelSolicitante: nivel);
            await _contexto.SaveChangesAsync();
        }
        finally
        {
            await EsperarTiempoMinimoAsync(cronometro);
        }
    }

    public async Task SalirAsync()
    {
        _pendientes.Descartar(Http);
        if (Http.User.Identity?.IsAuthenticated == true)
        {
            var usuario = await _contexto.Usuarios.FindAsync(Http.User.UsuarioId());
            await _auditoria.RegistrarYGuardarAsync(EventosAuditoria.SesionCerrada, true, usuario);
        }
        await Http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    }

    // ---------------------------------------------------------------- Apoyo

    private async Task<(IngresoPendiente Pendiente, Usuario Usuario)> ObtenerPendienteAsync()
    {
        if (_proteccion.IpBloqueada(Ip)) throw new DemasiadosIntentosException();

        var pendiente = _pendientes.Obtener(Http) ?? throw new IngresoVencidoException();
        _empresa.Usar(pendiente.EmpresaId);
        var usuario = await _contexto.Usuarios.Include(u => u.Rol).FirstOrDefaultAsync(u => u.Id == pendiente.UsuarioId && u.Activo);
        if (usuario is null)
        {
            _pendientes.Descartar(Http);
            throw new IngresoVencidoException();
        }
        return (pendiente, usuario);
    }

    /// <summary>Máximo 5 intentos por ingreso; cada fallo también cuenta para el límite por IP. Siempre lanza.</summary>
    private async Task FalloSegundoPasoAsync(IngresoPendiente pendiente, Usuario usuario, string evento, string mensaje)
    {
        pendiente.Intentos++;
        _auditoria.Registrar(evento, false, usuario, $"Intento {pendiente.Intentos} de {IngresosPendientes.IntentosMaximos}: {mensaje}");
        await RegistrarFalloIpAsync();

        var agotado = pendiente.Intentos >= IngresosPendientes.IntentosMaximos;
        if (agotado) _pendientes.Descartar(Http);
        await _contexto.SaveChangesAsync();

        if (agotado) throw new IngresoVencidoException("Demasiados intentos fallidos. Vuelve a escribir tu contraseña.");
        var restantes = IngresosPendientes.IntentosMaximos - pendiente.Intentos;


    }

    private async Task<RespuestaIngreso> CompletarIngresoAsync(Usuario usuario, string evento, string detalle)
    {
        _pendientes.Descartar(Http);
        return await IniciarSesionAsync(usuario, evento, detalle);
    }

    private async Task<RespuestaIngreso> IniciarSesionAsync(Usuario usuario, string evento, string detalle)
    {
        usuario.FechaUltimoAcceso = DateTime.Now;
        _auditoria.Registrar(evento, true, usuario, detalle);
        await _contexto.SaveChangesAsync();
        await Sesiones.IniciarAsync(Http, usuario, _empresa.EmpresaId);
        return new RespuestaIngreso(PasosIngreso.Listo, DebeCambiarClave: usuario.DebeCambiarClave);
    }

    /// <summary>
    /// La cédula dice de qué empresa es la cuenta (CedulasIngreso); la petición pasa a trabajar con esa empresa y ahí se
    /// busca el usuario. Empresa suspendida = usuario inexistente: la respuesta es la misma.
    /// </summary>
    private async Task<Usuario?> UsuarioDelIngresoAsync(string cedula, bool soloActivos)
    {
        var cuenta = await _contexto.CedulasIngreso.AsNoTracking().Where(c => c.Cedula == cedula)
            .Select(c => new { c.EmpresaId, Activa = c.EmpresaId == null || _contexto.Empresas.Any(e => e.Id == c.EmpresaId && e.Activa) })
            .FirstOrDefaultAsync();
        if (cuenta is not { Activa: true }) return null;

        _empresa.Usar(cuenta.EmpresaId);
        // Quien solo está registrado (no entra a Alimia) se trata como si no existiera: misma respuesta y mismo tiempo.
        return await _contexto.Usuarios.Include(u => u.Rol)
            .FirstOrDefaultAsync(u => u.Cedula == cedula && u.Ingreso != FormaIngreso.Ninguno && (!soloActivos || u.Activo));
    }

    private static byte[] Decodificar(string base64Url)
    {
        try { return WebEncoders.Base64UrlDecode(base64Url); }
        catch (FormatException) { throw new ErrorWebAuthn("Respuesta del dispositivo mal formada."); }
    }

    private static async Task EsperarTiempoMinimoAsync(Stopwatch cronometro)
    {
        var restante = TiempoMinimoRespuesta - cronometro.Elapsed;
        if (restante > TimeSpan.Zero) await Task.Delay(restante);
    }
}
