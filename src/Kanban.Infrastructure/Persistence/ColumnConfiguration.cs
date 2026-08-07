using Kanban.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kanban.Infrastructure.Persistence;

/// <summary>
/// EF Core configuration for the Column entity.
/// </summary>
public class ColumnConfiguration : IEntityTypeConfiguration<Column>
{
    public void Configure(EntityTypeBuilder<Column> builder)
    {
        builder.ToTable("columnas");

        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).HasColumnName("id");

        builder.Property(c => c.Name)
            .HasColumnName("nombre")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(c => c.Order)
            .HasColumnName("orden")
            .IsRequired();

        builder.Property(c => c.ProjectId)
            .HasColumnName("proyecto_id")
            .IsRequired();

        builder.Property(c => c.CreatedAt)
            .HasColumnName("fecha_creacion")
            .IsRequired();

        builder.Property(c => c.UpdatedAt)
            .HasColumnName("fecha_actualizacion")
            .IsRequired();

        builder.HasOne(c => c.Project)
            .WithMany(p => p.Columns)
            .HasForeignKey(c => c.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(c => c.Tasks)
            .WithOne(t => t.Column)
            .HasForeignKey(t => t.ColumnId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
