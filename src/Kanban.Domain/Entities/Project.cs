namespace Kanban.Domain.Entities;

/// <summary>
/// Project entity representing a Kanban board project.
/// </summary>
public class Project
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTimeOffset StartDate { get; set; }
    public DateTimeOffset? EndDate { get; set; }
    public Guid StatusId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public Status? Status { get; set; }
    public ICollection<Column> Columns { get; set; } = new List<Column>();
    public ICollection<UserProject> UserProjects { get; set; } = new List<UserProject>();
}
