using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Kanban.Application.Contracts;
using Kanban.Domain.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Kanban.Infrastructure.Auth;

/// <summary>
/// Emite el JWT de sesion firmado con HS256 y vigencia configurable (60 minutos por defecto).
/// Falla al construirse si el secreto es demasiado corto, de modo que la Api aborta el arranque en
/// vez de emitir tokens con una clave debil (research.md R-02).
/// </summary>
public sealed class JwtTokenGenerator : ITokenGenerator
{
    private readonly JwtOptions _options;

    public JwtTokenGenerator(IOptions<JwtOptions> options)
    {
        _options = options.Value;

        var secretBytes = Encoding.UTF8.GetByteCount(_options.Secret ?? string.Empty);

        if (secretBytes < JwtOptions.MinimumSecretBytes)
        {
            throw new InvalidOperationException(
                $"El secreto JWT mide {secretBytes} bytes y se exigen al menos " +
                $"{JwtOptions.MinimumSecretBytes}. Defina Jwt:Secret (variable de entorno JWT_SECRET) " +
                "con un valor suficientemente largo.");
        }
    }

    public AccessToken Generate(Usuario usuario)
    {
        ArgumentNullException.ThrowIfNull(usuario);

        var issuedAt = DateTimeOffset.UtcNow;
        var expiresAt = issuedAt.AddMinutes(_options.LifetimeMinutes);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, usuario.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, usuario.Email),
            new Claim(JwtRegisteredClaimNames.Name, usuario.DisplayName),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.Secret));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: issuedAt.UtcDateTime,
            expires: expiresAt.UtcDateTime,
            signingCredentials: credentials);

        var value = new JwtSecurityTokenHandler().WriteToken(token);

        return new AccessToken(value, expiresAt);
    }
}
