namespace Alimia.Api.Models;

public static class NivelesAcceso
{
    /// <summary>Dueño técnico del sistema: gestiona a todos y es el único que usa los comandos de emergencia.</summary>
    public const int Desarrollador = 100;
    public const int Total = 50;
    public const int Inventario = 30;
    public const int Consulta = 10;

    /// <summary>
    /// Desde este nivel (Administrador y Desarrollador) se supervisa: no se marca asistencia,
    /// no se tiene área de trabajo y no se aparece en el plano del turno.
    /// </summary>
    public const int Supervisor = Total;
}
