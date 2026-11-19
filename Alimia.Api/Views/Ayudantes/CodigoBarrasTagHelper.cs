using System.Text;
using Alimia.Api.Servicios.PuntoVenta;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace Alimia.Api.Views.Ayudantes;

/// <summary>
/// &lt;codigo-barras valor="2000000000015" /&gt;: el EAN-13 como SVG (una barra por cada racha de módulos negros), con
/// el margen en blanco que la pistola necesita a los lados. Ocupa el ancho de su contenedor.
/// </summary>
[HtmlTargetElement("codigo-barras", TagStructure = TagStructure.WithoutEndTag)]
public class CodigoBarrasTagHelper : TagHelper
{
    private const int MargenIzquierdo = 11;
    private const int MargenDerecho = 7;
    private const int Alto = 40;

    public string Valor { get; set; } = string.Empty;

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        var modulos = Ean13.Modulos(Valor);
        var ancho = MargenIzquierdo + modulos.Length + MargenDerecho;
        var barras = new StringBuilder();
        for (var i = 0; i < modulos.Length; i++)
        {
            if (modulos[i] != '1' || (i > 0 && modulos[i - 1] == '1')) continue;
            var largo = 1;
            while (i + largo < modulos.Length && modulos[i + largo] == '1') largo++;
            barras.Append($"<rect x=\"{MargenIzquierdo + i}\" width=\"{largo}\" height=\"{Alto}\"/>");
        }

        output.TagName = "svg";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("class", "codigo-barras");
        output.Attributes.SetAttribute("viewBox", $"0 0 {ancho} {Alto}");
        output.Attributes.SetAttribute("preserveAspectRatio", "none");
        output.Attributes.SetAttribute("shape-rendering", "crispEdges");
        output.Attributes.SetAttribute("role", "img");
        output.Attributes.SetAttribute("aria-label", $"Código de barras {Valor}");
        output.Content.SetHtmlContent(barras.ToString());
    }
}
