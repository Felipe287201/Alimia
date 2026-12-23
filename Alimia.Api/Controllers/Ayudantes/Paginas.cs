namespace Alimia.Api.Controllers.Ayudantes;

/// <summary>Direcciones de las páginas (vistas MVC). Se usan al redirigir desde el servidor.</summary>
public static class Paginas
{
    public const string Inicio = "/inicio";
    /// <summary>Pestaña Empresas de Administración (solo el Desarrollador).</summary>
    public const string Empresas = "/administracion#empresas";
    public const string Ingreso = "/autenticacion/login";
    public const string CambiarClave = "/autenticacion/cambiar-clave";
    public const string Salir = "/autenticacion/salir";
    /// <summary>Letrero de membresía vencida.</summary>
    public const string Membresia = "/membresia";
    public const string Error = "/error";

    /// <summary>La envía html() de comun.js al pedir una vista parcial: se responde como la API (401, 403, JSON de error).</summary>
    public const string CabeceraVistaParcial = "X-Vista-Parcial";

    /// <summary>
    /// Si la petición es de datos (la API o una vista parcial que pide el JS) y no una página que abre el navegador:
    /// a los datos se les responde con códigos y JSON; a las páginas, con redirecciones y la página de error.
    /// </summary>
    public static bool EsDeDatos(HttpRequest peticion) => EsDeDatos(peticion.Path, peticion);

    public static bool EsDeDatos(PathString ruta, HttpRequest peticion) =>
        ruta.StartsWithSegments("/api") || peticion.Headers.ContainsKey(CabeceraVistaParcial);
}
