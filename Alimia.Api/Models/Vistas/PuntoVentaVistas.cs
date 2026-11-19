namespace Alimia.Api.Models.Vistas;

/// <summary>Lo que se hace con la prenda que lee la pistola.</summary>
public enum ModoPuntoVenta { Vender, Entrada, Consultar }

/// <summary>
/// Página del Punto de venta: el resumen (gráficas), las cuentas a donde llegan transferencias y tarjeta, las
/// categorías (filtro de la tabla y sugerencias al crear o editar una prenda) y la tabla de inventario.
/// </summary>
public record PuntoVentaVista(ResumenPuntoDto Resumen, IReadOnlyList<CajaOpcionDto> Cuentas, IReadOnlyList<OpcionCategoriaDto> Categorias,
    InventarioPrendasDto Inventario)
{
    /// <summary>Formas de pago del mostrador (a crédito no: no hay cliente).</summary>
    public static readonly FormaPago[] FormasPago = [FormaPago.Efectivo, FormaPago.Transferencia, FormaPago.Tarjeta];

    /// <summary>Encabezados de la tabla de inventario: texto, orden que aplica y si es número (va a la derecha).</summary>
    public static readonly (string Texto, OrdenInventario Orden, bool Numero)[] Columnas =
    [
        ("Prenda", OrdenInventario.Prenda, false), ("Categoría", OrdenInventario.Categoria, false), ("Costo", OrdenInventario.Costo, true),
        ("Precio", OrdenInventario.Precio, true), ("Hay", OrdenInventario.Hay, true), ("Vendidas (mes)", OrdenInventario.Vendidas, true),
        ("Valor en tienda", OrdenInventario.Valor, true)
    ];

    /// <summary>Pestañas a las que se vuelve después de imprimir.</summary>
    private static readonly string[] PestanasRegreso = ["vender", "entrada", "consultar", "inventario"];

    /// <summary>La pestaña de donde se mandó a imprimir; si no es una conocida, la indicada.</summary>
    public static string Regreso(string? pestana, string predeterminada) =>
        $"/puntoventa#{(PestanasRegreso.Contains(pestana) ? pestana : predeterminada)}";

    public static string Parcial(ModoPuntoVenta modo) => modo switch
    {
        ModoPuntoVenta.Vender => "_LineaVenta",
        ModoPuntoVenta.Entrada => "_PrendaEntrada",
        _ => "_PrendaConsulta"
    };
}
