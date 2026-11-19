using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;

namespace Alimia.Api.Seguridad;

public record CredencialRegistrada(byte[] CredencialId, byte[] ClavePublicaCose, long Contador);

/// <summary>
/// Verificación propia de passkeys (WebAuthn nivel 2), sin dependencias externas:
/// dominio (rpId), reto, origen, presencia y verificación del usuario, y firma ES256 / RS256.
/// No valida la marca del autenticador (se pide attestation "none").
/// </summary>
public static class WebAuthn
{
    public const long AlgoritmoEs256 = -7;
    public const long AlgoritmoRs256 = -257;

    private const byte BanderaPresencia = 0x01;
    private const byte BanderaVerificacion = 0x04;
    private const byte BanderaDatosCredencial = 0x40;

    public static CredencialRegistrada VerificarRegistro(byte[] clientDataJson, byte[] attestationObject, byte[] retoEsperado, string rpId)
    {
        ValidarClientData(clientDataJson, "webauthn.create", retoEsperado, rpId);

        if (new LectorCbor(attestationObject).Leer() is not Dictionary<object, object?> atestacion
            || atestacion.GetValueOrDefault("authData") is not byte[] authData)
            throw new ErrorWebAuthn("La respuesta del dispositivo no tiene el formato esperado.");

        var contador = ValidarAuthData(authData, rpId);
        if ((authData[32] & BanderaDatosCredencial) == 0)
            throw new ErrorWebAuthn("El dispositivo no envió la credencial.");

        const int inicioCredencial = 37 + 16;   // rpIdHash(32) + banderas(1) + contador(4) + aaguid(16)
        if (authData.Length < inicioCredencial + 2) throw new ErrorWebAuthn("Datos del autenticador incompletos.");
        var largoId = BinaryPrimitives.ReadUInt16BigEndian(authData.AsSpan(inicioCredencial, 2));
        var inicioId = inicioCredencial + 2;
        if (largoId is 0 or > 1023 || authData.Length < inicioId + largoId) throw new ErrorWebAuthn("Identificador de credencial inválido.");
        var credencialId = authData.AsSpan(inicioId, largoId).ToArray();

        var lectorClave = new LectorCbor(authData, inicioId + largoId);
        lectorClave.Leer();
        var claveCose = authData.AsSpan(inicioId + largoId, lectorClave.Posicion - inicioId - largoId).ToArray();

        // Comprueba que la clave sea de un algoritmo soportado y que se pueda cargar.
        using (CargarClave(claveCose)) { }

        return new CredencialRegistrada(credencialId, claveCose, contador);
    }

    /// <returns>El nuevo contador de firmas del dispositivo.</returns>
    public static long VerificarAutenticacion(byte[] clientDataJson, byte[] authenticatorData, byte[] firma,
        byte[] retoEsperado, string rpId, byte[] claveCose, long contadorGuardado)
    {
        ValidarClientData(clientDataJson, "webauthn.get", retoEsperado, rpId);
        var contador = ValidarAuthData(authenticatorData, rpId);

        var datosFirmados = authenticatorData.Concat(SHA256.HashData(clientDataJson)).ToArray();
        using var clave = CargarClave(claveCose);
        if (!clave.Verificar(datosFirmados, firma)) throw new ErrorWebAuthn("La firma del dispositivo no es válida.");

        // Un contador que no avanza indica una posible copia de la credencial.
        if ((contador != 0 || contadorGuardado != 0) && contador <= contadorGuardado)
            throw new ErrorWebAuthn("El contador del dispositivo no avanzó; la passkey podría estar clonada.");

        return contador;
    }

    public static bool OrigenPermitido(string origen, string rpId)
    {
        if (!Uri.TryCreate(origen, UriKind.Absolute, out var uri)) return false;
        var host = uri.Host.ToLowerInvariant();
        var dominio = rpId.ToLowerInvariant();
        var hostCoincide = host == dominio || host.EndsWith("." + dominio, StringComparison.Ordinal);
        var esquemaSeguro = uri.Scheme == Uri.UriSchemeHttps || (uri.Scheme == Uri.UriSchemeHttp && host == "localhost");
        return hostCoincide && esquemaSeguro;
    }

    private static void ValidarClientData(byte[] clientDataJson, string tipoEsperado, byte[] retoEsperado, string rpId)
    {
        JsonElement datos;
        try { datos = JsonDocument.Parse(clientDataJson).RootElement; }
        catch (JsonException) { throw new ErrorWebAuthn("Respuesta del navegador inválida."); }

        if (Texto(datos, "type") != tipoEsperado) throw new ErrorWebAuthn("Tipo de operación inesperado.");

        byte[] reto;
        try { reto = WebEncoders.Base64UrlDecode(Texto(datos, "challenge") ?? ""); }
        catch (FormatException) { throw new ErrorWebAuthn("Reto inválido."); }
        if (!CryptographicOperations.FixedTimeEquals(reto, retoEsperado)) throw new ErrorWebAuthn("El reto no coincide o ya se usó.");

        if (!OrigenPermitido(Texto(datos, "origin") ?? "", rpId)) throw new ErrorWebAuthn("El origen no corresponde al dominio de Alimia.");
        if (datos.TryGetProperty("crossOrigin", out var cruzado) && cruzado.ValueKind == JsonValueKind.True)
            throw new ErrorWebAuthn("No se permiten passkeys desde otro sitio.");
    }

    private static long ValidarAuthData(byte[] authData, string rpId)
    {
        if (authData.Length < 37) throw new ErrorWebAuthn("Datos del autenticador incompletos.");

        var hashDominio = SHA256.HashData(Encoding.UTF8.GetBytes(rpId));
        if (!CryptographicOperations.FixedTimeEquals(authData.AsSpan(0, 32), hashDominio))
            throw new ErrorWebAuthn("La passkey no pertenece a este dominio.");

        var banderas = authData[32];
        if ((banderas & BanderaPresencia) == 0) throw new ErrorWebAuthn("No se confirmó la presencia del usuario.");
        if ((banderas & BanderaVerificacion) == 0) throw new ErrorWebAuthn("El dispositivo no verificó al usuario (huella, rostro o PIN).");

        return BinaryPrimitives.ReadUInt32BigEndian(authData.AsSpan(33, 4));
    }

    private static string? Texto(JsonElement elemento, string propiedad) =>
        elemento.TryGetProperty(propiedad, out var valor) && valor.ValueKind == JsonValueKind.String ? valor.GetString() : null;

    private static ClaveVerificacion CargarClave(byte[] claveCose)
    {
        if (new LectorCbor(claveCose).Leer() is not Dictionary<object, object?> cose)
            throw new ErrorWebAuthn("Clave pública inválida.");

        long Numero(long clave) => cose.GetValueOrDefault(clave) is long n ? n : 0;
        byte[] Bytes(long clave) => cose.GetValueOrDefault(clave) as byte[] ?? throw new ErrorWebAuthn("Clave pública incompleta.");

        var tipo = Numero(1);
        var algoritmo = Numero(3);

        if (tipo == 2 && algoritmo == AlgoritmoEs256 && Numero(-1) == 1)
        {
            var x = Bytes(-2);
            var y = Bytes(-3);
            if (x.Length != 32 || y.Length != 32) throw new ErrorWebAuthn("Clave ES256 inválida.");
            var ecdsa = ECDsa.Create(new ECParameters { Curve = ECCurve.NamedCurves.nistP256, Q = new ECPoint { X = x, Y = y } });
            return new ClaveVerificacion((datos, firma) =>
                ecdsa.VerifyData(datos, firma, HashAlgorithmName.SHA256, DSASignatureFormat.Rfc3279DerSequence), ecdsa);
        }

        if (tipo == 3 && algoritmo == AlgoritmoRs256)
        {
            var rsa = RSA.Create(new RSAParameters { Modulus = Bytes(-1), Exponent = Bytes(-2) });
            if (rsa.KeySize < 2048) { rsa.Dispose(); throw new ErrorWebAuthn("Clave RS256 demasiado corta."); }
            return new ClaveVerificacion((datos, firma) =>
                rsa.VerifyData(datos, firma, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1), rsa);
        }

        throw new ErrorWebAuthn("Algoritmo de la passkey no soportado (solo ES256 y RS256).");
    }

    private sealed class ClaveVerificacion : IDisposable
    {
        private readonly Func<byte[], byte[], bool> _verificar;
        private readonly IDisposable _clave;

        public ClaveVerificacion(Func<byte[], byte[], bool> verificar, IDisposable clave)
        {
            _verificar = verificar;
            _clave = clave;
        }

        public bool Verificar(byte[] datos, byte[] firma)
        {
            try { return _verificar(datos, firma); }
            catch (CryptographicException) { return false; }
        }

        public void Dispose() => _clave.Dispose();
    }
}

public class ErrorWebAuthn : Exception
{
    public ErrorWebAuthn(string mensaje) : base(mensaje) { }
}
