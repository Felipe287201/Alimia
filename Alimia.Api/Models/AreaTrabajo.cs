namespace Alimia.Api.Models;

/// <summary>Escenas del plano de Asistencia (CK_AreasTrabajo_Escena y clases .escena-* de app.css).</summary>
public static class EscenasArea
{
    public const string Generica = "generica";
    public const string Mostrador = "mostrador";
    public const string Cocina = "cocina";
    public const string Mesas = "mesas";
    public const string MesaTrabajo = "mesa-trabajo";
    public const string Asador = "asador";
    public const string Banda = "banda";
    public const string Estantes = "estantes";

    /// <summary>Cada escena con el nombre que ve quien la elige, en el orden en que se ofrecen.</summary>
    public static readonly IReadOnlyList<(string Clave, string Nombre)> Todas =
    [
        (Generica, "Genérica"), (Mostrador, "Mostrador o caja"), (Cocina, "Cocina"), (Mesas, "Mesas (salón)"),
        (MesaTrabajo, "Mesa de trabajo"), (Asador, "Asador"), (Banda, "Banda de empaque"), (Estantes, "Estantes (bodega)")
    ];

    public static bool Existe(string escena) => Todas.Any(e => e.Clave == escena);

    public static string Nombre(string escena) => Todas.FirstOrDefault(e => e.Clave == escena).Nombre ?? escena;
}

/// <summary>Dónde trabaja una persona (Salón, Cocina, Caja…). El plano de Asistencia la ubica ahí.</summary>
public class AreaTrabajo : IDeEmpresa
{
    public int EmpresaId { get; set; }
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public int? SedeId { get; set; }
    /// <summary>Cómo se dibuja el puesto en el plano: valores de <see cref="EscenasArea"/>.</summary>
    public string Escena { get; set; } = EscenasArea.Generica;
    public bool Activo { get; set; } = true;

    public Sede? Sede { get; set; }
}
