namespace Kanban.Domain.Entities;

/// <summary>
/// User entity that can authenticate in Flowboard.
/// </summary>
public class User
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public ICollection<Project> ProjectsCreated { get; set; } = new List<Project>();
    public ICollection<Assignment> TasksAssigned { get; set; } = new List<Assignment>();
    public ICollection<UserProject> UserProjects { get; set; } = new List<UserProject>();
}
