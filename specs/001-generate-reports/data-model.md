# Data Model & Entity Design: Generación de Reportes

**Phase**: 1 - Design  
**Date**: 2026-08-04

## Overview

This section defines the data structures, entities, DTOs, and their relationships for the report generation feature.

---

## Domain Entities (Kanban.Domain)

### Existing Entities (no changes)

The following entities already exist and are used by this feature:

- **Proyecto** (Project) — id, name, owner, timestamps
- **Columna** (Column) — id, project_id, name, order, timestamps
- **Tarea** (Task) — id, project_id, column_id, title, description, priority, assigned_to, timestamps
- **Usuario** (User) — id, email, name, role, timestamps

### New Entities

None required for this feature. All data is transferred via DTOs and handled by stored procedure.

---

## Application DTOs (Kanban.Application)

### ReporteProyectoDto

**Purpose**: Single data transfer object consumed by both PDF and Excel exporters.

**Location**: `Kanban.Api/Features/Reports/GenerateReport/ReporteProyectoDto.cs`

**Structure**:
```csharp
public class ReporteProyectoDto
{
    public Guid ProjectId { get; set; }
    public string ProjectName { get; set; }
    public string CreatedByUserName { get; set; }
    public DateTime CreatedAt { get; set; }
    public int TotalTasks { get; set; }
    public List<ReportTaskDto> Tasks { get; set; }
}

public class ReportTaskDto
{
    public Guid TaskId { get; set; }
    public string Title { get; set; }
    public string Description { get; set; }
    public string ColumnName { get; set; }
    public int Priority { get; set; } // 1=Low, 2=Medium, 3=High, 4=Urgent
    public string AssignedToUserName { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
```

**Constraints**:
- Immutable after construction (no setters)
- Serializable to JSON (for potential caching)
- No circular references
- No direct database access

---

## Database Schema Additions

### Table: reportes_generados (Audit)

**Purpose**: Track all report generations for audit and compliance.

**SQL** (0006_create_reports_audit_table.sql):
```sql
CREATE TABLE reportes_generados (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    proyecto_id UUID NOT NULL REFERENCES proyectos(id) ON DELETE CASCADE,
    tipo_reporte SMALLINT NOT NULL CHECK (tipo_reporte IN (0, 1)),
    usuario_id UUID NOT NULL REFERENCES usuarios(id),
    generado_en TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    tamanio_bytes BIGINT,
    intentos INT DEFAULT 1
);

CREATE INDEX idx_reportes_generados_proyecto ON reportes_generados(proyecto_id);
CREATE INDEX idx_reportes_generados_usuario ON reportes_generados(usuario_id);
CREATE INDEX idx_reportes_generados_fecha ON reportes_generados(generado_en);
```

### Table: idempotency_keys (Idempotency)

**Purpose**: Store Idempotency-Key tracking for 24-hour window.

**SQL** (0008_create_idempotency_keys_table.sql):
```sql
CREATE TABLE idempotency_keys (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    idempotency_key VARCHAR(255) NOT NULL UNIQUE,
    proyecto_id UUID NOT NULL,
    tipo_reporte SMALLINT NOT NULL,
    respuesta_binaria BYTEA NOT NULL,
    content_type VARCHAR(100) NOT NULL,
    file_extension VARCHAR(10) NOT NULL,
    creado_en TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    expira_en TIMESTAMP NOT NULL
);

CREATE INDEX idx_idempotency_keys_key ON idempotency_keys(idempotency_key);
CREATE INDEX idx_idempotency_keys_expira ON idempotency_keys(expira_en);
```

**Cleanup**:
- Nightly job or trigger to delete rows where `expira_en < NOW()`
- Or: Handler logic to check and skip if row still valid

---

## Stored Procedure: sp_generar_reporte

**Purpose**: Atomic operation to validate project, fetch report data, and record audit entry.

**Signature**:
```sql
CREATE PROCEDURE sp_generar_reporte(
    p_proyecto_id UUID,
    p_tipo_reporte SMALLINT,
    p_usuario_id UUID,
    OUT p_cursor REFCURSOR
)
LANGUAGE plpgsql
AS $$
BEGIN
    -- Validate inputs
    IF p_tipo_reporte NOT IN (0, 1) THEN
        ROLLBACK;
        RAISE EXCEPTION 'Tipo de reporte invalido: %', p_tipo_reporte;
    END IF;
    
    IF NOT EXISTS (SELECT 1 FROM proyectos WHERE id = p_proyecto_id) THEN
        ROLLBACK;
        RAISE EXCEPTION 'Proyecto no encontrado: %', p_proyecto_id;
    END IF;
    
    -- Insert audit row
    INSERT INTO reportes_generados(proyecto_id, tipo_reporte, usuario_id, intentos)
    VALUES (p_proyecto_id, p_tipo_reporte, p_usuario_id, 1);
    
    -- Open cursor with report data
    p_cursor := 'SELECT 
        p.id, 
        p.nombre, 
        u.nombre as creado_por,
        p.creado_en,
        COUNT(DISTINCT t.id) as total_tareas,
        json_agg(json_build_object(
            ''taskId'', t.id,
            ''title'', t.titulo,
            ''description'', t.descripcion,
            ''columnName'', c.nombre,
            ''priority'', t.prioridad,
            ''assignedTo'', au.nombre,
            ''createdAt'', t.creado_en,
            ''updatedAt'', t.actualizado_en
        )) as tasks
    FROM proyectos p
    LEFT JOIN usuarios u ON p.usuario_creador_id = u.id
    LEFT JOIN tareas t ON t.proyecto_id = p.id
    LEFT JOIN columnas c ON t.columna_id = c.id
    LEFT JOIN usuarios au ON t.asignado_a_id = au.id
    WHERE p.id = $1
    GROUP BY p.id, u.id';
    
    -- Commit transaction (procedure must control its own scope)
    COMMIT;
    
EXCEPTION WHEN OTHERS THEN
    ROLLBACK;
    RAISE;
END;
$$;
```

**Behavior**:
- Validates reportType ∈ {0,1}
- Validates projectId exists
- Inserts audit row (side-effect)
- Opens refcursor with report data
- Commits or rolls back atomically
- Handler cannot wrap in external transaction

---

## Contract Enums (Kanban.Application/Contracts)

### ReportType

**Location**: `Kanban.Application/Contracts/ReportType.cs`

**Definition**:
```csharp
public enum ReportType
{
    Pdf = 0,
    Excel = 1
}
```

**Usage**: 
- JSON request: `{ "reportType": 0 }` → `ReportType.Pdf`
- Validator: Check `∈ {0, 1}`
- Handler: Select IReportExporter by `ReportType`

---

## Relationships & Data Flow

```
HTTP POST /api/reports
    ↓
GenerateReportEndpoint (receives JSON)
    ↓
GenerateReportCommand { projectId, reportType }
    ↓
GenerateReportValidator (checks reportType, projectId format)
    ↓
GenerateReportHandler
    ├─→ Call sp_generar_reporte via Npgsql
    ├─→ Fetch refcursor → ReporteProyectoDto
    ├─→ Select IReportExporter by ReportType
    ├─→ Call ExportAsync(dto) → byte[]
    └─→ Return (bytes, contentType, fileName)
    ↓
GenerateReportEndpoint
    └─→ Results.File(...) → 200 OK (binary)
```

---

## Validation Rules

| Field | Rule | Error Response |
|-------|------|---|
| projectId | Must be valid UUID format | 400 Bad Request |
| projectId | Must exist in BD | 404 Not Found (SP rollback) |
| reportType | Must be 0 (PDF) or 1 (Excel) | 400 Bad Request |
| Idempotency-Key | New or matches previous request | 200 OK (cached) or 409 Conflict |

---

## Performance Considerations

- **Indexing**: idx_reportes_generados_proyecto, idx_idempotency_keys_key for fast lookups
- **Stored Procedure**: Fetches project + tasks in single round-trip (efficient JOIN)
- **DTO Materialization**: Refcursor → List<ReportTaskDto> on client (Handler)
- **Caching**: Idempotency table acts as 24-hour response cache

---

## Next Steps

1. Implement GenerateReportCommand, GenerateReportHandler, GenerateReportValidator
2. Implement PdfReportExporter and ExcelReportExporter (IReportExporter)
3. Implement GenerateReportEndpoint with ProducesResponseType
4. Write TDD tests (red → green → refactor)
