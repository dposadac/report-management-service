namespace Kanban.Infrastructure.Auth;

/// <summary>
/// Configuracion del hashing de contrasenas, seccion <c>PasswordHashing</c>.
/// El pepper vive en variable de entorno y NUNCA se persiste en la base: quien robe el volcado no
/// tiene con que verificar contrasenas.
/// </summary>
public sealed class PasswordHashingOptions
{
    public const string SectionName = "PasswordHashing";

    public string Pepper { get; set; } = string.Empty;

    public int WorkFactor { get; set; } = 12;
}
