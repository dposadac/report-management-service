using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Kanban.Application.Features.Auth.Login;

/// <summary>
/// Autenticacion de usuarios de Flowboard.
/// </summary>
/// <remarks>
/// Vive en su slice dentro de <c>Kanban.Application/Features</c>, no en <c>Kanban.Api</c>
/// (Principio I). Para que el enrutador lo descubra, <c>Program.cs</c> registra este ensamblado
/// como Application Part.
/// </remarks>
[ApiController]
[Route("api/auth")]
public sealed class LoginController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>
    /// Inicializa una nueva instancia de la clase <see cref="LoginController"/>.
    /// </summary>
    /// <param name="mediator">Mediador que despacha el Command al Handler.</param>
    public LoginController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Autentica a un usuario y emite un token de sesion.
    /// </summary>
    /// <remarks>
    /// Por seguridad, un correo inexistente y una contrasena incorrecta producen exactamente la
    /// misma respuesta 401, de modo que no es posible averiguar que cuentas existen.
    /// </remarks>
    /// <param name="command">Correo y contrasena del usuario.</param>
    /// <param name="cancellationToken">Token de cancelacion de la peticion.</param>
    /// <returns>El token de sesion y los datos publicos del usuario.</returns>
    /// <response code="200">Credenciales validas: devuelve el token y el usuario.</response>
    /// <response code="400">El cuerpo no supero la validacion del pipeline.</response>
    /// <response code="401">Credenciales invalidas.</response>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<LoginResponse>> Login(
        [FromBody] LoginCommand command,
        CancellationToken cancellationToken)
    {
        var response = await _mediator.Send(command, cancellationToken).ConfigureAwait(false);

        return Ok(response);
    }
}
