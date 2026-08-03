using Kanban.Application.Contracts;
using Kanban.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Kanban.Infrastructure.Persistence;

/// <summary>
/// Contexto de EF Core escrito A MANO contra el esquema que crean los scripts de
/// <c>db/scripts/</c> (Principio IV). No se regenera por scaffolding: si el esquema cambia, cambia
/// primero el script y despues este mapeo, nunca al reves.
/// <para>
/// Implementa <see cref="IKanbanDbContext"/>, que es como lo ven los Handlers de los slices: ellos
/// viven en <c>Kanban.Application</c> y no pueden referenciar a esta biblioteca.
/// </para>
/// </summary>
public sealed class KanbanDbContext : DbContext, IKanbanDbContext
{
    public KanbanDbContext(DbContextOptions<KanbanDbContext> options)
        : base(options)
    {
    }

    public DbSet<Usuario> Usuarios => Set<Usuario>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(KanbanDbContext).Assembly);

        base.OnModelCreating(modelBuilder);
    }
}
