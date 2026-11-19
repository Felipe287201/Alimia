using Microsoft.AspNetCore.Mvc;

namespace Alimia.Api.Controllers.Ayudantes;

/// <summary>Mensajes en español cuando un dato del formulario o de la API no se puede leer (por defecto salen en inglés).</summary>
public static class MensajesValidacion
{
    private const string Invalido = "Hay un dato que no es válido. Revisa los campos.";
    private const string Obligatorio = "Falta un dato obligatorio. Revisa los campos.";

    public static void Configurar(MvcOptions opciones)
    {
        var mensajes = opciones.ModelBindingMessageProvider;
        mensajes.SetValueMustNotBeNullAccessor(_ => Obligatorio);
        mensajes.SetMissingBindRequiredValueAccessor(_ => Obligatorio);
        mensajes.SetMissingKeyOrValueAccessor(() => Obligatorio);
        mensajes.SetMissingRequestBodyRequiredValueAccessor(() => Obligatorio);
        mensajes.SetAttemptedValueIsInvalidAccessor((_, _) => Invalido);
        mensajes.SetNonPropertyAttemptedValueIsInvalidAccessor(_ => Invalido);
        mensajes.SetUnknownValueIsInvalidAccessor(_ => Invalido);
        mensajes.SetNonPropertyUnknownValueIsInvalidAccessor(() => Invalido);
        mensajes.SetValueIsInvalidAccessor(_ => Invalido);
        mensajes.SetValueMustBeANumberAccessor(_ => Invalido);
        mensajes.SetNonPropertyValueMustBeANumberAccessor(() => Invalido);
    }
}
