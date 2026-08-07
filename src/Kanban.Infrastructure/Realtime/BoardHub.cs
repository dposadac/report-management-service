using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;

namespace Kanban.Infrastructure.Realtime;

/// <summary>
/// Canal de tiempo real del tablero.
/// <para>
/// <b>Alcance en la HU-000</b>: el Hub existe, esta mapeado y exige el MISMO JWT que el resto del
/// Api, pero AUN NO EMITE eventos de negocio, porque todavia no hay proyectos, columnas ni tareas
/// que notificar (conflicto C-2 del spec). La maquinaria que el Principio VII si exige
/// (autenticacion en la conexion, grupos por proyecto y limpieza al desconectar) esta completa, de
/// modo que el Hub nunca queda en un estado no conforme.
/// </para>
/// <para>
/// El aislamiento por grupo es lo que impide que una sesion reciba eventos de un tablero al que no
/// esta suscrita.
/// </para>
/// </summary>
[Authorize]
public sealed class BoardHub : Hub
{
    private readonly ILogger<BoardHub> _logger;

    /// <summary>
    /// Crea el Hub con su registro de eventos.
    /// </summary>
    /// <param name="logger">Registro de diagnostico.</param>
    public BoardHub(ILogger<BoardHub> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Nombre canonico del grupo de un tablero.
    /// </summary>
    /// <param name="proyectoId">Identificador del proyecto o tablero.</param>
    /// <returns>Nombre del grupo de SignalR.</returns>
    public static string GroupName(Guid proyectoId) => $"board-{proyectoId}";

    /// <summary>
    /// Suscribe la conexion actual al grupo del tablero indicado.
    /// </summary>
    /// <param name="proyectoId">Identificador del proyecto o tablero.</param>
    /// <returns>Tarea que completa cuando la suscripcion esta hecha.</returns>
    public async Task JoinBoard(Guid proyectoId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, GroupName(proyectoId)).ConfigureAwait(false);

        _logger.LogInformation(
            "Conexion {ConnectionId} suscrita al tablero {ProyectoId}",
            Context.ConnectionId,
            proyectoId);
    }

    /// <summary>
    /// Da de baja la conexion actual del grupo del tablero indicado.
    /// </summary>
    /// <param name="proyectoId">Identificador del proyecto o tablero.</param>
    /// <returns>Tarea que completa cuando la baja esta hecha.</returns>
    public async Task LeaveBoard(Guid proyectoId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, GroupName(proyectoId))
            .ConfigureAwait(false);

        _logger.LogInformation(
            "Conexion {ConnectionId} dada de baja del tablero {ProyectoId}",
            Context.ConnectionId,
            proyectoId);
    }

    /// <summary>
    /// Limpia el rastro de la conexion al desconectarse, para evitar conexiones huerfanas.
    /// SignalR retira automaticamente la conexion de todos sus grupos.
    /// </summary>
    /// <param name="exception">Excepcion que provoco la desconexion, si la hubo.</param>
    /// <returns>Tarea que completa cuando la limpieza termina.</returns>
    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        _logger.LogInformation(
            "Conexion {ConnectionId} desconectada del BoardHub",
            Context.ConnectionId);

        await base.OnDisconnectedAsync(exception).ConfigureAwait(false);
    }
}
