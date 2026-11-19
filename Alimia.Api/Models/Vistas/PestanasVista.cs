namespace Alimia.Api.Models.Vistas;

/// <summary>Una pestaña de la página (data-pestana) que muestra su sección (data-seccion); la maneja iniciarPestanas().</summary>
/// <param name="ContadorId">Si se indica, la pestaña lleva una insignia con ese id que el JS actualiza.</param>
public record Pestana(string Clave, string Texto, string? ContadorId = null, int Contador = 0);

/// <param name="Nombre">Para lectores de pantalla («Secciones de …»).</param>
/// <param name="Margen">Espacio bajo las pestañas (menor si debajo va una barra de herramientas).</param>
public record PestanasVista(string Nombre, IReadOnlyList<Pestana> Pestanas, string Margen = "mb-3");
