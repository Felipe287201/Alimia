using Alimia.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Alimia.Api.Seguridad;

/// <summary>
/// Llave de emergencia del Desarrollador: como nadie está por encima de él, se recupera desde el servidor.
/// Solo funciona para cuentas con rol Desarrollador y pide escribir de nuevo la cédula para confirmar.
///   dotnet run -- restablecer-clave &lt;cedula&gt;   asigna una contraseña temporal y desbloquea la cuenta
///   dotnet run -- reiniciar-metodos &lt;cedula&gt;   borra la app autenticadora y las passkeys
/// El resto de usuarios se gestiona dentro de la app, según la jerarquía de roles.
/// </summary>
public static class ComandosConsola
{
    public static readonly string[] Nombres = { "restablecer-clave", "reiniciar-metodos" };

    public static bool EsComando(string[] args) => args.Length > 0 && Nombres.Contains(args[0]);

    public static async Task<int> EjecutarAsync(IServiceProvider servicios, string[] args)
    {
        if (args.Length != 2)
        {
            Console.WriteLine($"Uso: dotnet run -- {args[0]} <cedula>");
            return 1;
        }

        using var alcance = servicios.CreateScope();
        var contexto = alcance.ServiceProvider.GetRequiredService<AlimiaDbContext>();
        var cedula = args[1].Trim();
        var usuario = await contexto.Usuarios.Include(u => u.Rol).FirstOrDefaultAsync(u => u.Cedula == cedula);
        if (usuario is null || (usuario.Rol?.NivelAcceso ?? 0) < Models.NivelesAcceso.Desarrollador)
        {
            Console.WriteLine("Este comando solo sirve para cuentas con rol Desarrollador.");
            Console.WriteLine("Los demás usuarios se gestionan dentro de Alimia: Administración → Usuarios o Solicitudes de seguridad.");
            return 1;
        }

        Console.Write($"Vas a {(args[0] == "restablecer-clave" ? "asignar una contraseña temporal a" : "borrar la app autenticadora y las passkeys de")} " +
                      $"{usuario.NombreCompleto}. Escribe de nuevo la cédula para confirmar: ");
        // Se ignoran espacios y la marca invisible (BOM) que algunas terminales agregan al pegar o redirigir texto.
        if (Console.ReadLine()?.Trim().Trim('\uFEFF').Trim() != cedula)
        {
            Console.WriteLine("Cancelado: la cédula no coincide.");
            return 1;
        }

        if (args[0] == "restablecer-clave")
        {
            var temporal = Claves.GenerarTemporal();
            PoliticaClaves.Asignar(usuario, temporal, debeCambiarla: true);
            usuario.Activo = true;
            contexto.AuditoriaAccesos.Add(Evento(usuario.Id, cedula, EventosAuditoria.ClaveTemporalAsignada));
            await contexto.SaveChangesAsync();
            Console.WriteLine($"Contraseña temporal de {usuario.NombreCompleto}: {temporal}");
            Console.WriteLine("Deberá cambiarla al entrar. Entrégala en persona y no la guardes.");
        }
        else
        {
            await contexto.UsuarioPasskeys.Where(p => p.UsuarioId == usuario.Id).ExecuteDeleteAsync();
            usuario.TotpSecreto = null;
            usuario.TotpActivo = false;
            usuario.TotpUltimoPaso = null;
            usuario.SelloSeguridad = Guid.NewGuid();
            contexto.AuditoriaAccesos.Add(Evento(usuario.Id, cedula, EventosAuditoria.MetodosReiniciados));
            await contexto.SaveChangesAsync();
            Console.WriteLine($"Se reiniciaron los métodos de {usuario.NombreCompleto}. Configurará la app autenticadora en su siguiente ingreso.");
        }
        return 0;
    }

    private static Models.AuditoriaAcceso Evento(int usuarioId, string cedula, string evento) => new()
    {
        UsuarioId = usuarioId,
        Cedula = cedula,
        Evento = evento,
        Exito = true,
        Ip = "consola",
        Detalle = "Procedimiento de emergencia desde la consola del servidor",
        Fecha = DateTime.Now
    };
}
