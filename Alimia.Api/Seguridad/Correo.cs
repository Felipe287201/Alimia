using System.Net;
using System.Net.Mail;
using System.Threading.Channels;
using Microsoft.Extensions.Options;

namespace Alimia.Api.Seguridad;

public class OpcionesCorreo
{
    public string Servidor { get; set; } = string.Empty;
    public int Puerto { get; set; } = 587;
    public bool UsarSsl { get; set; } = true;
    public string Usuario { get; set; } = string.Empty;
    public string Clave { get; set; } = string.Empty;
    public string Remitente { get; set; } = string.Empty;
    public string NombreRemitente { get; set; } = "Alimia";

    public bool Configurado => !string.IsNullOrWhiteSpace(Servidor) && !string.IsNullOrWhiteSpace(Remitente);
}

public record MensajeCorreo(string Destinatario, string Asunto, string CuerpoHtml);

/// <summary>
/// Cola de correos. Se envían en segundo plano para que la respuesta tarde lo mismo
/// exista o no el usuario (así nadie averigua qué correos están registrados).
/// </summary>
public class ColaCorreos
{
    private readonly Channel<MensajeCorreo> _canal = Channel.CreateBounded<MensajeCorreo>(
        new BoundedChannelOptions(500) { FullMode = BoundedChannelFullMode.DropOldest });

    public void Encolar(MensajeCorreo mensaje) => _canal.Writer.TryWrite(mensaje);

    public IAsyncEnumerable<MensajeCorreo> LeerTodos(CancellationToken cancelacion) => _canal.Reader.ReadAllAsync(cancelacion);
}

public class EnviadorCorreos : BackgroundService
{
    private readonly ColaCorreos _cola;
    private readonly IOptionsMonitor<OpcionesCorreo> _opciones;
    private readonly ILogger<EnviadorCorreos> _logger;

    public EnviadorCorreos(ColaCorreos cola, IOptionsMonitor<OpcionesCorreo> opciones, ILogger<EnviadorCorreos> logger)
    {
        _cola = cola;
        _opciones = opciones;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken cancelacion)
    {
        await foreach (var mensaje in _cola.LeerTodos(cancelacion))
        {
            var opciones = _opciones.CurrentValue;
            if (!opciones.Configurado)
            {
                _logger.LogWarning("Correo sin configurar (sección \"Correo\" de appsettings). No se envió a {Destinatario}: {Asunto}\n{Cuerpo}",
                    mensaje.Destinatario, mensaje.Asunto, mensaje.CuerpoHtml);
                continue;
            }

            try
            {
                using var cliente = new SmtpClient(opciones.Servidor, opciones.Puerto)
                {
                    EnableSsl = opciones.UsarSsl,
                    Credentials = new NetworkCredential(opciones.Usuario, opciones.Clave),
                    Timeout = 15000
                };
                using var correo = new MailMessage
                {
                    From = new MailAddress(opciones.Remitente, opciones.NombreRemitente),
                    Subject = mensaje.Asunto,
                    Body = mensaje.CuerpoHtml,
                    IsBodyHtml = true
                };
                correo.To.Add(mensaje.Destinatario);
                await cliente.SendMailAsync(correo, cancelacion);
            }
            catch (Exception error) when (error is SmtpException or InvalidOperationException or FormatException)
            {
                _logger.LogError(error, "No se pudo enviar el correo \"{Asunto}\" a {Destinatario}.", mensaje.Asunto, mensaje.Destinatario);
            }
        }
    }
}
