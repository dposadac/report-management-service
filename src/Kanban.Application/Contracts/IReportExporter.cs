namespace Kanban.Application.Contracts;

/// <summary>
/// Strategy interface for exporting report data to different formats (PDF, Excel, etc.).
/// Each implementation handles a specific report type.
/// </summary>
public interface IReportExporter
{
    /// <summary>
    /// Gets the report type this exporter supports (Pdf, Excel, etc.).
    /// Used by the handler to select the correct strategy based on the request.
    /// </summary>
    ReportType SupportedType { get; }

    /// <summary>
    /// Gets the MIME type for the exported file (e.g., application/pdf).
    /// Set as the Content-Type header in the HTTP response.
    /// </summary>
    string ContentType { get; }

    /// <summary>
    /// Gets the file extension for the exported file (e.g., pdf, xlsx).
    /// Used to construct the suggested download filename.
    /// </summary>
    string FileExtension { get; }

    /// <summary>
    /// Exports the report data to a byte array in the supported format.
    /// </summary>
    /// <param name="data">The report data DTO containing project and task information.</param>
    /// <returns>The exported file bytes.</returns>
    /// <exception cref="InvalidOperationException">If the data is invalid or export fails.</exception>
    Task<byte[]> ExportAsync(object data);
}
