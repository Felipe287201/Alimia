using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace Alimia.Api.Views.Ayudantes;

/// <summary>
/// &lt;icono nombre="caja" /&gt; → ícono del sprite propio. La dirección del sprite lleva su huella de versión,
/// así el navegador no usa una copia vieja cuando cambia.
/// </summary>
[HtmlTargetElement("icono", TagStructure = TagStructure.WithoutEndTag)]
public class IconoTagHelper : TagHelper
{
    public const string RutaSprite = "/img/iconos.svg";

    private readonly IFileVersionProvider _versiones;
    private readonly IHttpContextAccessor _http;

    public IconoTagHelper(IFileVersionProvider versiones, IHttpContextAccessor http)
    {
        _versiones = versiones;
        _http = http;
    }

    public string Nombre { get; set; } = string.Empty;

    /// <summary>Clases extra del ícono.</summary>
    public string? Clase { get; set; }

    /// <summary>Dirección del sprite con su versión; las plantillas la dejan en &lt;html data-iconos&gt; para svgIcono() de comun.js.</summary>
    public static string DireccionSprite(IFileVersionProvider versiones, HttpContext http) =>
        versiones.AddFileVersionToPath(http.Request.PathBase, RutaSprite);

    public override void Process(TagHelperContext contexto, TagHelperOutput salida)
    {
        var sprite = DireccionSprite(_versiones, _http.HttpContext!);
        salida.TagName = "svg";
        salida.TagMode = TagMode.StartTagAndEndTag;
        salida.Attributes.SetAttribute("class", string.IsNullOrEmpty(Clase) ? "icono" : $"icono {Clase}");
        salida.Attributes.SetAttribute("aria-hidden", "true");
        salida.Content.SetHtmlContent($"<use href=\"{System.Net.WebUtility.HtmlEncode(sprite + "#" + Nombre)}\"/>");
    }
}
