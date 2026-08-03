using System.Security.Cryptography;
using System.Text;
using Kanban.Application.Contracts;
using Microsoft.Extensions.Options;

namespace Kanban.Infrastructure.Auth;

/// <summary>
/// Hashing de contrasenas segun FR-021: BCrypt (work factor 12) sobre
/// <c>HMAC-SHA256(password, pepper)</c>.
/// <para>
/// El pre-hash con HMAC cumple dos funciones: incorpora el pepper (que BCrypt no soporta de forma
/// nativa) y normaliza la entrada a 32 bytes, sorteando el limite de 72 bytes de BCrypt que
/// truncaria silenciosamente las contrasenas largas.
/// </para>
/// <para>
/// El salt por usuario lo genera y almacena el propio BCrypt dentro del hash resultante.
/// </para>
/// </summary>
public sealed class BCryptPasswordHasher : IPasswordHasher
{
    private readonly PasswordHashingOptions _options;

    public BCryptPasswordHasher(IOptions<PasswordHashingOptions> options)
    {
        _options = options.Value;

        if (string.IsNullOrWhiteSpace(_options.Pepper))
        {
            throw new InvalidOperationException(
                "El pepper de hashing no esta configurado. Defina PasswordHashing:Pepper " +
                "(variable de entorno PASSWORD_PEPPER) antes de arrancar la Api.");
        }
    }

    public string Hash(string password)
    {
        ArgumentNullException.ThrowIfNull(password);

        return BCrypt.Net.BCrypt.HashPassword(ApplyPepper(password), _options.WorkFactor);
    }

    public bool Verify(string password, string passwordHash)
    {
        if (string.IsNullOrEmpty(password) || string.IsNullOrEmpty(passwordHash))
        {
            return false;
        }

        try
        {
            return BCrypt.Net.BCrypt.Verify(ApplyPepper(password), passwordHash);
        }
        catch (BCrypt.Net.SaltParseException)
        {
            // Un hash almacenado con formato invalido no puede autenticar a nadie, pero tampoco
            // debe tumbar la peticion: se trata como credencial incorrecta.
            return false;
        }
    }

    private string ApplyPepper(string password)
    {
        var key = Encoding.UTF8.GetBytes(_options.Pepper);
        using var hmac = new HMACSHA256(key);
        var digest = hmac.ComputeHash(Encoding.UTF8.GetBytes(password));
        return Convert.ToBase64String(digest);
    }
}
