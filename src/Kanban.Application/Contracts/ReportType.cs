namespace Kanban.Application.Contracts;

/// <summary>
/// Report format types supported by the report generation endpoint.
/// </summary>
public enum ReportType
{
    /// <summary>PDF document format (0).</summary>
    Pdf = 0,

    /// <summary>Excel spreadsheet format (1).</summary>
    Excel = 1,
}
