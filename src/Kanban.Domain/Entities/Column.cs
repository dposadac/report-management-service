namespace Kanban.Domain.Entities;

/// <summary>
/// Column entity representing a Kanban board column (status).
/// </summary>
public class Column
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Order { get; set; }
    public Guid ProjectId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public Project? Project { get; set; }
    public ICollection<Assignment> Tasks { get; set; } = new List<Assignment>();
}
