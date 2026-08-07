namespace Kanban.Application.Features.Reports.GenerateReport;

/// <summary>
/// Data transfer object representing a task within a project report.
/// </summary>
public class ReportTaskDto
{
    /// <summary>
    /// Gets or sets the task ID.
    /// </summary>
    public string TaskId { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the task title.
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the task description.
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the name of the column containing this task.
    /// </summary>
    public string ColumnName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the task priority (1=Low, 2=Medium, 3=High, 4=Urgent).
    /// </summary>
    public int Priority { get; set; }

    /// <summary>
    /// Gets or sets the name of the user assigned to this task.
    /// </summary>
    public string AssignedTo { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the task creation timestamp.
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Gets or sets the task last update timestamp.
    /// </summary>
    public DateTime UpdatedAt { get; set; }
}
