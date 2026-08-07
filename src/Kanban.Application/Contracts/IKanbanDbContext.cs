using Kanban.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace Kanban.Application.Contracts;

/// <summary>
/// Data access interface used by application slices.
/// Defines abstraction to avoid circular references between Application and Infrastructure layers.
/// </summary>
public interface IKanbanDbContext
{
    /// <summary>
    /// User entities mapped to the usuarios table.
    /// </summary>
    DbSet<User> Users { get; }

    /// <summary>
    /// Project entities mapped to the proyectos table.
    /// </summary>
    DbSet<Project> Projects { get; }

    /// <summary>
    /// Task entities mapped to the tareas table.
    /// </summary>
    DbSet<Kanban.Domain.Entities.Assignment> Tasks { get; }

    /// <summary>
    /// Column entities mapped to the columnas table.
    /// </summary>
    DbSet<Column> Columns { get; }

    /// <summary>
    /// Status entities mapped to the estados table.
    /// </summary>
    DbSet<Status> Statuses { get; }

    /// <summary>
    /// Priority entities mapped to the prioridades table.
    /// </summary>
    DbSet<Priority> Priorities { get; }

    /// <summary>
    /// UserProject join entities mapped to the usuarios_proyectos table.
    /// </summary>
    DbSet<UserProject> UserProjects { get; }

    /// <summary>
    /// Database access for raw SQL and transaction management.
    /// </summary>
    DatabaseFacade Database { get; }

    /// <summary>
    /// Persist pending changes to the database.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Number of affected rows.</returns>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
