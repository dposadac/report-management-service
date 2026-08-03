namespace Kanban.Infrastructure.Auth;

/// <summary>
/// Configuracion del token de sesion, seccion <c>Jwt</c>.
/// </summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    /// <summary>
    /// Longitud minima exigida a la clave de firma. Por debajo de 32 bytes HS256 pierde margen de
    /// seguridad, asi que la Api rechaza arrancar (research.md R-02).
    /// </summary>
    public const int MinimumSecretBytes = 32;

    public string Secret { get; set; } = string.Empty;

    public string Issuer { get; set; } = "flowboard";

    public string Audience { get; set; } = "flowboard-clients";

    public int LifetimeMinutes { get; set; } = 60;
}
