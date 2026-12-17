namespace Alimia.Api.Models;

/// <summary>
/// Base de la caja del Punto de venta: el efectivo con que se abre. Vale para la caja abierta (desde el último cierre de
/// ese día o el comienzo del día); al cerrar queda guardada en el cierre, con quien tiene la caja. No mueve plata en Caja.
/// </summary>
public class BaseCaja : IDeEmpresa
{
    public int EmpresaId { get; set; }
    public int Id { get; set; }
    public DateTime FechaRegistro { get; set; }
    public decimal Valor { get; set; }
    public int UsuarioRegistroId { get; set; }
    /// <summary>Quién tiene la caja (el equipo es de todos: no se toma de la sesión). Null en las bases de antes de pedirlo.</summary>
    public int? UsuarioCajaId { get; set; }
}
