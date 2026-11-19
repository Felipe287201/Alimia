namespace Alimia.Api.Models.Vistas;

/// <summary>Passkeys de la persona en Mi cuenta y seguridad, con lo que hace falta para poder agregar una.</summary>
public record PasskeysVista(IReadOnlyList<PasskeyDto> Lista, bool Habilitadas, bool AppActiva)
{
    public bool PuedeAgregar => Habilitadas && AppActiva;

    /// <summary>Por qué no hay passkeys o no se pueden agregar (el navegador puede sumar «no admite passkeys»).</summary>
    public string Aviso =>
        !Habilitadas ? "Las passkeys no están habilitadas en Alimia."
        : !AppActiva ? "Primero configura la app autenticadora (se pide al ingresar)."
        : Lista.Count == 0 ? "Aún no tienes passkeys."
        : string.Empty;
}
