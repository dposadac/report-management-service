namespace Kanban.Application.Features.Auth.Login;

/// <summary>
/// Resultado de una autenticacion correcta.
/// Es el UNICO objeto que el slice expone: PROHIBIDO devolver la entidad de dominio
/// <c>Usuario</c> desde un Controller (FR-018).
/// </summary>
/// <param name="AccessToken">JWT firmado con HS256.</param>
/// <param name="ExpiresAt">Instante de expiracion del token, en UTC.</param>
/// <param name="User">Datos publicos del usuario autenticado.</param>
public sealed record LoginResponse(
    string AccessToken,
    DateTimeOffset ExpiresAt,
    AuthenticatedUser User);
