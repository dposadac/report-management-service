using Kanban.Application.Contracts;
using Kanban.Application.Features.Auth.Login;
using Kanban.Domain.Entities;
using Kanban.Domain.Exceptions;
using Kanban.Infrastructure.Auth;
using Kanban.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace Kanban.Application.Tests.Auth.Login;

public sealed class LoginHandlerTests
{
    private const string KnownEmail = "ana.torres@flowboard.test";
    private const string KnownPassword = "Flowboard2026!";

    [Fact]
    public async Task Given_ValidCredentials_When_LoggingIn_Then_ReturnsSessionToken()
    {
        // Arrange
        var hasher = CreateHasher();
        await using var dbContext = CreateDbContext();
        var usuario = SeedUsuario(dbContext, hasher);
        await dbContext.SaveChangesAsync();

        var expiresAt = DateTimeOffset.UtcNow.AddMinutes(60);
        var tokenGenerator = Substitute.For<ITokenGenerator>();
        tokenGenerator.Generate(Arg.Any<Usuario>()).Returns(new AccessToken("jwt-de-prueba", expiresAt));

        var handler = new LoginHandler(dbContext, hasher, tokenGenerator);

        // Act
        var response = await handler.Handle(new LoginCommand(KnownEmail, KnownPassword), default);

        // Assert
        Assert.Equal("jwt-de-prueba", response.AccessToken);
        Assert.Equal(expiresAt, response.ExpiresAt);
        Assert.Equal(usuario.Id, response.User.Id);
        Assert.Equal(KnownEmail, response.User.Email);
        Assert.Equal("Ana Torres", response.User.DisplayName);
    }

    [Fact]
    public async Task Given_EmailInAnyCasing_When_LoggingIn_Then_NormalizesAndAuthenticates()
    {
        // Arrange
        var hasher = CreateHasher();
        await using var dbContext = CreateDbContext();
        SeedUsuario(dbContext, hasher);
        await dbContext.SaveChangesAsync();

        var tokenGenerator = Substitute.For<ITokenGenerator>();
        tokenGenerator.Generate(Arg.Any<Usuario>())
            .Returns(new AccessToken("jwt-de-prueba", DateTimeOffset.UtcNow.AddMinutes(60)));

        var handler = new LoginHandler(dbContext, hasher, tokenGenerator);

        // Act
        var response = await handler.Handle(
            new LoginCommand("  ANA.Torres@Flowboard.TEST  ", KnownPassword),
            default);

        // Assert
        Assert.Equal(KnownEmail, response.User.Email);
    }

    [Theory]
    [InlineData("desconocido@flowboard.test", KnownPassword)]
    [InlineData(KnownEmail, "contrasena-incorrecta")]
    public async Task Given_UnknownEmailOrWrongPassword_When_LoggingIn_Then_ReturnsGenericInvalidCredentials(
        string email,
        string password)
    {
        // Arrange
        var hasher = CreateHasher();
        await using var dbContext = CreateDbContext();
        SeedUsuario(dbContext, hasher);
        await dbContext.SaveChangesAsync();

        var tokenGenerator = Substitute.For<ITokenGenerator>();
        var handler = new LoginHandler(dbContext, hasher, tokenGenerator);

        // Act
        var exception = await Record.ExceptionAsync(
            () => handler.Handle(new LoginCommand(email, password), default));

        // Assert
        // Ambas rutas producen EXACTAMENTE la misma excepcion y el mismo mensaje: si difirieran,
        // un atacante podria enumerar cuentas comparando respuestas (FR-006).
        var invalidCredentials = Assert.IsType<InvalidCredentialsException>(exception);
        Assert.Equal(InvalidCredentialsException.GenericMessage, invalidCredentials.Message);
        tokenGenerator.DidNotReceive().Generate(Arg.Any<Usuario>());
    }

    private static KanbanDbContext CreateDbContext()
    {
        // Base en memoria con nombre unico por prueba para aislarlas entre si.
        // Limitacion asumida y documentada en research.md R-08: el proveedor InMemory NO aplica
        // restricciones relacionales (UNIQUE, CHECK) ni valores por defecto del servidor. Sirve
        // para la logica del Handler; el mapeo real contra el esquema lo verifica el escenario B
        // del quickstart.
        var options = new DbContextOptionsBuilder<KanbanDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new KanbanDbContext(options);
    }

    private static BCryptPasswordHasher CreateHasher()
    {
        // Work factor 4 (el minimo de BCrypt) solo en pruebas: con el 12 de produccion cada
        // operacion costaria ~250 ms y la suite dejaria de ser instantanea. El algoritmo y el
        // pepper son los reales.
        return new BCryptPasswordHasher(Options.Create(new PasswordHashingOptions
        {
            Pepper = "pepper-de-prueba",
            WorkFactor = 4
        }));
    }

    private static Usuario SeedUsuario(KanbanDbContext dbContext, BCryptPasswordHasher hasher)
    {
        var usuario = new Usuario
        {
            Id = Guid.NewGuid(),
            Email = KnownEmail,
            PasswordHash = hasher.Hash(KnownPassword),
            DisplayName = "Ana Torres",
            CreatedAt = DateTimeOffset.UtcNow
        };

        dbContext.Usuarios.Add(usuario);
        return usuario;
    }
}
