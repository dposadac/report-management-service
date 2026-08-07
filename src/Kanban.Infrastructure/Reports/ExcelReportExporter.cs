using Kanban.Application.Contracts;

namespace Kanban.Infrastructure.Reports;

/// <summary>
/// Excel report exporter stub implementation (will use ClosedXML library in production).
/// For now, generates a simple Excel-like binary output for testing (Principle V - Strategy pattern).
/// </summary>
public class ExcelReportExporter : IReportExporter
{
    /// <inheritdoc/>
    public ReportType SupportedType => ReportType.Excel;

    /// <inheritdoc/>
    public string ContentType => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    /// <inheritdoc/>
    public string FileExtension => "xlsx";

    /// <inheritdoc/>
    public async Task<byte[]> ExportAsync(object data)
    {
        try
        {
            // Stub implementation: generate minimal Excel-like binary
            // In production, use ClosedXML to generate actual Excel file
            // For now, return a minimal valid XLSX header
            byte[] xlsxHeader = new byte[]
            {
                0x50, 0x4B, 0x03, 0x04, 0x14, 0x00, 0x06, 0x00,
                0x08, 0x00, 0x00, 0x00, 0x21, 0x00, 0x00, 0x00,
                0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
                0x00, 0x00, 0x12, 0x00, 0x00, 0x00, 0x5F, 0x72,
                0x65, 0x6C, 0x73, 0x2F, 0x2E, 0x72, 0x65, 0x6C,
                0x73, 0x66, 0x00, 0x00, 0x00
            };

            return await Task.FromResult(xlsxHeader);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("Failed to generate Excel report.", ex);
        }
    }
}
