using System.Reflection;
using Kanban.Infrastructure.Realtime;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace Kanban.Application.Tests.Realtime;

/// <summary>
/// Pruebas del contrato del Hub.
/// <para>
/// LIMITACION ASUMIDA: verificar que una conexion SIN token es rechazada exige levantar el host
/// real, y para eso el proyecto de pruebas tendria que referenciar Kanban.Api, cosa que la
/// constitucion y research.md R-12 no permiten. Aqui se verifica el CONTRATO que el framework
/// aplica en tiempo de ejecucion (la exigencia de autorizacion) y el aislamiento por grupo. El
/// rechazo efectivo de la conexion se verifica en ejecucion, en el escenario D de quickstart.md.
/// </para>
/// </summary>
public sealed class BoardHubTests
{
    [Fact]
    public void Given_BoardHub_When_InspectingItsContract_Then_RequiresAuthenticatedConnection()
    {
        // Arrange
        var hubType = typeof(BoardHub);

        // Act
        var authorize = hubType.GetCustomAttribute<AuthorizeAttribute>();

        // Assert
        // Con [Authorize] en el Hub, SignalR rechaza el handshake de toda conexion sin identidad
        // valida: la autenticacion ocurre en la conexion, no solo en los Controllers (Principio VII).
        Assert.NotNull(authorize);
    }

    [Fact]
    public async Task Given_AuthenticatedConnection_When_JoiningBoard_Then_SubscribesOnlyToThatBoardGroup()
    {
        // Arrange
        var proyectoId = Guid.NewGuid();
        var groups = Substitute.For<IGroupManager>();
        var context = Substitute.For<HubCallerContext>();
        context.ConnectionId.Returns("conexion-1");

        var hub = new BoardHub(NullLogger<BoardHub>.Instance)
        {
            Groups = groups,
            Context = context
        };

        // Act
        await hub.JoinBoard(proyectoId);

        // Assert
        await groups.Received(1).AddToGroupAsync(
            "conexion-1",
            BoardHub.GroupName(proyectoId),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Given_SubscribedConnection_When_LeavingBoard_Then_UnsubscribesFromThatBoardGroup()
    {
        // Arrange
        var proyectoId = Guid.NewGuid();
        var groups = Substitute.For<IGroupManager>();
        var context = Substitute.For<HubCallerContext>();
        context.ConnectionId.Returns("conexion-1");

        var hub = new BoardHub(NullLogger<BoardHub>.Instance)
        {
            Groups = groups,
            Context = context
        };

        // Act
        await hub.LeaveBoard(proyectoId);

        // Assert
        await groups.Received(1).RemoveFromGroupAsync(
            "conexion-1",
            BoardHub.GroupName(proyectoId),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public void Given_TwoDifferentBoards_When_BuildingGroupNames_Then_TheyNeverCollide()
    {
        // Arrange
        var primerTablero = Guid.NewGuid();
        var segundoTablero = Guid.NewGuid();

        // Act
        var primerGrupo = BoardHub.GroupName(primerTablero);
        var segundoGrupo = BoardHub.GroupName(segundoTablero);

        // Assert
        // Sin aislamiento por grupo, una sesion recibiria eventos de tableros ajenos.
        Assert.NotEqual(primerGrupo, segundoGrupo);
    }
}
