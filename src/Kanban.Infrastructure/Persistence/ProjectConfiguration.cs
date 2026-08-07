using Kanban.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kanban.Infrastructure.Persistence;

/// <summary>
/// EF Core configuration for the Project entity.
/// </summary>
public class ProjectConfiguration : IEntityTypeConfiguration<Project>
{
    public void Configure(EntityTypeBuilder<Project> builder)
    {
        builder.ToTable("proyectos");

        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).HasColumnName("id");

        builder.Property(p => p.Name)
            .HasColumnName("nombre")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(p => p.Description)
            .HasColumnName("descripcion");

        builder.Property(p => p.StartDate)
            .HasColumnName("fecha_inicio")
            .IsRequired();

        builder.Property(p => p.EndDate)
            .HasColumnName("fecha_fin");

        builder.Property(p => p.StatusId)
            .HasColumnName("estado_id")
            .IsRequired();

        builder.Property(p => p.CreatedAt)
            .HasColumnName("fecha_creacion")
            .IsRequired();

        builder.Property(p => p.UpdatedAt)
            .HasColumnName("fecha_actualizacion")
            .IsRequired();

        builder.HasOne(p => p.Status)
            .WithMany(s => s.Projects)
            .HasForeignKey(p => p.StatusId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(p => p.Columns)
            .WithOne(c => c.Project)
            .HasForeignKey(c => c.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
