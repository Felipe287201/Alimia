using System.Net;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace Alimia.Api.Views.Ayudantes;

/// <summary>
/// Ventana modal de Bootstrap con el marco de siempre (centrada, pantalla completa en celular, título y botón cerrar).
/// La vista solo escribe su cuerpo (.modal-body) y su pie (.modal-footer):
/// &lt;ventana id="modalPedir" titulo="Pedir" titulo-id="pedirTitulo" formulario="formPedir"&gt;…&lt;/ventana&gt;
/// </summary>
[HtmlTargetElement("ventana")]
public class VentanaTagHelper : TagHelper
{
    public string Id { get; set; } = string.Empty;
    public string Titulo { get; set; } = string.Empty;

    /// <summary>Id del título, para cambiarlo desde el JS (por defecto, el de la ventana + «Titulo»).</summary>
    public string? TituloId { get; set; }

    /// <summary>Si se indica, el contenido es un &lt;form&gt; con este id (el JS lo envía) que pasa por validar() de comun.js.</summary>
    public string? Formulario { get; set; }

    /// <summary>El cuerpo se desplaza dentro de la ventana en lugar de alargarla.</summary>
    public bool Desplazable { get; set; }

    /// <summary>Ventana ancha (modal-lg).</summary>
    public bool Grande { get; set; }

    /// <summary>Centrada en la pantalla; la de notificaciones va arriba.</summary>
    public bool Centrada { get; set; } = true;

    /// <summary>Títulos que llevan un nombre largo: se recortan en una línea.</summary>
    public bool RecortarTitulo { get; set; }

    public override async Task ProcessAsync(TagHelperContext contexto, TagHelperOutput salida)
    {
        var tituloId = TituloId ?? $"{Id}Titulo";
        var dialogo = string.Join(' ', new[]
        {
            "modal-dialog",
            Centrada ? "modal-dialog-centered" : null,
            Desplazable ? "modal-dialog-scrollable" : null,
            "modal-fullscreen-sm-down",
            Grande ? "modal-lg" : null
        }.Where(c => c is not null));
        var contenido = Formulario is null
            ? "<div class=\"modal-content\">"
            : $"<form class=\"modal-content\" id=\"{WebUtility.HtmlEncode(Formulario)}\" novalidate data-validar>";

        salida.TagName = "div";
        salida.TagMode = TagMode.StartTagAndEndTag;
        salida.Attributes.SetAttribute("class", "modal fade");
        salida.Attributes.SetAttribute("id", Id);
        salida.Attributes.SetAttribute("tabindex", "-1");
        // Tocar afuera no la cierra (no se pierde lo escrito): se cierra con ✕, Cancelar o Esc.
        salida.Attributes.SetAttribute("data-bs-backdrop", "static");
        salida.Attributes.SetAttribute("aria-labelledby", tituloId);
        salida.Attributes.SetAttribute("aria-hidden", "true");

        salida.PreContent.SetHtmlContent(
            $"<div class=\"{dialogo}\">{contenido}<div class=\"modal-header\">" +
            $"<h2 class=\"modal-title fs-5{(RecortarTitulo ? " text-truncate" : "")}\" id=\"{WebUtility.HtmlEncode(tituloId)}\">{WebUtility.HtmlEncode(Titulo)}</h2>" +
            "<button type=\"button\" class=\"btn-close\" data-bs-dismiss=\"modal\" aria-label=\"Cerrar\"></button></div>");
        salida.Content.SetHtmlContent(await salida.GetChildContentAsync());
        salida.PostContent.SetHtmlContent($"{(Formulario is null ? "</div>" : "</form>")}</div>");
    }
}
