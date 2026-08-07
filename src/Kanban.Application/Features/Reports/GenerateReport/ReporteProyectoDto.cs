namespace Kanban.Application.Features.Reports.GenerateReport;

/// <summary>
/// Data transfer object containing project report data fetched from the stored procedure.
/// </summary>
public class ReporteProyectoDto
{
    /// <summary>
    /// Gets or sets the project ID.
    /// </summary>
    public string ProjectId { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the project name.
    /// </summary>
    public string ProjectName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the name of the user who created the project.
    /// </summary>
    public string CreatedBy { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the project creation timestamp.
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Gets or sets the total number of tasks in the project.
    /// </summary>
    public int TotalTasks { get; set; }

    /// <summary>
    /// Gets or sets the list of tasks in the project.
    /// </summary>
    public List<ReportTaskDto> Tasks { get; set; } = new();
}
