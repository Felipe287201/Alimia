using Alimia.Api.Models;

namespace Alimia.Api.Views.Ayudantes;

/// <summary>Cómo se muestra a la persona de la sesión en el encabezado (avatar con iniciales y color del rol).</summary>
public static class FormatoSesion
{
    public static string Iniciales(string nombre)
    {
        var partes = nombre.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (partes.Length == 0) return string.Empty;
        var iniciales = partes.Length > 1 ? $"{partes[0][0]}{partes[^1][0]}" : $"{partes[0][0]}";
        return iniciales.ToUpperInvariant();
    }

    /// <summary>El color del avatar distingue el rol de un vistazo.</summary>
    public static string ClaseRol(int nivel) => nivel switch
    {
        >= NivelesAcceso.Desarrollador => "rol-desarrollador",
        >= NivelesAcceso.Total => "rol-administrador",
        >= NivelesAcceso.Inventario => "rol-inventario",
        _ => "rol-consulta"
    };
}
