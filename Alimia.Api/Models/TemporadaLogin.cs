namespace Alimia.Api.Models;

/// <summary>Imagen del login para una época del año (Navidad, Halloween…). Se repite cada año entre sus fechas.</summary>
public class TemporadaLogin
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public int MesInicio { get; set; }
    public int DiaInicio { get; set; }
    public int MesFin { get; set; }
    public int DiaFin { get; set; }
    public bool Activa { get; set; } = true;
    public byte[] Imagen { get; set; } = [];
    public string TipoContenido { get; set; } = string.Empty;
    public DateTime FechaActualizacion { get; set; }
}
