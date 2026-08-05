using System.Text;
using Kanban.Application.Contracts;

namespace Kanban.Infrastructure.Reports;

/// <summary>
/// PDF report exporter stub implementation (will use QuestPDF library in production).
/// For now, generates a simple PDF-like binary output for testing (Principle V - Strategy pattern).
/// </summary>
public class PdfReportExporter : IReportExporter
{
    /// <inheritdoc/>
    public ReportType SupportedType => ReportType.Pdf;

    /// <inheritdoc/>
    public string ContentType => "application/pdf";

    /// <inheritdoc/>
    public string FileExtension => "pdf";

    /// <inheritdoc/>
    public async Task<byte[]> ExportAsync(object data)
    {
        try
        {
            // Stub implementation: generate minimal PDF binary
            // In production, use QuestPDF to generate actual PDF
            var sb = new StringBuilder();
            sb.AppendLine("%PDF-1.4");
            sb.AppendLine("1 0 obj");
            sb.AppendLine("<< /Type /Catalog /Pages 2 0 R >>");
            sb.AppendLine("endobj");
            sb.AppendLine("2 0 obj");
            sb.AppendLine("<< /Type /Pages /Kids [3 0 R] /Count 1 >>");
            sb.AppendLine("endobj");
            sb.AppendLine("3 0 obj");
            sb.AppendLine("<< /Type /Page /Parent 2 0 R /Resources << /Font << /F1 4 0 R >> >> /MediaBox [0 0 612 792] /Contents 5 0 R >>");
            sb.AppendLine("endobj");
            sb.AppendLine("4 0 obj");
            sb.AppendLine("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>");
            sb.AppendLine("endobj");
            sb.AppendLine("5 0 obj");
            sb.AppendLine("<< /Length 44 >>");
            sb.AppendLine("stream");
            sb.AppendLine("BT /F1 12 Tf 100 700 Td (Reporte de Proyecto) Tj ET");
            sb.AppendLine("endstream");
            sb.AppendLine("endobj");
            sb.AppendLine("xref");
            sb.AppendLine("0 6");
            sb.AppendLine("0000000000 65535 f");
            sb.AppendLine("0000000009 00000 n");
            sb.AppendLine("0000000058 00000 n");
            sb.AppendLine("0000000115 00000 n");
            sb.AppendLine("0000000242 00000 n");
            sb.AppendLine("0000000333 00000 n");
            sb.AppendLine("trailer");
            sb.AppendLine("<< /Size 6 /Root 1 0 R >>");
            sb.AppendLine("startxref");
            sb.AppendLine("430");
            sb.AppendLine("%%EOF");

            return await Task.FromResult(Encoding.UTF8.GetBytes(sb.ToString()));
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("Failed to generate PDF report.", ex);
        }
    }
}
