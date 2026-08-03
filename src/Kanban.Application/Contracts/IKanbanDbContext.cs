using Kanban.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Kanban.Application.Contracts;

/// <summary>
/// Acceso a datos compartido visto desde los slices.
/// <para>
/// El Principio I permite inyectar el <c>DbContext</c> directamente en el Handler, pero desde que
/// los slices viven dentro de <c>Kanban.Application</c> hacerlo con el tipo concreto exigiria que
/// esta biblioteca referenciara a <c>Kanban.Infrastructure</c>, que ya la referencia a ella: una
/// referencia circular que .NET rechaza. Esta interfaz invierte esa dependencia sin cambiar el
/// modelo de uso — la implementa el propio <c>KanbanDbContext</c>, de modo que el Handler sigue
/// consultando <c>DbSet</c> con LINQ y las pruebas siguen usando el proveedor InMemory.
/// </para>
/// </summary>
public interface IKanbanDbContext
{
    /// <summary>
    /// Obtiene los usuarios registrados, mapeados contra la tabla <c>usuarios</c>.
    /// </summary>
    DbSet<Usuario> Usuarios { get; }

    /// <summary>
    /// Persiste los cambios pendientes del contexto.
    /// </summary>
    /// <param name="cancellationToken">Token de cancelacion.</param>
    /// <returns>Numero de filas afectadas.</returns>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
