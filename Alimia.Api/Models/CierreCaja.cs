namespace Alimia.Api.Models;

/// <summary>
/// Cierre de la caja del Punto de venta (al terminar el día o cuando alguien entrega la caja): lo que vendió el sistema
/// desde el cierre anterior de ese día, por forma de pago, y la base con que empezó. Lo vendido nadie lo escribe; no
/// mueve plata en Caja.
/// </summary>
public class CierreCaja : IDeEmpresa
{
    public int EmpresaId { get; set; }
    public int Id { get; set; }
    public DateTime Desde { get; set; }
    public DateTime FechaCierre { get; set; }
    public int CantidadVentas { get; set; }
    public decimal Base { get; set; }
    public decimal Efectivo { get; set; }
    public decimal Transferencias { get; set; }
    public decimal Tarjetas { get; set; }
    /// <summary>El usuario de la sesión con que se cerró.</summary>
    public int UsuarioRegistroId { get; set; }
    /// <summary>Quién tenía la caja (se escoge al guardar la base). Null en los cierres de antes de pedirlo.</summary>
    public int? UsuarioCajaId { get; set; }

    public Usuario? Registro { get; set; }
    public Usuario? Encargado { get; set; }
}
