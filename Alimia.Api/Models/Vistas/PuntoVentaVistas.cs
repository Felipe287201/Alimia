using Alimia.Api.Views.Ayudantes;

namespace Alimia.Api.Models.Vistas;

/// <summary>La tabla de inventario y si las unidades se pueden corregir ahí mismo (el administrador).</summary>
public record InventarioPrendasVista(InventarioPrendasDto Datos, bool CorrigeExistencias);

/// <summary>Consultar: la prenda leída y cuántas hay de cada uno de sus colores (vacío si no tiene colores).</summary>
public record PrendaConsultaVista(PrendaDto Prenda, IReadOnlyList<ColorPrendaDto> Colores)
{
    /// <summary>Lo que hay en el inventario de la prenda: con colores, la suma de todos; sin colores, la suya.</summary>
    public decimal Quedan => Colores.Count > 0 ? Colores.Sum(c => c.Hay) : Prenda.StockActual;
}
/// <summary>Meta de vendedores (solo el administrador): las metas configuradas de cada sección.</summary>
public record MetaVendedoresVista(IReadOnlyList<MetaVentaDto> Metas)
{
    public IReadOnlyList<MetaVentaDto> MetasDe(SeccionPrenda seccion) => Metas.Where(m => m.Seccion == seccion).ToList();
}

/// <summary>Una fila de las metas de una sección; vacía (Meta null): la plantilla para agregar.</summary>
public record FilaMetaVista(SeccionPrenda Seccion, int Indice, MetaVentaDto? Meta);

/// <summary>Lo que se hace con la prenda que lee la pistola.</summary>
public enum ModoPuntoVenta { Vender, Consultar }

/// <summary>
/// Página del Punto de venta: el resumen (gráficas) y las metas (null los dos si quien entra no es administrador), lo
/// que vendió cada vendedor hoy (lo ven todos), las cuentas a donde llegan transferencias y tarjeta, las categorías,
/// tallas y colores de la tienda (filtros de la tabla, sugerencias y lista para escoger al crear o editar una prenda, y
/// Entrada › Colores) y la tabla de inventario (null si la persona no tiene permiso de verlo).
/// </summary>
public record PuntoVentaVista(ResumenPuntoDto? Resumen, MetaVendedoresVista? Metas, MetasVendedoresDto VentasVendedor,
    IReadOnlyList<CajaOpcionDto> Cuentas, IReadOnlyList<OpcionVendedorDto> Vendedores, IReadOnlyList<OpcionCategoriaDto> Categorias,
    IReadOnlyList<string> Tallas, IReadOnlyList<ColorTiendaDto> Colores, InventarioPrendasVista? Inventario)
{
    /// <summary>Secciones de la página: el Inventario, el Resumen y la Meta de vendedores solo si vienen.</summary>
    public IReadOnlyList<Pestana> Pestanas =>
    [
        new("vender", "Vender"), new("entrada", "Entrada"), new("consultar", "Consultar"),
        .. Inventario is null ? Array.Empty<Pestana>() : [new Pestana("inventario", "Inventario")],
        .. Resumen is null ? Array.Empty<Pestana>() : [new Pestana("resumen", "Resumen")],
        .. Metas is null ? Array.Empty<Pestana>() : [new Pestana("metas", "Meta de vendedores")],
        new("ventas-vendedor", "Ventas por vendedor")
    ];

    /// <summary>Entrada › Colores muestra de a 5 para que la lista no crezca sin fin.</summary>
    public const int ColoresPorPagina = 5;

    public PaginaResultado<ColorTiendaDto> PrimerosColores => PaginaResultado<ColorTiendaDto>.DeLista(Colores, 1, ColoresPorPagina);

    /// <summary>Formas de pago del mostrador (a crédito no: no hay cliente).</summary>
    public static readonly FormaPago[] FormasPago = [FormaPago.Efectivo, FormaPago.Transferencia, FormaPago.Tarjeta];

    /// <summary>Secciones que se escogen al crear una prenda (cada una con su meta de venta).</summary>
    public static readonly SeccionPrenda[] Secciones = Enum.GetValues<SeccionPrenda>();

    /// <summary>Billetes con que suelen pagar: botones de «¿Con cuánto paga?» para no escribirlos.</summary>
    public static readonly int[] BilletesComunes = [20_000, 50_000, 100_000];

    /// <summary>Encabezados de la tabla de inventario: texto, orden que aplica y si es número (va a la derecha).</summary>
    public static readonly (string Texto, OrdenInventario Orden, bool Numero)[] Columnas =
    [
        ("Prenda", OrdenInventario.Prenda, false), ("Color", OrdenInventario.Color, false), ("Talla", OrdenInventario.Talla, false), ("Categoría", OrdenInventario.Categoria, false), ("Costo", OrdenInventario.Costo, true),
        ("Precio", OrdenInventario.Precio, true), ("Cantidad actual", OrdenInventario.Hay, true), ("Total costo", OrdenInventario.ValorCosto, true),
        ("Total venta", OrdenInventario.Valor, true)
    ];

    /// <summary>En la dirección de las etiquetas: «hoja=true» las imprime juntas en hojas carta; si no, una por etiqueta del rollo.</summary>
    public const string ParametroHoja = "hoja";

    public static bool EnHoja(string? valor) => bool.TryParse(valor, out var enHoja) && enHoja;

    /// <summary>Lo más vendido como barras (unidades).</summary>
    public static IReadOnlyList<Barra> Barras(IEnumerable<MasVendidaDto> masVendidas) =>
        masVendidas.Select(m => new Barra(m.Nombre, m.Unidades, $"{Formatos.Numero(m.Unidades)} vendidas", Formatos.Numero(m.Unidades))).ToList();
    /// <summary>Pestañas a las que se vuelve después de imprimir.</summary>
    private static readonly string[] PestanasRegreso = ["vender", "entrada", "consultar", "inventario"];

    /// <summary>La pestaña de donde se mandó a imprimir; si no es una conocida, la indicada.</summary>
    public static string Regreso(string? pestana, string predeterminada) =>
        $"/puntoventa#{(PestanasRegreso.Contains(pestana) ? pestana : predeterminada)}";
}

/// <summary>Una fila de las gráficas de barras horizontales del Resumen (_Barras).</summary>
/// <param name="Descripcion">Lo que leen los lectores de pantalla después del texto («3 vendidas»).</param>
/// <param name="ValorTexto">Lo que se ve al lado del texto.</param>
public record Barra(string Texto, decimal Valor, string Descripcion, string ValorTexto);
