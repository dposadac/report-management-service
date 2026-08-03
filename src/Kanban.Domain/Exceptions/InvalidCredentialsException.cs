namespace Kanban.Domain.Exceptions;

/// <summary>
/// Credenciales invalidas.
/// <para>
/// Se lanza IGUAL tanto si el correo no existe como si la contrasena es incorrecta, y con el mismo
/// mensaje: cualquier diferencia entre ambos casos permitiria enumerar cuentas (FR-006).
/// </para>
/// </summary>
public sealed class InvalidCredentialsException : Exception
{
    /// <summary>
    /// Mensaje unico devuelto al usuario final, en espanol (Principio IX).
    /// </summary>
    public const string GenericMessage = "Correo o contrasena incorrectos.";

    public InvalidCredentialsException()
        : base(GenericMessage)
    {
    }

    public InvalidCredentialsException(string message)
        : base(message)
    {
    }

    public InvalidCredentialsException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
