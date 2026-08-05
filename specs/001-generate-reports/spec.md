# Feature Specification: Generación de Reportes (PDF/Excel)

**Feature Branch**: `001-generate-reports`

**Created**: 2026-08-04

**Status**: Draft

**Input**: Usuario: "Como usuario autenticado de Flowboard, quiero generar y descargar un reporte del proyecto en formato Pdf o Excel, para poder compartir el estado y las tareas del proyecto fuera de la plataforma."

## User Scenarios & Testing

### User Story 1 - Generar Reporte PDF (Priority: P1)

El usuario autenticado selecciona un proyecto y solicita generar un reporte en formato PDF. El sistema invoca un stored procedure que obtiene los datos del proyecto y sus tareas, genera un documento PDF profesional y lo devuelve como descarga.

**Why this priority**: Es el formato más común para reportes compartidos y es requisito explícito de esta HU.

**Independent Test**: Puede verificarse completamente ejecutando POST /api/reports con reportType=0 y validando que se recibe un archivo PDF válido, sin depender de la generación en Excel.

**Acceptance Scenarios**:

1. **Given** que el usuario tiene un JWT válido, **When** realiza POST /api/reports con projectId válido y reportType=0, **Then** el servidor responde 200 OK y devuelve un archivo PDF válido con Content-Type=application/pdf.
2. **Given** que es la primera solicitud con una Idempotency-Key nueva, **When** se envía el request, **Then** se inserta una fila en reportes_generados con tipo_reporte=0.

---

### User Story 2 - Generar Reporte Excel (Priority: P1)

El usuario autenticado solicita generar un reporte en formato Excel. El sistema utiliza los mismos datos que para PDF, pero aplica una estrategia diferente de exportación (ClosedXML o similar) y devuelve un archivo .xlsx.

**Why this priority**: Es el segundo formato explicitado en los requisitos y añade valor equivalente al PDF.

**Independent Test**: Puede verificarse completamente ejecutando POST /api/reports con reportType=1 y validando que se recibe un archivo Excel válido, sin depender de la generación en PDF.

**Acceptance Scenarios**:

1. **Given** que el usuario tiene un JWT válido, **When** realiza POST /api/reports con projectId válido y reportType=1, **Then** el servidor responde 200 OK y devuelve un archivo Excel válido.
2. **Given** que se solicita un reporte Excel, **When** se completa exitosamente, **Then** el Content-Type es application/vnd.openxmlformats-officedocument.excelprocessingml.document.

---

### User Story 3 - Manejo de Idempotencia y Errores (Priority: P2)

El usuario puede repetir la solicitud de reporte usando la misma Idempotency-Key. El sistema reconoce la solicitud duplicada y devuelve el mismo archivo ya generado sin crear una segunda fila de auditoría.

**Why this priority**: Asegura confiabilidad en redes inestables y cumple con patrones REST idempotentes.

**Independent Test**: Puede verificarse enviando dos requests idénticos con la misma Idempotency-Key y confirmando que solo se inserta una fila en reportes_generados.

**Acceptance Scenarios**:

1. **Given** que ya se generó un reporte con Idempotency-Key "rep-123", **When** se repite el request con la misma clave y datos, **Then** devuelve 200 OK con el mismo archivo sin generar nueva auditoría.
2. **Given** que se intenta reutilizar una Idempotency-Key con datos diferentes, **When** se envía el request, **Then** responde 409 Conflict.

---

### User Story 4 - Validación y Rechazos (Priority: P1)

El sistema valida que el projectId exista en la base de datos y que el reportType sea válido (0 o 1). Si alguna validación falla, rechaza la solicitud sin invocar el stored procedure.

**Why this priority**: Es crítico para la integridad de datos y la experiencia del usuario.

**Independent Test**: Puede verificarse probando casos de error (proyecto inexistente, reportType=2) de forma aislada.

**Acceptance Scenarios**:

1. **Given** que se envía reportType=2, **When** el Handler valida el valor, **Then** responde 400 Bad Request sin invocar el stored procedure.
2. **Given** que se envía un projectId inexistente, **When** el stored procedure valida su existencia, **Then** ejecuta ROLLBACK y responde 404 Not Found sin insertar auditoría.

---

### Edge Cases

- ¿Qué ocurre si un proyecto tiene cero tareas? Se genera el reporte (vacío o con estructura) y se registra la auditoría.
- ¿Qué pasa si la Idempotency-Key expiró (más de 24 horas)? Se procesa como una solicitud nueva.
- ¿Qué sucede si el usuario no envía el encabezado Authorization? El middleware de autenticación responde 401 sin llegar al Handler.
- ¿Qué ocurre si hay un error inesperado en el stored procedure (conexión perdida)? Se ejecuta ROLLBACK y devuelve 500 Internal Server Error.

## Requirements

### Functional Requirements

- **FR-001**: Sistema MUST aceptar POST /api/reports con un cuerpo JSON que contenga projectId (uuid) y reportType (integer).
- **FR-002**: Sistema MUST validar que reportType sea 0 (PDF) o 1 (Excel); cualquier otro valor debe rechazarse con 400 Bad Request.
- **FR-003**: Sistema MUST invocar el stored procedure sp_generar_reporte vía Npgsql directo (sin EF Core).
- **FR-004**: Sistema MUST devolver un archivo binario con Content-Type correcto (application/pdf o application/vnd.openxmlformats-officedocument.excelprocessingml.document) y Content-Disposition: attachment.
- **FR-005**: Sistema MUST insertar exactamente una fila en reportes_generados para cada generación exitosa, registrando projectId, tipo_reporte, y timestamp.
- **FR-006**: Sistema MUST ejecutar ROLLBACK en el stored procedure si el proyecto no existe, devolviendo 404 Not Found sin insertar auditoría.
- **FR-007**: Sistema MUST soportar idempotencia: si una Idempotency-Key ya fue procesada exitosamente en las últimas 24 horas, devuelve el mismo archivo sin reinvocar el stored procedure.
- **FR-008**: Sistema MUST responder 409 Conflict si una Idempotency-Key se reutiliza con projectId o reportType distintos del original.
- **FR-009**: Sistema MUST requerir autenticación JWT válida; sin token responde 401 Unauthorized.
- **FR-010**: Sistema MUST implementar el patrón Strategy (IReportExporter) de modo que agregar un tercer formato no requiera modificar el Handler ni los exportadores existentes.
- **FR-011**: Sistema MUST utilizar exactamente un DTO (ReporteProyectoDto) y una única consulta (del stored procedure) para alimentar ambos exportadores PDF y Excel.
- **FR-012**: Sistema MUST documentar ambos media types posibles en el spec OpenAPI generado por Swashbuckle.

### Key Entities

- **ReporteProyectoDto**: Objeto de transferencia que contiene los datos del proyecto, su estado resumido, y la lista de tareas con información de columna, responsable y prioridad. Es la única estructura de datos que los exportadores reciben.
- **IReportExporter**: Interfaz que define el contrato para generar reportes. Implementaciones: PdfReportExporter (QuestPDF), ExcelReportExporter (ClosedXML).
- **ReportType enum**: Enumeración en Application/Contracts con valores Pdf=0 y Excel=1.

## Success Criteria

### Measurable Outcomes

- **SC-001**: Endpoint POST /api/reports genera y devuelve un archivo PDF válido en menos de 5 segundos para un proyecto con hasta 1000 tareas.
- **SC-002**: Endpoint POST /api/reports genera y devuelve un archivo Excel válido en menos de 5 segundos para un proyecto con hasta 1000 tareas.
- **SC-003**: El sistema registra exactamente una entrada de auditoría por generación exitosa en reportes_generados.
- **SC-004**: Todas las respuestas de error (400, 401, 404, 409) siguen el formato JSON estándar definido, con status, error type, y mensaje en español.
- **SC-005**: La latencia de respuesta exitosa (200) no se ve afectada por el número de generaciones previas (la tabla de auditoría no ralentiza el endpoint).
- **SC-006**: El patrón Strategy es verificable: se puede agregar una tercera implementación de IReportExporter (ej. Csv) sin tocar PdfReportExporter, ExcelReportExporter ni GenerateReportHandler.

## Assumptions

- El proyecto siempre existe en la tabla proyectos (validado por el stored procedure); no es necesario un chequeo adicional en el Handler.
- La tabla reportes_generados existe y está mapeada en Kanban.Domain/Entities.
- El stored procedure sp_generar_reporte está implementado correctamente con validación, COMMIT/ROLLBACK y manejo de excepciones.
- QuestPDF es la librería obligatoria para PDF; ClosedXML (o similar) para Excel, según lo indicado en el README.
- La autenticación JWT está ya implementada y funcional (flujo Auth/Login de la HU anterior).
- El Idempotency-Key debe almacenarse en una tabla separada (ej. IdempotencyKeys) con TTL de 24 horas.
- Un proyecto puede tener cero tareas; el reporte se genera igual (posiblemente con secciones vacías).
- El Cliente (frontend Angular) construirá el encabezado Idempotency-Key; el Backend solo lo valida y gestiona.
