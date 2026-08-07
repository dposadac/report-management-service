using Kanban.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kanban.Infrastructure.Persistence;

/// <summary>
/// EF Core configuration for the Task entity.
/// </summary>
public class AssignmentConfiguration : IEntityTypeConfiguration<Kanban.Domain.Entities.Assignment>
{
    public void Configure(EntityTypeBuilder<Kanban.Domain.Entities.Assignment> builder)
    {
        builder.ToTable("tareas");

        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).HasColumnName("id");

        builder.Property(t => t.Title)
            .HasColumnName("titulo")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(t => t.Description)
            .HasColumnName("descripcion");

        builder.Property(t => t.PriorityId)
            .HasColumnName("prioridad_id")
            .IsRequired();

        builder.Property(t => t.UserId)
            .HasColumnName("usuario_id");

        builder.Property(t => t.ColumnId)
            .HasColumnName("columna_id");

        builder.Property(t => t.Order)
            .HasColumnName("orden")
            .IsRequired();

        builder.Property(t => t.CreatedAt)
            .HasColumnName("fecha_creacion")
            .IsRequired();

        builder.Property(t => t.UpdatedAt)
            .HasColumnName("fecha_actualizacion")
            .IsRequired();

        builder.HasOne(t => t.Priority)
            .WithMany(p => p.Tasks)
            .HasForeignKey(t => t.PriorityId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(t => t.User)
            .WithMany(u => u.TasksAssigned)
            .HasForeignKey(t => t.UserId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(t => t.Column)
            .WithMany(c => c.Tasks)
            .HasForeignKey(t => t.ColumnId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
