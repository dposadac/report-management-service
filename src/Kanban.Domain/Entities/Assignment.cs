namespace Kanban.Domain.Entities;

/// <summary>
/// Task entity representing a task in a Kanban board project.
/// </summary>
public class Assignment
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public Guid PriorityId { get; set; }
    public Guid? UserId { get; set; }
    public Guid? ColumnId { get; set; }
    public int Order { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public Priority? Priority { get; set; }
    public User? User { get; set; }
    public Column? Column { get; set; }
}
