namespace Kanban.Application.Features.Auth.Login;

/// <summary>
/// Proyeccion publica del usuario autenticado.
/// NUNCA incluye <c>hash_contrasena</c> ni ningun otro material de credencial.
/// </summary>
/// <param name="Id">Identificador del usuario.</param>
/// <param name="Email">Correo del usuario, en minusculas.</param>
/// <param name="DisplayName">Nombre visible del usuario.</param>
public sealed record AuthenticatedUser(Guid Id, string Email, string DisplayName);
