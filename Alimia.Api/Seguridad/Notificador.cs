using System.Net;
using Alimia.Api.Data;
using Alimia.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Alimia.Api.Seguridad;

/// <summary>Avisos de seguridad: notificación dentro de la aplicación y correo. Los correos solo avisan, nunca traen botones para aprobar.</summary>
public class Notificador
{
    private readonly AlimiaDbContext _contexto;
    private readonly ColaCorreos _cola;

    public Notificador(AlimiaDbContext contexto, ColaCorreos cola)
    {
        _contexto = contexto;
        _cola = cola;
    }

    /// <summary>Agrega la notificación al contexto (se guarda con el siguiente SaveChanges) y encola el correo.</summary>
    public void AvisarUsuario(Usuario usuario, string titulo, string mensaje)
    {
        _contexto.Notificaciones.Add(new Notificacion { UsuarioId = usuario.Id, Titulo = titulo, Mensaje = mensaje, Fecha = DateTime.Now });
        EnviarCorreo(usuario, titulo, mensaje);
    }

    public void EnviarCorreo(Usuario usuario, string titulo, string mensaje)
    {
        if (string.IsNullOrWhiteSpace(usuario.CorreoElectronico)) return;
        _cola.Encolar(new MensajeCorreo(usuario.CorreoElectronico, $"Alimia · {titulo}",
            Plantilla(usuario.Nombres, titulo, mensaje)));
    }

    /// <param name="nivelSolicitante">Solo se avisa a administradores de nivel superior a este (los que pueden resolver).</param>
    /// <remarks>
    /// Se avisa a los de la empresa. Al Desarrollador (global) solo le llega lo que nadie de la empresa puede resolver
    /// (lo de un Administrador), con el nombre de la empresa en el título.
    /// </remarks>
    public async Task AvisarAdministradoresAsync(string titulo, string mensaje, int? excepto = null, int nivelSolicitante = 0)
    {
        var avisarGlobales = nivelSolicitante >= NivelesAcceso.Total;
        var administradores = await _contexto.Usuarios
            .Where(u => u.Activo && u.Rol!.NivelAcceso >= NivelesAcceso.Total && u.Rol.NivelAcceso > nivelSolicitante && u.Id != excepto
                        && (u.EmpresaId != null || avisarGlobales))
            .ToListAsync();
        if (avisarGlobales && administradores.Any(u => u.EmpresaId is null))
        {
            var empresa = await _contexto.Empresas.Where(e => e.Id == _contexto.EmpresaActual).Select(e => e.Nombre).FirstOrDefaultAsync();
            if (empresa is not null) titulo = $"{titulo} · {empresa}";
        }
        foreach (var administrador in administradores) AvisarUsuario(administrador, titulo, mensaje);
    }

    private static string Plantilla(string nombre, string titulo, string mensaje)
    {
        return $"""
            <div style="font-family:Segoe UI,Arial,sans-serif;max-width:520px;color:#26231f">
              <h2 style="color:#c4552b">{WebUtility.HtmlEncode(titulo)}</h2>
              <p>Hola {WebUtility.HtmlEncode(nombre)},</p>
              <p>{WebUtility.HtmlEncode(mensaje)}</p>
              <p style="font-size:12px;color:#7a756c">Si no reconoces esta acción, avisa de inmediato al administrador de Alimia.
              Alimia nunca te pedirá tu contraseña ni tus códigos por correo.</p>
            </div>
            """;
    }
}
