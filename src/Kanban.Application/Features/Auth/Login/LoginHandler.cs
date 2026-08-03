using Kanban.Application.Contracts;
using Kanban.Domain.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Kanban.Application.Features.Auth.Login;

/// <summary>
/// Resuelve la autenticacion: busca el usuario por correo, verifica el hash y emite el token.
/// <para>
/// El formato del correo y la presencia de la contrasena ya los garantizo
/// <see cref="LoginValidator"/> en el pipeline (Principio III), asi que aqui no se revalidan.
/// </para>
/// </summary>
public sealed class LoginHandler : IRequestHandler<LoginCommand, LoginResponse>
{
    private readonly IKanbanDbContext _dbContext;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenGenerator _tokenGenerator;

    /// <summary>
    /// Crea el Handler con sus dependencias.
    /// </summary>
    /// <param name="dbContext">Acceso a datos compartido.</param>
    /// <param name="passwordHasher">Servicio de verificacion de contrasenas.</param>
    /// <param name="tokenGenerator">Emisor del token de sesion.</param>
    public LoginHandler(
        IKanbanDbContext dbContext,
        IPasswordHasher passwordHasher,
        ITokenGenerator tokenGenerator)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
        _tokenGenerator = tokenGenerator;
    }

    /// <summary>
    /// Autentica al usuario y devuelve su token de sesion.
    /// </summary>
    /// <param name="request">Correo y contrasena.</param>
    /// <param name="cancellationToken">Token de cancelacion.</param>
    /// <returns>Token emitido y datos publicos del usuario.</returns>
    /// <exception cref="InvalidCredentialsException">
    /// Si el correo no existe o la contrasena no coincide. Ambos casos son indistinguibles.
    /// </exception>
    public async Task<LoginResponse> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var email = request.Email.Trim().ToLowerInvariant();

        var usuario = await _dbContext.Usuarios
            .AsNoTracking()
            .FirstOrDefaultAsync(candidato => candidato.Email == email, cancellationToken)
            .ConfigureAwait(false);

        // Usuario inexistente y contrasena incorrecta producen la MISMA excepcion con el MISMO
        // mensaje: cualquier diferencia observable permitiria enumerar cuentas (FR-006).
        if (usuario is null || !_passwordHasher.Verify(request.Password, usuario.PasswordHash))
        {
            throw new InvalidCredentialsException();
        }

        var token = _tokenGenerator.Generate(usuario);

        return new LoginResponse(
            token.Value,
            token.ExpiresAt,
            new AuthenticatedUser(usuario.Id, usuario.Email, usuario.DisplayName));
    }
}
