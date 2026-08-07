namespace Kanban.Domain.Entities;

/// <summary>
/// Join entity for many-to-many relationship between users and projects.
/// </summary>
public class UserProject
{
    public Guid UserId { get; set; }
    public Guid ProjectId { get; set; }

    public User? User { get; set; }
    public Project? Project { get; set; }
}
