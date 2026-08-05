# Implementation Plan: Generación de Reportes (PDF/Excel)

**Branch**: `feature/report-management` | **Date**: 2026-08-04 | **Spec**: [spec.md](./spec.md)

**Input**: Feature specification from [spec.md](./spec.md)

## Summary

Implementar un endpoint POST /api/reports que genere y devuelva reportes de proyectos en formato PDF o Excel. El sistema invocará un stored procedure (sp_generar_reporte) que auditaría cada generación, soportará idempotencia mediante Idempotency-Key, y utilizará el patrón Strategy para permitir la adición de nuevos formatos sin modificar el Handler existente.

## Technical Context

**Language/Version**: C# / .NET 8

**Primary Dependencies**: 
- MediatR (CQRS)
- FluentValidation (validación)
- Npgsql (stored procedures)
- QuestPDF (PDF)
- ClosedXML (Excel)
- Entity Framework Core 8

**Storage**: PostgreSQL Database-First. Stored procedure sp_generar_reporte, tabla reportes_generados, tabla IdempotencyKeys.

**Testing**: xUnit con formato Gherkin + AAA per Constitución v1.0.0

**Target Platform**: Linux server (docker-compose)

**Project Type**: web-service (ASP.NET Core API)

**Performance Goals**: <5 segundos para reportes con hasta 1000 tareas

**Constraints**: 
- Database-first (SQL scripts, prohibidas migraciones EF Core)
- Sin transacción .NET alrededor de CALL al stored procedure
- Patrón Strategy inyectable (IEnumerable<IReportExporter>)
- Respuesta binaria en 200 OK; errores en JSON

**Scale/Scope**: Single slice, 2 formatos (PDF/Excel), idempotencia 24h

## Constitution Check

✅ **Principio I (Vertical Slice)**: Reports/GenerateReport con Command, Handler, Validator, Response, Endpoint.

✅ **Principio II (CQRS)**: GenerateReportCommand → GenerateReportHandler. Auditoría como side-effect.

✅ **Principio III (FluentValidation)**: GenerateReportValidator valida projectId y reportType.

✅ **Principio IV (Database-First)**: Stored procedure sp_generar_reporte (PROCEDURE) con COMMIT/ROLLBACK. Acceso via Npgsql, sin EF Core. Handler SIN transacción .NET.

✅ **Principio V (SOLID)**: Strategy pattern. Handler único. Dependencias via interfaces.

✅ **Principio VI (CPM)**: Versiones en Directory.Packages.props.

✅ **Principio VII (TDD)**: Pruebas obligatorias formato Gherkin + AAA.

✅ **Principio VIII (API/OpenAPI)**: XML comments. Dos media types documentados.

✅ **Principio IX (Idioma)**: Código English. Documentación Spanish.

✅ **Principio X (Project Structure)**: 4-project layering.

**Resultado**: ✅ PASSED

## Project Structure

```text
src/Kanban.Api/Features/Reports/GenerateReport/
├── GenerateReportCommand.cs
├── GenerateReportHandler.cs
├── GenerateReportValidator.cs
├── GenerateReportResponse.cs
├── GenerateReportEndpoint.cs
└── ReporteProyectoDto.cs

src/Kanban.Application/Contracts/
├── IReportExporter.cs
└── ReportType.cs

src/Kanban.Infrastructure/Reports/
├── PdfReportExporter.cs
└── ExcelReportExporter.cs

db/scripts/
├── 0006_create_reports_audit_table.sql
├── 0007_sp_generar_reporte.sql
└── 0008_create_idempotency_keys_table.sql
```

## Próximos Pasos

1. **Phase 0 (Research)**: Dependencias técnicas, configuración.
2. **Phase 1 (Design)**: data-model.md, contracts/, quickstart.md.
3. **Phase 2 (Tasks)**: Desglose TDD-driven.
