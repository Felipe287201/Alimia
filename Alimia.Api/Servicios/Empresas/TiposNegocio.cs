using Alimia.Api.Models;

namespace Alimia.Api.Servicios.Empresas;

/// <summary>Nombre de cada tipo de negocio y las categorías con que arranca.</summary>
public static class TiposNegocio
{
    public static string Nombre(TipoNegocio tipo) => tipo switch
    {
        TipoNegocio.Ropa => "Ropa y calzado",
        TipoNegocio.Alimentos => "Alimentos",
        _ => "Otro (las categorías las crea la tienda)"
    };

    public static IReadOnlyList<string> Categorias(TipoNegocio tipo) => tipo switch
    {
        TipoNegocio.Ropa => ["Camisas", "Camisetas", "Blusas", "Pantalones", "Jeans", "Shorts", "Faldas", "Vestidos", "Chaquetas",
            "Buzos", "Ropa interior", "Pijamas", "Ropa deportiva", "Calzado", "Accesorios"],
        TipoNegocio.Alimentos => ["Alimentos", "Bebidas", "Lácteos", "Carnes", "Aceites", "Granos y harinas", "Condimentos", "Empaques", "Aseo"],
        _ => []
    };
}
