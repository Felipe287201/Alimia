using Alimia.Api.Excepciones;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Alimia.Api.Data;

/// <summary>
/// Dos cajas pueden mover la misma prenda a la vez: la segunda no se guarda (AlimiaDbContext lo detecta) y aquí se vuelve
/// a hacer con las existencias ya al día. Así ninguna salida se pierde ni se vende dos veces la última unidad.
/// </summary>
public static class Existencias
{
    private const int IntentosMaximos = 5;

    /// <summary>Error de SQL Server cuando dos peticiones se bloquean entre sí: deshace una.</summary>
    private const int BloqueoMutuo = 1205;

    /// <param name="accion">Lee, cambia y guarda todo de una vez (se repite completa: no puede dejar nada a medias).</param>
    public static async Task<T> ReintentarAsync<T>(AlimiaDbContext contexto, Func<Task<T>> accion)
    {
        for (var intento = 1; ; intento++)
        {
            try
            {
                return await accion();
            }
            catch (Exception error) when (error is ExistenciasCambiaronException || error.GetBaseException() is SqlException { Number: BloqueoMutuo })
            {
                if (intento == IntentosMaximos) throw new ExistenciasCambiaronException();
                contexto.ChangeTracker.Clear();
            }
        }
    }
}
