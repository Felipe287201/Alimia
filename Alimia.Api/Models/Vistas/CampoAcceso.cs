namespace Alimia.Api.Models.Vistas;

/// <summary>
/// Campo de las pantallas de acceso: etiqueta, ícono dentro de un input-group y, si es contraseña,
/// botón para verla y aviso de Bloq Mayús (los maneja acceso.js). Nombre y Valor son los del formulario, si se envía
/// al servidor (las contraseñas nunca se devuelven). Error es el mensaje si falta (data-error, ver validar() de comun.js).
/// </summary>
public record CampoAcceso(
    string Id,
    string Etiqueta,
    string Icono,
    string Ejemplo,
    string Autocompletar,
    string Tipo = "text",
    string? ModoTeclado = null,
    int Maximo = CampoAcceso.MaximoClave,
    bool Enfocar = false,
    string? Nombre = null,
    string? Valor = null,
    string? Error = null)
{
    public const int MaximoClave = 128;
    public const int MaximoCedula = 20;
    public const int MaximoTelefono = 20;

    public bool EsClave => Tipo == "password";
}
