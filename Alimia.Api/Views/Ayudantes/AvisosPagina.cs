namespace Alimia.Api.Views.Ayudantes;

/// <summary>
/// Aviso para la página siguiente tras un formulario MVC (guardar y redirigir): se guarda en TempData con esta clave,
/// la plantilla lo deja en &lt;body data-aviso&gt; y comun.js lo muestra como aviso flotante.
/// </summary>
public static class AvisosPagina
{
    public const string Clave = "Aviso";
}
