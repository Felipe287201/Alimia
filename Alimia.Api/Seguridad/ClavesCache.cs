namespace Alimia.Api.Seguridad;

/// <summary>Nombres de las entradas de memoria temporal (IMemoryCache) que comparten varios servicios.</summary>
public static class ClavesCache
{
    /// <summary>El usuario confirmó con su app hace poco: puede agregar o quitar passkeys sin pedir otro código.</summary>
    public static string Reconfirmacion(int usuarioId) => $"reconfirmado:{usuarioId}";

    /// <summary>Reto pendiente para registrar una passkey.</summary>
    public static string RetoRegistro(int usuarioId) => $"reto-registro:{usuarioId}";

    /// <summary>Secreto del QR de la primera configuración, para mostrar el mismo QR si vuelve a ingresar.</summary>
    public static string QrNuevo(int usuarioId) => $"totp-nuevo:{usuarioId}";
}
