using FluentValidation;

namespace Kanban.Application.Features.Auth.Login;

/// <summary>
/// Valida el <see cref="LoginCommand"/> ANTES de que el Handler se ejecute.
/// Los mensajes van en espanol porque los lee el usuario final (Principio III y IX); los nombres de
/// propiedad y las reglas siguen en ingles.
/// <para>
/// Deliberadamente NO comprueba si el usuario existe: eso ocurre en el Handler y produce siempre la
/// misma respuesta generica, para no permitir enumeracion de cuentas.
/// </para>
/// </summary>
public sealed class LoginValidator : AbstractValidator<LoginCommand>
{
    /// <summary>
    /// Declara las reglas de validacion del <see cref="LoginCommand"/>.
    /// </summary>
    public LoginValidator()
    {
        RuleFor(command => command.Email)
            .NotEmpty().WithMessage("El correo es obligatorio.")
            .EmailAddress().WithMessage("El correo no tiene un formato valido.");

        RuleFor(command => command.Password)
            .NotEmpty().WithMessage("La contrasena es obligatoria.");
    }
}
