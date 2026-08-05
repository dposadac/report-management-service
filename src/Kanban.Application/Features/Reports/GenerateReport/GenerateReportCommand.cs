using MediatR;

namespace Kanban.Application.Features.Reports.GenerateReport;

/// <summary>
/// Command to generate a project report in PDF or Excel format.
/// </summary>
public class GenerateReportCommand : IRequest<GenerateReportResponse>
{
    /// <summary>
    /// Gets or sets the project ID for which to generate the report.
    /// </summary>
    public Guid ProjectId { get; set; }

    /// <summary>
    /// Gets or sets the report type (0 = PDF, 1 = Excel).
    /// </summary>
    public int ReportType { get; set; }

    /// <summary>
    /// Gets or sets the idempotency key for request deduplication (24-hour TTL).
    /// </summary>
    public string? IdempotencyKey { get; set; }
}
