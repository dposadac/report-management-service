namespace Kanban.Domain.Entities;

/// <summary>
/// Task priority entity.
/// </summary>
public class Priority
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    public ICollection<Assignment> Tasks { get; set; } = new List<Assignment>();
}
