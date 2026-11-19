namespace Alimia.Api.Controllers.Ayudantes;

/// <summary>Por qué se llegó a la página de ingreso (?motivo=…) y qué se le dice a la persona.</summary>
public static class MotivosSalida
{
    public const string Inactividad = "inactividad";
    public const string Sesion = "sesion";

    public static readonly IReadOnlyDictionary<string, string> Textos = new Dictionary<string, string>
    {
        [Inactividad] = "Tu sesión se cerró por inactividad.",
        [Sesion] = "Tu sesión terminó. Vuelve a ingresar."
    };
}
