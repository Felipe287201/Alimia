using Alimia.Api.Views.Ayudantes;

namespace Alimia.Api.Controllers.Ayudantes;

/// <summary>Aviso tras un conteo físico (insumo o producto terminado): lo que decía el sistema, lo contado y el ajuste.</summary>
public static class AvisosConteo
{
    public static string Texto(ConteoRegistradoDto conteo)
    {
        var unidad = conteo.UnidadMedida;
        if (conteo.Diferencia == 0)
            return $"Conteo de {conteo.Producto}: cuadra con el sistema ({Formatos.Numero(conteo.Contada)} {unidad}).";
        var diferencia = $"{Formatos.Numero(Math.Abs(conteo.Diferencia))} {unidad}";
        return $"Conteo de {conteo.Producto}: el sistema decía {Formatos.Numero(conteo.Sistema)} {unidad} y contaste " +
               $"{Formatos.Numero(conteo.Contada)} {unidad}. Quedó el ajuste: " +
               (conteo.Diferencia > 0 ? $"había {diferencia} de más." : $"faltaban {diferencia}.");
    }
}
