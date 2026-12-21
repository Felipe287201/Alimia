namespace Alimia.Api.Views.Ayudantes;

/// <summary>
/// Medidas del rollo de la impresora POS, en milímetros (un solo lugar: de aquí salen los estilos y el tamaño de hoja
/// que se le pide a Chrome al imprimir).
/// </summary>
public static class ImpresoraPos
{
    public const int AnchoMm = 58;
    public const int AltoEtiquetaMm = 40;

    /// <summary>
    /// Hoja más larga que se le pide a la impresora en lo que puede salir muy largo (Ventas del día): si la hoja es más
    /// larga que lo que acepta su controlador, la impresora encoge todo para que quepa y la letra sale diminuta.
    /// </summary>
    public const int LargoMaximoMm = 297;

    /// <summary>Hoja carta de una impresora normal, para imprimir las etiquetas juntas y recortarlas.</summary>
    public const int AnchoCartaMm = 216;
    public const int AltoCartaMm = 279;
    public const int MargenCartaMm = 8;

    /// <summary>Variables de estilo para app.css (--ancho-papel, --alto-etiqueta, --ancho-carta, --margen-carta).</summary>
    public static string Variables =>
        $"--ancho-papel: {AnchoMm}mm; --alto-etiqueta: {AltoEtiquetaMm}mm; --ancho-carta: {AnchoCartaMm}mm; --margen-carta: {MargenCartaMm}mm";
}
