namespace Kanban.Domain.Entities;

/// <summary>
/// Persona que puede autenticarse en Flowboard.
/// Se corresponde con la tabla <c>usuarios</c> creada por <c>db/scripts/0001_create_usuarios.sql</c>.
/// Las propiedades van en ingles (Principio IX) y las columnas en espanol (FR-022): la
/// correspondencia se declara a mano en <c>UsuarioConfiguration</c>.
/// </summary>
public sealed class Usuario
{
    public Guid Id { get; set; }

    /// <summary>
    /// Correo con el que el usuario se autentica. Siempre en minusculas: la base lo garantiza con
    /// un CHECK y el Handler normaliza antes de consultar.
    /// </summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Hash BCrypt del pepper-HMAC de la contrasena. NUNCA sale del backend.
    /// </summary>
    public string PasswordHash { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }
}
