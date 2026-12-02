namespace Alimia.Api.Excepciones;

/// <summary>
/// Error que se le explica a la persona tal cual (su mensaje es para ella). La API lo convierte en respuesta con
/// ManejadorExcepcionesGlobal; los formularios MVC lo muestran en la misma vista.
/// </summary>
public abstract class ExcepcionNegocio : Exception
{
    protected ExcepcionNegocio(string mensaje) : base(mensaje) { }
}

public class RecursoNoEncontradoException : ExcepcionNegocio
{
    public RecursoNoEncontradoException(string recurso, object id)
        : base($"{recurso} con Id {id} no existe.") { }
}

public class ConflictoException : ExcepcionNegocio
{
    public ConflictoException(string mensaje) : base(mensaje) { }
}

public class ReglaNegocioException : ExcepcionNegocio
{
    public ReglaNegocioException(string mensaje) : base(mensaje) { }
}

public class CredencialesInvalidasException : ExcepcionNegocio
{
    public CredencialesInvalidasException()
        : base("Cédula (o código del local) o contraseña incorrectos.") { }
}

public class DemasiadosIntentosException : ExcepcionNegocio
{
    public DemasiadosIntentosException()
        : base("Demasiados intentos desde tu red. Espera unos minutos e intenta de nuevo.") { }
}

public class IngresoVencidoException : ExcepcionNegocio
{
    public IngresoVencidoException(string mensaje = "Tu verificación venció. Vuelve a escribir tu contraseña.")
        : base(mensaje) { }
}

public class AccesoDenegadoException : ExcepcionNegocio
{
    public AccesoDenegadoException(string mensaje) : base(mensaje) { }
}
