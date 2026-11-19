using Alimia.Api.Views.Ayudantes;

namespace Alimia.Api.Models.Vistas;

/// <summary>Página del Inventario: pestañas Insumos (alertas, tabla, consumo y pedidos por confirmar), Referencias y Proveedores.</summary>
public record InventarioVista(
    AlertasInventarioDto Alertas,
    IReadOnlyList<OpcionCatalogoDto> Categorias,
    TablaInsumosVista Tabla,
    /// <summary>null mientras no haya insumos activos (empresa recién creada).</summary>
    ConsumoDto? Consumo,
    PaginaResultado<PedidoDto> Pedidos,
    IReadOnlyList<ReferenciaDto> Referencias,
    IReadOnlyList<ProveedorDto> Proveedores);

/// <summary>Una página de la tabla de insumos y la plata guardada en bodega de todos los que cumplen el filtro.</summary>
public record TablaInsumosVista(PaginaResultado<ProductoDto> Insumos, decimal ValorEnBodega);

/// <summary>Tarjeta de un estado (Agotado, Por agotarse, Por vencer) con sus primeros insumos.</summary>
public record TarjetaAlertaVista(string Estado, IReadOnlyList<ProductoResumenDto> Productos)
{
    public const int Visibles = 2;

    public string ClaseEstado => EstadosInventarioVista.Clase(Estado);
}

/// <summary>Formulario de insumo: nuevo o edición de uno existente (solo en Inventario: lo decide quien administra).</summary>
public class InsumoFormularioVista
{
    public int? Id { get; init; }
    public bool EsNuevo => Id is null;
    public ProductoCrearDto Datos { get; init; } = new();
    public string? UrlImagen { get; init; }
    /// <summary>Existencias con su unidad (solo al editar: cambian con pedidos y salidas).</summary>
    public string? Existencias { get; init; }
    public required CatalogosInsumoDto Catalogos { get; init; }

    public string Titulo => EsNuevo ? "Nuevo insumo" : "Editar producto";
    public const string Volver = "/productos";
}

/// <summary>Una fila de «Proveedores y precios» del formulario de insumo (la plantilla vacía va en blanco, sin precio 0).</summary>
public record FilaProveedorVista(int Indice, PresentacionProveedorDto Fila, CatalogosInsumoDto Catalogos, bool EnBlanco = false);

/// <summary>Textos de la gráfica de consumo según el periodo elegido.</summary>
public static class GraficaConsumo
{
    public record Periodo(string Clave, string Nombre, string[] Barras, string Texto);

    public static readonly IReadOnlyList<Periodo> Periodos =
    [
        new(PeriodosConsumo.Semana, "Semana", ["Hace 3 sem.", "Hace 2 sem.", "Sem. pasada", "Esta semana"], "por semana"),
        new(PeriodosConsumo.Mes, "Mes", ["Hace 3 meses", "Hace 2 meses", "Mes pasado", "Este mes"], "por mes"),
        new(PeriodosConsumo.Trimestre, "Trimestre", ["Hace 3 trim.", "Hace 2 trim.", "Trim. pasado", "Este trimestre"], "por trimestre"),
        new(PeriodosConsumo.Anio, "Año", ["Hace 3 años", "Hace 2 años", "Año pasado", "Este año"], "por año")
    ];

    public static Periodo DePeriodo(string clave) => Periodos.FirstOrDefault(p => p.Clave == clave) ?? Periodos[0];

    /// <summary>Insignia del nivel de consumo frente a lo esperado (sin historial no hay insignia).</summary>
    public static string? ClaseNivel(string nivel) => nivel switch
    {
        NivelesConsumo.Alto => "estado-agotado",
        NivelesConsumo.Bajo => "estado-vencer",
        NivelesConsumo.Normal => "estado-normal",
        _ => null
    };

    /// <summary>Margen sobre la barra más alta para que quepa su valor encima.</summary>
    public const decimal MargenSuperior = 1.15m;
}

/// <summary>Cómo se lee la presentación en que vende un proveedor y la cantidad de un pedido.</summary>
public static class Presentaciones
{
    /// <summary>«bulto de 50 kg», o solo «kg» si vende en la misma unidad de medida.</summary>
    public static string Texto(string unidadCompra, decimal factor, string unidadMedida) =>
        unidadCompra == unidadMedida ? unidadMedida : $"{unidadCompra} de {Formatos.Numero(factor)} {unidadMedida}";

    /// <summary>«3 × bulto (150 kg)», o «150 kg» si se pidió en la unidad de medida (o antes de guardar la presentación).</summary>
    public static string Cantidad(PedidoDto pedido) =>
        pedido is { CantidadCompra: { } cantidadCompra, UnidadCompra: { } unidadCompra } && unidadCompra != pedido.UnidadMedida
            ? $"{Formatos.Numero(cantidadCompra)} × {unidadCompra} ({Formatos.Numero(pedido.Cantidad)} {pedido.UnidadMedida})"
            : $"{Formatos.Numero(pedido.Cantidad)} {pedido.UnidadMedida}";
}

/// <summary>Color de cada estado del inventario (tokens estado-* de app.css).</summary>
public static class EstadosInventarioVista
{
    public static string Clase(string estado) => estado switch
    {
        ReglasInventario.Agotado => "estado-agotado",
        ReglasInventario.PorAgotarse => "estado-agotarse",
        ReglasInventario.PorVencer => "estado-vencer",
        _ => string.Empty
    };
}
