using Kanban.Application.Contracts;
using Kanban.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Kanban.Infrastructure.Persistence;

/// <summary>
/// EF Core context for database operations. Manually written against schema created by db/scripts/.
/// Configurations use explicit HasColumnName() to avoid automatic naming conventions.
/// </summary>
public sealed class KanbanDbContext : DbContext, IKanbanDbContext
{
    public KanbanDbContext(DbContextOptions<KanbanDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<Kanban.Domain.Entities.Assignment> Tasks => Set<Kanban.Domain.Entities.Assignment>();
    public DbSet<Column> Columns => Set<Column>();
    public DbSet<Status> Statuses => Set<Status>();
    public DbSet<Priority> Priorities => Set<Priority>();
    public DbSet<UserProject> UserProjects => Set<UserProject>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(KanbanDbContext).Assembly);

        base.OnModelCreating(modelBuilder);
    }
}
