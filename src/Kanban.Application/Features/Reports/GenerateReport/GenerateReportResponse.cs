namespace Kanban.Application.Features.Reports.GenerateReport;

/// <summary>
/// Response from GenerateReportCommand containing the generated file bytes and metadata.
/// </summary>
public class GenerateReportResponse
{
    /// <summary>
    /// Gets or sets the binary content of the generated report file.
    /// </summary>
    public byte[] FileBytes { get; set; } = Array.Empty<byte>();

    /// <summary>
    /// Gets or sets the MIME type of the file (e.g., application/pdf).
    /// </summary>
    public string ContentType { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the suggested filename for download (e.g., reporte-proyecto-{id}.pdf).
    /// </summary>
    public string FileName { get; set; } = string.Empty;
}
