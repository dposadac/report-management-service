# Research & Technical Decisions: Generación de Reportes

**Phase**: 0 - Research & Technical Context  
**Date**: 2026-08-04

## Overview

This document consolidates technical research and decisions for the report generation feature. All items below reflect best practices for .NET 8 Vertical Slice + CQRS backend development per the Constitution.

---

## Decision 1: PDF Library Selection

**Question**: Which PDF library to use?

**Decision**: **QuestPDF** (required per spec and README)

**Rationale**: 
- Specified as mandatory in the challenge description
- Modern, fluent API, excellent for programmatic document generation
- .NET 8 support and strong community adoption
- Supports streaming output (important for large reports)

**Alternatives Considered**:
- iText7: More complex, heavier licensing restrictions
- PdfSharp: Older API, less maintained
- ReportViewer: Tied to SQL Server Reporting Services

**Implementation Notes**:
- NuGet package: `QuestPDF`
- License: Community Edition available; AGPL3 for non-licensed use
- Version: Latest stable (must be declared in Directory.Packages.props)

---

## Decision 2: Excel Library Selection

**Question**: Which Excel library to use?

**Decision**: **ClosedXML** (recommended in spec, sensible default)

**Rationale**:
- Lightweight, open-source, MIT license
- Fluent API similar to QuestPDF
- No external dependencies (works offline)
- Good performance for up to 10k rows

**Alternatives Considered**:
- EPPlus: More features, but newer versions have licensing model
- Open XML SDK: Lower-level, more verbose
- NPOI: Older, less maintained

**Implementation Notes**:
- NuGet package: `ClosedXML`
- Version: Latest stable
- Performance note: For >10k rows, consider streaming; spec caps at 1000 tasks so acceptable

---

## Decision 3: Stored Procedure Access Pattern

**Question**: How to invoke sp_generar_reporte (Npgsql or EF Core)?

**Decision**: **Direct Npgsql** (explicit requirement in spec)

**Rationale**:
- Spec explicitly forbids EF Core for this operation
- Stored procedure has complex control flow (COMMIT/ROLLBACK/exception handling)
- Direct Npgsql provides full control without abstraction overhead
- Allows proper handling of INOUT refcursor parameter

**Implementation Pattern**:
```csharp
using var connection = new NpgsqlConnection(connectionString);
connection.Open();
using var command = new NpgsqlCommand("sp_generar_reporte", connection)
{
    CommandType = CommandType.StoredProcedure
};
// Add parameters, execute, fetch cursor results
// DO NOT wrap in BeginTransaction
```

**Why NO Transaction Wrapper**:
- PostgreSQL stored procedures with explicit COMMIT/ROLLBACK fail when called inside an external transaction
- The procedure manages its own transaction scope
- Handler responsibility: invoke without wrapping

---

## Decision 4: Idempotency Storage

**Question**: Where/how to track Idempotency-Keys?

**Decision**: **Dedicated IdempotencyKeys table** with 24-hour TTL

**Rationale**:
- Spec requires 24-hour retention and conflict detection
- Separates concern from audit table (reportes_generados)
- Allows efficient TTL cleanup via scheduled job
- Schema: `id_uuid, idempotency_key_string, projectId_uuid, reportType_int, generated_file_blob, created_at_timestamp, expires_at_timestamp`

**Cleanup Strategy**:
- Nightly job or database trigger to delete expired rows (>24h old)
- Or: Application-side check in Handler (TTL validation)

**Implementation Note**:
- Will be created in 0008_create_idempotency_keys_table.sql
- Indexed on (idempotency_key) for O(1) lookup

---

## Decision 5: Report Data Structure (ReporteProyectoDto)

**Question**: What fields does ReporteProyectoDto contain?

**Decision**: Project overview + tasks list (from stored procedure result set)

**Rationale**:
- Single DTO consumed by both PDF and Excel exporters
- Minimizes data fetching; one stored procedure call feeds both formats
- Mirrors typical project report contents

**Structure** (preliminary; detailed in data-model.md):
```
ReporteProyectoDto
├── ProjectId (uuid)
├── ProjectName (string)
├── CreatedBy (string) 
├── CreatedAt (datetime)
├── Tasks[]
│   ├── TaskId
│   ├── Title
│   ├── Description
│   ├── Priority
│   ├── Status
│   ├── AssignedTo
│   └── ColumnName
```

---

## Decision 6: Strategy Pattern Implementation

**Question**: How to implement IReportExporter extensibility?

**Decision**: **Strategy + Dependency Injection** with `IEnumerable<IReportExporter>` injection

**Rationale**:
- Principle V (SOLID) and X (DI Container) from Constitution
- Allows third exporters (CSV, JSON, etc.) without modifying Handler
- Exporters self-identify via `ReportType` property
- Handler selects via LINQ: `.First(e => e.ReportType == requestedType)`

**Interface Design**:
```csharp
public interface IReportExporter
{
    ReportType SupportedType { get; }
    string ContentType { get; }
    string FileExtension { get; }
    Task<byte[]> ExportAsync(ReporteProyectoDto data);
}
```

**Registration** (Kanban.Api/Program.cs):
```csharp
services.AddScoped<IReportExporter, PdfReportExporter>();
services.AddScoped<IReportExporter, ExcelReportExporter>();
```

---

## Decision 7: Error Handling & HTTP Status Codes

**Question**: How to map domain errors to HTTP responses?

**Decision**: Explicit mapping in Handler + Endpoint

**Rationale**:
- Validation (reportType) → 400 Bad Request (early, in Validator)
- Project not found → 404 Not Found (stored procedure throws, caught in Handler)
- Idempotency key conflict → 409 Conflict (application logic)
- Auth missing → 401 Unauthorized (middleware, before Handler)
- Unexpected error → 500 Internal Server Error (exception propagation)

**Implementation**:
- GenerateReportValidator: Covers reportType ∈ {0,1}
- GenerateReportHandler: Catches PostgreSQL exceptions, maps to appropriate result
- Endpoint: Translates result to ActionResult with ProducesResponseType

---

## Decision 8: Binary Response Handling

**Question**: How to return binary file without JSON wrapping?

**Decision**: **FileResult** (ASP.NET Core built-in)

**Rationale**:
- Handler returns `(byte[] data, string contentType, string fileName)`
- Endpoint maps to `Results.File(data, contentType, fileName)`
- Automatic Content-Disposition header + Content-Length
- Streaming support for large files

**Example**:
```csharp
return Results.File(
    fileBytes: reportBytes,
    contentType: handler.ContentType,  // "application/pdf" or Excel MIME
    fileDownloadName: $"reporte-proyecto-{projectId}.{handler.FileExtension}"
);
```

---

## Decision 9: Testing Strategy

**Question**: How to test stored procedure integration?

**Decision**: **Integration tests with ephemeral PostgreSQL** (Docker container or in-memory simulation where possible)

**Rationale**:
- Unit tests: Handler logic (mock IReportExporter)
- Integration tests: Stored procedure behavior (real DB)
- Cannot mock stored procedure behavior reliably
- Spec requires verification that invalid projectId returns no audit row (rollback behavior)

**Test Structure**:
- Unit: GenerateReportHandlerTests (mock exporters, fake DTO)
- Integration: GenerateReportE2ETests (real DB, real stored procedure)

---

## Decision 10: XML Documentation

**Question**: What documentation level for OpenAPI spec?

**Decision**: **Full XML comments** on Endpoint (summary, params, responses)

**Rationale**:
- Constitution Principle VIII requires Swashbuckle integration
- ProducesResponseType for each status code
- Explicit media type declaration for binary responses
- Frontend (Angular) needs clear contract

**Example**:
```csharp
/// <summary>
/// Genera un reporte del proyecto en formato PDF o Excel.
/// </summary>
/// <param name="command">Solicitud con projectId y reportType</param>
/// <returns>Archivo binario (PDF o Excel)</returns>
[ProducesResponseType(typeof(FileStreamResult), 200)]
[ProducesResponseType(typeof(ErrorResponse), 400)]
[ProducesResponseType(typeof(ErrorResponse), 401)]
[ProducesResponseType(typeof(ErrorResponse), 404)]
[ProducesResponseType(typeof(ErrorResponse), 409)]
```

---

## Resolved Clarifications

✅ **All technical decisions finalized**. No further research blocks proceeding to Phase 1 (Design).

---

## Next Phase

Phase 1 will generate:
1. `data-model.md` — Entity diagrams, DTO schemas, relationship definitions
2. `contracts/report-exporter-interface.md` — Full interface specification
3. `quickstart.md` — Runnable validation scenarios (Gherkin format)
