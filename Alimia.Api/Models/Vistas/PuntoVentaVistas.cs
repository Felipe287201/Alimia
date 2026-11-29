using Alimia.Api.Views.Ayudantes;

namespace Alimia.Api.Models.Vistas;

/// <summary>Lo que se hace con la prenda que lee la pistola.</summary>
public enum ModoPuntoVenta { Vender, Consultar }

/// <summary>
/// Página del Punto de venta: el resumen (gráficas; null si quien entra no es administrador), las cuentas a donde
/// llegan transferencias y tarjeta, las categorías (filtro de la tabla y sugerencias al crear o editar una prenda) y la
/// tabla de inventario (null si la persona no tiene permiso de verlo).
/// </summary>
public record PuntoVentaVista(ResumenPuntoDto? Resumen, IReadOnlyList<CajaOpcionDto> Cuentas, IReadOnlyList<OpcionVendedorDto> Vendedores,
    IReadOnlyList<OpcionCategoriaDto> Categorias, IReadOnlyList<string> Tallas, InventarioPrendasDto? Inventario)
{
    /// <summary>Secciones de la página: el Inventario y el Resumen solo si vienen.</summary>
    public IReadOnlyList<Pestana> Pestanas =>
    [
        new("vender", "Vender"), new("entrada", "Entrada"), new("consultar", "Consultar"),
        .. Inventario is null ? Array.Empty<Pestana>() : [new Pestana("inventario", "Inventario")],
        .. Resumen is null ? Array.Empty<Pestana>() : [new Pestana("resumen", "Resumen")]
    ];

    /// <summary>Formas de pago del mostrador (a crédito no: no hay cliente).</summary>
    public static readonly FormaPago[] FormasPago = [FormaPago.Efectivo, FormaPago.Transferencia, FormaPago.Tarjeta];

    /// <summary>Billetes con que suelen pagar: botones de «¿Con cuánto paga?» para no escribirlos.</summary>
    public static readonly int[] BilletesComunes = [20_000, 50_000, 100_000];

    /// <summary>Encabezados de la tabla de inventario: texto, orden que aplica y si es número (va a la derecha).</summary>
    public static readonly (string Texto, OrdenInventario Orden, bool Numero)[] Columnas =
    [
        ("Prenda", OrdenInventario.Prenda, false), ("Talla", OrdenInventario.Talla, false), ("Categoría", OrdenInventario.Categoria, false), ("Costo", OrdenInventario.Costo, true),
        ("Precio", OrdenInventario.Precio, true), ("Hay", OrdenInventario.Hay, true), ("Vendidas (mes)", OrdenInventario.Vendidas, true),
        ("Valor en tienda", OrdenInventario.Valor, true)
    ];

    /// <summary>En la dirección de las etiquetas: «hoja=true» las imprime juntas en hojas carta; si no, una por etiqueta del rollo.</summary>
    public const string ParametroHoja = "hoja";

    public static bool EnHoja(string? valor) => bool.TryParse(valor, out var enHoja) && enHoja;

    /// <summary>Lo más vendido como barras (unidades).</summary>
    public static IReadOnlyList<Barra> Barras(IEnumerable<MasVendidaDto> masVendidas) =>
        masVendidas.Select(m => new Barra(m.Nombre, m.Unidades, $"{Formatos.Numero(m.Unidades)} vendidas", Formatos.Numero(m.Unidades))).ToList();

    /// <summary>Lo vendido por cada persona como barras (pesos).</summary>
    public static IReadOnlyList<Barra> Barras(IEnumerable<VendedorDiaDto> vendedores) =>
        vendedores.Select(v => new Barra(v.Nombre, v.Total, Formatos.Pesos(v.Total), Formatos.Pesos(v.Total))).ToList();

    /// <summary>Pestañas a las que se vuelve después de imprimir.</summary>
    private static readonly string[] PestanasRegreso = ["vender", "entrada", "consultar", "inventario"];

    /// <summary>La pestaña de donde se mandó a imprimir; si no es una conocida, la indicada.</summary>
    public static string Regreso(string? pestana, string predeterminada) =>
        $"/puntoventa#{(PestanasRegreso.Contains(pestana) ? pestana : predeterminada)}";

    public static string Parcial(ModoPuntoVenta modo) => modo switch
    {
        ModoPuntoVenta.Vender => "_LineaVenta",
        _ => "_PrendaConsulta"
    };
}

/// <summary>Una fila de las gráficas de barras horizontales del Resumen (_Barras).</summary>
/// <param name="Descripcion">Lo que leen los lectores de pantalla después del texto («3 vendidas»).</param>
/// <param name="ValorTexto">Lo que se ve al lado del texto.</param>
public record Barra(string Texto, decimal Valor, string Descripcion, string ValorTexto);
