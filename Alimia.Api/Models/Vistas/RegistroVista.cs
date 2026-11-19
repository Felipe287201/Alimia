
namespace Alimia.Api.Models.Vistas;

/// <summary>Página de Registro: el formulario de entrada, salida o conteo y los pedidos por recibir.</summary>
public class RegistroVista
{
    public const string Entrada = "entrada";
    public const string Salida = "salida";
    public const string Conteo = "conteo";

    public string Tipo { get; init; } = Entrada;
    public bool EsEntrada => Tipo == Entrada;
    public RegistrarEntradaDto Datos { get; init; } = new() { Motivo = MotivoMovimiento.Compra };
    /// <summary>Lo contado (solo en Conteo), si el servidor devuelve el formulario con errores.</summary>
    public decimal? CantidadContada { get; init; }
    /// <summary>Insumo elegido en el buscador (se conserva si el servidor devuelve el formulario con errores).</summary>
    public InsumoElegidoVista Insumo { get; init; } = new();
    public required PaginaResultado<PedidoDto> Pedidos { get; init; }
    /// <summary>Si ve el motivo «Compra» (el servidor también lo exige al registrar).</summary>
    public required bool PuedeComprar { get; init; }

    /// <summary>Motivos de entrada que esta persona puede elegir.</summary>
    public IEnumerable<MotivoMovimiento> MotivosEntrada =>
        ReglasInventario.MotivosEntrada.Where(m => m != MotivoMovimiento.Compra || PuedeComprar);

    public static string Normalizar(string? tipo) => tipo is Salida or Conteo ? tipo : Entrada;
}

/// <summary>Lo que el buscador sabe del insumo elegido; viaja en campos ocultos para no volver a buscarlo.</summary>
public class InsumoElegidoVista
{
    public string? Nombre { get; set; }
    public string? Unidad { get; set; }
}

/// <summary>Opciones de «Proveedor» en una compra: los que surten el insumo y el que ya estaba elegido.</summary>
public record ProveedoresCompraVista(IReadOnlyList<ProveedorDeProductoDto> Proveedores, int? Elegido);

/// <summary>Cómo se le muestra a la persona cada motivo de entrada o salida.</summary>
public static class MotivosMovimientoVista
{
    public static string Nombre(MotivoMovimiento motivo) => motivo switch
    {
        MotivoMovimiento.Compra => "Compra",
        MotivoMovimiento.Devolucion => "Devolución (vuelve sin usar)",
        MotivoMovimiento.Uso => "Se usó",
        MotivoMovimiento.Produccion => "Producción",
        MotivoMovimiento.Perdida => "Se dañó o se perdió",
        MotivoMovimiento.Vencido => "Se venció",
        MotivoMovimiento.Inicial => "Existencia inicial",
        MotivoMovimiento.Venta => "Se vendió",
        MotivoMovimiento.Anulacion => "Venta anulada",
        _ => "Ajuste por conteo"
    };
}
