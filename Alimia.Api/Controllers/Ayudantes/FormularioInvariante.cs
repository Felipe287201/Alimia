using System.Globalization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Alimia.Api.Controllers.Ayudantes;

/// <summary>
/// Lee los formularios con formato invariante. Los campos numéricos y de fecha del navegador siempre envían
/// «1234.5» y «2026-11-04», pero el servidor usa es-CO (coma decimal) y los leería mal.
/// Reemplaza a FormValueProviderFactory y JQueryFormValueProviderFactory de MVC, que leen con la cultura del servidor.
/// </summary>
public class FormularioInvarianteFactory : IValueProviderFactory
{
    public async Task CreateValueProviderAsync(ValueProviderFactoryContext contexto)
    {
        var peticion = contexto.ActionContext.HttpContext.Request;
        if (!peticion.HasFormContentType) return;
        var formulario = await peticion.ReadFormAsync();
        contexto.ValueProviders.Add(new FormValueProvider(BindingSource.Form, formulario, CultureInfo.InvariantCulture));
    }

    /// <summary>Valor para un campo numérico o de fecha del formulario (el mismo formato que envía el navegador).</summary>
    public static string ParaCampo(decimal valor) => valor.ToString(CultureInfo.InvariantCulture);

    public static string? ParaCampo(DateOnly? valor) => valor?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
