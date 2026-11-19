namespace Alimia.Api.Views.Ayudantes;

/// <summary>
/// Medidas del rollo de la impresora POS, en milímetros (un solo lugar: de aquí salen los estilos y el tamaño de hoja
/// que se le pide a Chrome al imprimir).
/// </summary>
public static class ImpresoraPos
{
    public const int AnchoMm = 58;
    public const int AltoEtiquetaMm = 30;

    /// <summary>Variables de estilo para app.css (--ancho-papel, --alto-etiqueta).</summary>
    public static string Variables => $"--ancho-papel: {AnchoMm}mm; --alto-etiqueta: {AltoEtiquetaMm}mm";
}
