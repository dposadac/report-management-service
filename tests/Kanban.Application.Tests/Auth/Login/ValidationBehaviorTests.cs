using FluentValidation;
using Kanban.Application.Behaviors;
using Kanban.Application.Features.Auth.Login;
using MediatR;

namespace Kanban.Application.Tests.Auth.Login;

public sealed class ValidationBehaviorTests
{
    [Theory]
    [InlineData("", "Flowboard2026!")]
    [InlineData("no-es-un-correo", "Flowboard2026!")]
    [InlineData("ana.torres@flowboard.test", "")]
    public async Task Given_InvalidLoginCommand_When_SendingThroughPipeline_Then_ValidationBehaviorShortCircuitsBeforeHandler(
        string email,
        string password)
    {
        // Arrange
        var handlerWasInvoked = false;
        var behavior = new ValidationBehavior<LoginCommand, LoginResponse>(new[] { new LoginValidator() });

        Task<LoginResponse> Next()
        {
            handlerWasInvoked = true;
            throw new InvalidOperationException("El Handler no deberia ejecutarse con datos invalidos.");
        }

        // Act
        var exception = await Record.ExceptionAsync(
            () => behavior.Handle(new LoginCommand(email, password), Next, default));

        // Assert
        Assert.IsType<ValidationException>(exception);
        Assert.False(handlerWasInvoked);
    }

    [Fact]
    public async Task Given_ValidationFailure_When_Intercepted_Then_MessageIsWrittenInSpanish()
    {
        // Arrange
        var behavior = new ValidationBehavior<LoginCommand, LoginResponse>(new[] { new LoginValidator() });

        // Act
        var exception = await Record.ExceptionAsync(
            () => behavior.Handle(
                new LoginCommand(string.Empty, string.Empty),
                () => throw new InvalidOperationException("no debe llegar aqui"),
                default));

        // Assert
        var validationException = Assert.IsType<ValidationException>(exception);
        Assert.Contains(validationException.Errors, error => error.ErrorMessage == "El correo es obligatorio.");
        Assert.Contains(validationException.Errors, error => error.ErrorMessage == "La contrasena es obligatoria.");
    }

    [Fact]
    public async Task Given_ValidLoginCommand_When_SendingThroughPipeline_Then_HandlerIsReached()
    {
        // Arrange
        var handlerWasInvoked = false;
        var behavior = new ValidationBehavior<LoginCommand, LoginResponse>(new[] { new LoginValidator() });
        var expected = new LoginResponse(
            "jwt-de-prueba",
            DateTimeOffset.UtcNow,
            new AuthenticatedUser(Guid.NewGuid(), "ana.torres@flowboard.test", "Ana Torres"));

        Task<LoginResponse> Next()
        {
            handlerWasInvoked = true;
            return Task.FromResult(expected);
        }

        // Act
        var response = await behavior.Handle(
            new LoginCommand("ana.torres@flowboard.test", "Flowboard2026!"),
            Next,
            default);

        // Assert
        Assert.True(handlerWasInvoked);
        Assert.Same(expected, response);
    }
}
