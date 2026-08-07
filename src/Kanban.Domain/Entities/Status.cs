namespace Kanban.Domain.Entities;

/// <summary>
/// Project status entity.
/// </summary>
public class Status
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    public ICollection<Project> Projects { get; set; } = new List<Project>();
}
