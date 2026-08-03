using Kanban.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kanban.Infrastructure.Persistence;

/// <summary>
/// Mapeo explicito entre la entidad <see cref="Usuario"/> (propiedades en ingles, Principio IX) y la
/// tabla <c>usuarios</c> (columnas en espanol snake_case, FR-022).
/// <para>
/// Cada <c>HasColumnName</c> se declara a mano a proposito: PROHIBIDO depender de una convencion
/// automatica de traduccion de nombres, porque cambiarla en el futuro romperia el mapeo en silencio.
/// </para>
/// </summary>
public sealed class UsuarioConfiguration : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("usuarios");

        builder.HasKey(usuario => usuario.Id);

        builder.Property(usuario => usuario.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

        builder.Property(usuario => usuario.Email)
            .HasColumnName("correo")
            .IsRequired();

        builder.Property(usuario => usuario.PasswordHash)
            .HasColumnName("hash_contrasena")
            .IsRequired();

        builder.Property(usuario => usuario.DisplayName)
            .HasColumnName("nombre_para_mostrar")
            .IsRequired();

        builder.Property(usuario => usuario.CreatedAt)
            .HasColumnName("fecha_creacion")
            .ValueGeneratedOnAdd();

        builder.HasIndex(usuario => usuario.Email)
            .IsUnique()
            .HasDatabaseName("ux_usuarios_correo");
    }
}
