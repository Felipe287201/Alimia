using System.Security.Cryptography;
using System.Text;
using Alimia.Api.Models;

namespace Alimia.Api.Seguridad;

/// <summary>Cifrado de contraseñas con BCrypt (SHA-384 previo, así no se corta a los 72 bytes).</summary>
public static class Claves
{
    public const int FactorTrabajo = 12;
    public const int LongitudMinima = 12;
    public const int LongitudMaxima = 128;

    private static readonly Lazy<string> HashFicticio = new(() => Cifrar(Convert.ToBase64String(RandomNumberGenerator.GetBytes(24))));

    public static string Cifrar(string clave) =>
        BCrypt.Net.BCrypt.EnhancedHashPassword(clave, BCrypt.Net.HashType.SHA384, FactorTrabajo);

    /// <summary>
    /// Verifica la clave. Si no hay hash válido igual hace el cálculo completo,
    /// para que el tiempo de respuesta no revele si el usuario existe.
    /// </summary>
    public static bool Verificar(string clave, string? hash)
    {
        var esHashValido = hash is not null && hash.StartsWith("$2", StringComparison.Ordinal);
        try
        {
            var correcta = BCrypt.Net.BCrypt.EnhancedVerify(clave, esHashValido ? hash : HashFicticio.Value, BCrypt.Net.HashType.SHA384);
            return correcta && esHashValido;
        }
        catch (BCrypt.Net.SaltParseException)
        {
            return false;
        }
    }

    public static void HacerTrabajoFicticio(string clave) => Verificar(clave, null);

    /// <summary>Errores de la política local (largo, tipos de caracteres, datos personales).</summary>
    public static List<string> ValidarPolitica(string clave, Usuario? usuario)
    {
        var errores = new List<string>();
        if (clave.Length < LongitudMinima) errores.Add($"Debe tener al menos {LongitudMinima} caracteres.");
        if (clave.Length > LongitudMaxima) errores.Add($"No puede tener más de {LongitudMaxima} caracteres.");
        if (!clave.Any(char.IsUpper)) errores.Add("Debe tener al menos una mayúscula.");
        if (!clave.Any(char.IsLower)) errores.Add("Debe tener al menos una minúscula.");
        if (!clave.Any(char.IsDigit)) errores.Add("Debe tener al menos un número.");
        if (clave.All(char.IsLetterOrDigit)) errores.Add("Debe tener al menos un símbolo (por ejemplo ! ? # $ % *).");

        if (usuario is not null)
        {
            var minuscula = clave.ToLowerInvariant();
            var datosPersonales = new[] { usuario.Cedula, usuario.Nombres, usuario.Apellidos }
                .SelectMany(d => d.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                .Where(d => d.Length >= 4);
            if (datosPersonales.Any(d => minuscula.Contains(d.ToLowerInvariant())))
                errores.Add("No puede contener tu cédula ni tu nombre.");
        }
        return errores;
    }

    /// <summary>Clave temporal aleatoria que cumple la política.</summary>
    public static string GenerarTemporal()
    {
        const string mayusculas = "ABCDEFGHJKLMNPQRSTUVWXYZ";
        const string minusculas = "abcdefghijkmnpqrstuvwxyz";
        const string numeros = "23456789";
        const string simbolos = "!#$%*?@";
        const string todos = mayusculas + minusculas + numeros + simbolos;

        var caracteres = new List<char>
        {
            mayusculas[RandomNumberGenerator.GetInt32(mayusculas.Length)],
            minusculas[RandomNumberGenerator.GetInt32(minusculas.Length)],
            numeros[RandomNumberGenerator.GetInt32(numeros.Length)],
            simbolos[RandomNumberGenerator.GetInt32(simbolos.Length)]
        };
        while (caracteres.Count < 16) caracteres.Add(todos[RandomNumberGenerator.GetInt32(todos.Length)]);

        var mezcla = caracteres.ToArray();
        RandomNumberGenerator.Shuffle(mezcla.AsSpan());
        return new string(mezcla);
    }
}
