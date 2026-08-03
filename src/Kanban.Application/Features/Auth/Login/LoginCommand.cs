using MediatR;

namespace Kanban.Application.Features.Auth.Login;

/// <summary>
/// Solicitud de autenticacion de un usuario.
/// </summary>
/// <param name="Email">Correo del usuario. Se normaliza a minusculas antes de buscarlo.</param>
/// <param name="Password">Contrasena en claro. Nunca se registra en logs.</param>
public sealed record LoginCommand(string Email, string Password) : IRequest<LoginResponse>;
