# Contract: IReportExporter Interface

**Phase**: 1 - Design  
**Date**: 2026-08-04  
**Location**: `Kanban.Application/Contracts/IReportExporter.cs`

## Purpose

Define the public contract for report export strategies. Any implementation of `IReportExporter` can be injected into the DI container and automatically discovered by the Handler.

## Interface Definition

```csharp
namespace Kanban.Application.Contracts;

using Kanban.Api.Features.Reports.GenerateReport;

/// <summary>
/// Strategy interface for generating report files in different formats.
/// Implementers must be thread-safe and stateless.
/// </summary>
public interface IReportExporter
{
    /// <summary>
    /// Gets the report type this exporter handles (Pdf, Excel, etc.).
    /// Used by the Handler to select the correct strategy.
    /// </summary>
    ReportType SupportedType { get; }

    /// <summary>
    /// Gets the MIME type for the exported file (e.g., application/pdf).
    /// Set as Content-Type header in HTTP response.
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
    /// <param name="data">The report data (same DTO for all exporters)</param>
    /// <returns>The exported file bytes</returns>
    /// <exception cref="InvalidOperationException">If data is invalid or export fails</exception>
    Task<byte[]> ExportAsync(ReporteProyectoDto data);
}
```

## Implementation Requirements

### Contract Compliance

Every implementation **MUST**:
1. Implement all three properties (`SupportedType`, `ContentType`, `FileExtension`)
2. Implement `ExportAsync()` to return valid file bytes
3. Be thread-safe and stateless (no mutable instance state)
4. Accept **exactly** `ReporteProyectoDto` as input (same for all formats)
5. NOT access the database directly
6. Throw `InvalidOperationException` if data is malformed

### Property Examples

**PdfReportExporter**:
```csharp
public ReportType SupportedType => ReportType.Pdf;
public string ContentType => "application/pdf";
public string FileExtension => "pdf";
```

**ExcelReportExporter**:
```csharp
public ReportType SupportedType => ReportType.Excel;
public string ContentType => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
public string FileExtension => "xlsx";
```

### Usage Pattern in Handler

```csharp
public class GenerateReportHandler : IRequestHandler<GenerateReportCommand, GenerateReportResult>
{
    private readonly IEnumerable<IReportExporter> _exporters;
    
    public GenerateReportHandler(IEnumerable<IReportExporter> exporters)
    {
        _exporters = exporters;
    }
    
    public async Task<GenerateReportResult> Handle(GenerateReportCommand request, CancellationToken ct)
    {
        // Fetch data via stored procedure
        var dto = await FetchReportDataAsync(request.ProjectId, ct);
        
        // Select exporter by strategy
        var exporter = _exporters.First(e => e.SupportedType == request.ReportType);
        
        // Export to bytes
        var fileBytes = await exporter.ExportAsync(dto);
        
        // Return result with metadata
        return new GenerateReportResult
        {
            FileBytes = fileBytes,
            ContentType = exporter.ContentType,
            FileName = $"reporte-proyecto-{request.ProjectId}.{exporter.FileExtension}"
        };
    }
}
```

## Extensibility

To add a third format (e.g., CSV):

1. Create `CsvReportExporter : IReportExporter`
2. Implement the three properties and `ExportAsync()`
3. Register in `Program.cs`: `services.AddScoped<IReportExporter, CsvReportExporter>();`
4. **No changes to Handler, Validator, or existing exporters**

This demonstrates the Open/Closed Principle (SOLID).

## Error Handling

If `ExportAsync()` throws an exception:
- Handler catches it
- Returns appropriate 5xx error (or re-throws if critical)
- Stored procedure has already committed audit row (cannot roll back from client-side exception)

**Note**: Unlike the stored procedure, export failures do NOT trigger rollback of the audit entry. The report generation was "attempted" and should be logged.

## Testing

Unit tests for `IReportExporter` implementations:

```csharp
[Fact]
public async Task Given_ValidReporteProyectoDto_When_ExportingPdf_Then_ReturnsValidPdfBytes()
{
    // Arrange
    var exporter = new PdfReportExporter();
    var dto = SampleReporteProyectoDtoBuilder.Create().Build();
    
    // Act
    var bytes = await exporter.ExportAsync(dto);
    
    // Assert
    Assert.NotEmpty(bytes);
    Assert.True(bytes[0] == 0x25 && bytes[1] == 0x50); // PDF magic bytes: %P
}

[Fact]
public void Given_PdfReportExporter_When_CheckingProperties_Then_ReturnsCorrectMetadata()
{
    // Arrange
    var exporter = new PdfReportExporter();
    
    // Act & Assert
    Assert.Equal(ReportType.Pdf, exporter.SupportedType);
    Assert.Equal("application/pdf", exporter.ContentType);
    Assert.Equal("pdf", exporter.FileExtension);
}
```

## Registration (Program.cs)

```csharp
// In Kanban.Api/Program.cs
var builder = WebApplicationBuilder.CreateBuilder(args);

// ... other registrations ...

// Register report exporters
builder.Services.AddScoped<IReportExporter, PdfReportExporter>();
builder.Services.AddScoped<IReportExporter, ExcelReportExporter>();

var app = builder.Build();
// ... app configuration ...
```

## Summary

The `IReportExporter` interface is a clean abstraction that:
- Decouples format-specific logic from the Handler
- Enables extensibility without modifying existing code
- Maintains single responsibility per exporter
- Supports dependency injection for testability
