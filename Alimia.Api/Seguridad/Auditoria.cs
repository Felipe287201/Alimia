using Alimia.Api.Data;
using Alimia.Api.Models;

namespace Alimia.Api.Seguridad;

public static class EventosAuditoria
{
    public const string IngresoCorrecto = "IngresoCorrecto";
    public const string ClaveIncorrecta = "ClaveIncorrecta";
    public const string CuentaBloqueada = "CuentaBloqueada";
    public const string IntentoEnCuentaBloqueada = "IntentoEnCuentaBloqueada";
    public const string IpBloqueada = "IpBloqueada";
    public const string ModoDefensivo = "ModoDefensivo";
    public const string CodigoIncorrecto = "CodigoIncorrecto";
    public const string DobleFactorActivado = "DobleFactorActivado";
    public const string IngresoConPasskey = "IngresoConPasskey";
    public const string PasskeyFallida = "PasskeyFallida";
    public const string PasskeyAgregada = "PasskeyAgregada";
    public const string PasskeyEliminada = "PasskeyEliminada";
    public const string ClaveCambiada = "ClaveCambiada";
    public const string SolicitudCambioClave = "SolicitudCambioClave";
    public const string SolicitudClaveAprobada = "SolicitudClaveAprobada";
    public const string SolicitudReinicio = "SolicitudReinicio";
    public const string SolicitudAprobada = "SolicitudAprobada";
    public const string SolicitudRechazada = "SolicitudRechazada";
    public const string MetodosReiniciados = "MetodosReiniciados";
    public const string ClaveTemporalAsignada = "ClaveTemporalAsignada";
    public const string CuentaDesbloqueada = "CuentaDesbloqueada";
    public const string SesionCerrada = "SesionCerrada";
    public const string UsuarioCreado = "UsuarioCreado";
    public const string UsuarioEditado = "UsuarioEditado";
    public const string UsuarioActivado = "UsuarioActivado";
    public const string UsuarioDesactivado = "UsuarioDesactivado";
    public const string AccesosPerfilCambiados = "AccesosPerfilCambiados";
    public const string ConfiguracionCambiada = "ConfiguracionCambiada";
    public const string ReconfirmacionFallida = "ReconfirmacionFallida";
    public const string TemporadaCambiada = "TemporadaCambiada";
    public const string PuntoMarcacionActivado = "PuntoMarcacionActivado";
    public const string PuntoMarcacionDesactivado = "PuntoMarcacionDesactivado";
    public const string EmpresaCreada = "EmpresaCreada";
    public const string EmpresaSuspendida = "EmpresaSuspendida";
    public const string EmpresaReactivada = "EmpresaReactivada";
    public const string EmpresaEliminada = "EmpresaEliminada";
    public const string EmpresaEntrada = "EmpresaEntrada";
    public const string EmpresaSalida = "EmpresaSalida";
    public const string EmpresaEditada = "EmpresaEditada";
    public const string EmpresaRenovada = "EmpresaRenovada";
}

public class Auditoria
{
    private readonly AlimiaDbContext _contexto;
    private readonly IHttpContextAccessor _http;

    public Auditoria(AlimiaDbContext contexto, IHttpContextAccessor http)
    {
        _contexto = contexto;
        _http = http;
    }

    /// <summary>Agrega el evento al contexto; se guarda con el siguiente SaveChanges.</summary>
    public void Registrar(string evento, bool exito, Usuario? usuario = null, string? detalle = null, string? cedula = null)
    {
        var peticion = _http.HttpContext;
        _contexto.AuditoriaAccesos.Add(new AuditoriaAcceso
        {
            UsuarioId = usuario?.Id,
            Cedula = Recortar(usuario?.Cedula ?? cedula, 20),
            Evento = evento,
            Exito = exito,
            Ip = peticion is null ? null : DatosPeticion.Ip(peticion),
            Navegador = peticion is null ? null : DatosPeticion.Navegador(peticion),
            Detalle = Recortar(detalle, 500),
            Fecha = DateTime.Now
        });
    }

    public async Task RegistrarYGuardarAsync(string evento, bool exito, Usuario? usuario = null, string? detalle = null, string? cedula = null)
    {
        Registrar(evento, exito, usuario, detalle, cedula);
        await _contexto.SaveChangesAsync();
    }

    private static string? Recortar(string? texto, int largo) =>
        texto is null ? null : texto.Length <= largo ? texto : texto[..largo];
}

public static class DatosPeticion
{
    public static string Ip(HttpContext contexto) => contexto.Connection.RemoteIpAddress?.ToString() ?? "desconocida";

    public static string Navegador(HttpContext contexto)
    {
        var agente = contexto.Request.Headers.UserAgent.ToString();
        return agente.Length <= 300 ? agente : agente[..300];
    }
}
