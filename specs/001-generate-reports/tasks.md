---
description: "Task list for HU-005 report generation feature implementation"
---

# Tasks: Generación de Reportes (PDF/Excel)

**Input**: Design documents from `specs/001-generate-reports/`

**Prerequisites**: plan.md (required), spec.md (required for user stories), research.md, data-model.md, contracts/

**Testing**: Tests follow TDD (red → green → refactor). Test tasks MUST be written and fail BEFORE implementation. Format: Gherkin naming + AAA structure per Constitution v1.0.0.

**Organization**: Tasks are grouped by user story to enable independent implementation and testing of each story.

## Format: `[ID] [P?] [Story?] Description`

- **[P]**: Can run in parallel (different files, no dependencies)
- **[Story]**: Which user story this task belongs to (e.g., US1, US2, US3, US4)
- Include exact file paths in descriptions

## Path Conventions

- Application layer: `src/Kanban.Api/Features/Reports/GenerateReport/`
- Contracts: `src/Kanban.Application/Contracts/`
- Exporters: `src/Kanban.Infrastructure/Reports/`
- Tests: `tests/Kanban.Tests/Features/Reports/GenerateReport/`
- Database: `db/scripts/`

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Project initialization and basic structure

- [ ] T001 Create directory structure for report generation slice at `src/Kanban.Api/Features/Reports/GenerateReport/`
- [ ] T002 Create directory for report exporters at `src/Kanban.Infrastructure/Reports/`
- [ ] T003 [P] Create database scripts directory at `db/scripts/` if not exists
- [ ] T004 [P] Add NuGet package declarations in Directory.Packages.props: QuestPDF, ClosedXML, Npgsql
- [ ] T005 Create test project structure at `tests/Kanban.Tests/Features/Reports/GenerateReport/`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Core infrastructure that MUST be complete before ANY user story can be implemented

**⚠️ CRITICAL**: No user story work can begin until this phase is complete

### Infrastructure & Database

- [ ] T006 Create SQL script `0006_create_reports_audit_table.sql` in `db/scripts/` defining reportes_generados table with columns: id, proyecto_id, tipo_reporte, usuario_id, generado_en, tamanio_bytes, intentos
- [ ] T007 Create SQL script `0007_sp_generar_reporte.sql` implementing stored procedure sp_generar_reporte with parameters p_proyecto_id, p_tipo_reporte, p_usuario_id, p_cursor (OUT REFCURSOR)
- [ ] T008 Create SQL script `0008_create_idempotency_keys_table.sql` defining idempotency_keys table with columns: id, idempotency_key, proyecto_id, tipo_reporte, respuesta_binaria, content_type, file_extension, creado_en, expira_en
- [ ] T009 [P] Verify all SQL scripts execute successfully (dotnet test with database integration)

### Contracts & Interfaces

- [ ] T010 Create `src/Kanban.Application/Contracts/ReportType.cs` enum (Pdf=0, Excel=1)
- [ ] T011 [P] Create `src/Kanban.Application/Contracts/IReportExporter.cs` interface with properties: SupportedType, ContentType, FileExtension, and method ExportAsync(ReporteProyectoDto)

### DI Configuration

- [ ] T012 Register report exporters in `src/Kanban.Api/Program.cs`: AddScoped<IReportExporter, PdfReportExporter>() and AddScoped<IReportExporter, ExcelReportExporter>()
- [ ] T013 Configure Npgsql connection pooling in Program.cs if not already present

**Checkpoint**: Foundation ready - user story implementation can now begin in parallel

---

## Phase 3: User Story 1 - Generar Reporte PDF (Priority: P1) 🎯 MVP

**Goal**: Enable users to generate and download PDF reports of projects

**Independent Test**: Executing POST /api/reports with projectId and reportType=0 returns a valid PDF file with 200 OK status

### Tests for User Story 1 (MANDATORY per Constitution)

Tests MUST be written FIRST, fail BEFORE implementation, then pass after implementation.

- [ ] T014 [P] [US1] Write test `Given_ValidProjectAndReportTypePdf_When_GeneratingReport_Then_ReturnsValidPdfBytes` in `tests/Kanban.Tests/Features/Reports/GenerateReport/GenerateReportHandlerTests.cs` (red) - mock stored procedure and exporter
- [ ] T015 [P] [US1] Write test `Given_StoredProcedureReturnsData_When_PdfExporterReceivesDtoAndReturnsBytes_Then_ContentTypeIsPdf` in `tests/Kanban.Tests/Features/Reports/GenerateReport/GenerateReportHandlerTests.cs` (red)
- [ ] T016 [P] [US1] Write test `Given_ValidProjectAndReportTypePdf_When_EndpointReceivesRequest_Then_ReturnsFileWithCorrectHeaders` in `tests/Kanban.Tests/Features/Reports/GenerateReport/GenerateReportEndpointTests.cs` (red)
- [ ] T017 [P] [US1] Write test `Given_InvalidReportType_When_ValidatorChecksInput_Then_RejectsWithValidationError` in `tests/Kanban.Tests/Features/Reports/GenerateReport/GenerateReportValidatorTests.cs` (red)

### Implementation for User Story 1

- [ ] T018 [US1] Create `src/Kanban.Api/Features/Reports/GenerateReport/GenerateReportCommand.cs` with properties projectId (Guid) and reportType (int)
- [ ] T019 [US1] Create `src/Kanban.Api/Features/Reports/GenerateReport/ReporteProyectoDto.cs` with structure: ProjectId, ProjectName, CreatedByUserName, CreatedAt, TotalTasks, Tasks[]
- [ ] T020 [US1] Create `src/Kanban.Api/Features/Reports/GenerateReport/GenerateReportResponse.cs` with properties: FileBytes (byte[]), ContentType (string), FileName (string)
- [ ] T021 [US1] Create `src/Kanban.Application/Contracts/ReportGenerationResult.cs` DTO for internal communication
- [ ] T022 [US1] Create `src/Kanban.Api/Features/Reports/GenerateReport/GenerateReportValidator.cs` implementing AbstractValidator<GenerateReportCommand> (validate reportType ∈ {0,1}, projectId not empty). Messages in Spanish.
- [ ] T023 [US1] Create `src/Kanban.Infrastructure/Reports/PdfReportExporter.cs` implementing IReportExporter with QuestPDF, properties: SupportedType=Pdf, ContentType=application/pdf, FileExtension=pdf. Implement ExportAsync to generate valid PDF with project name, tasks list.
- [ ] T024 [US1] Create `src/Kanban.Api/Features/Reports/GenerateReport/GenerateReportHandler.cs` implementing IRequestHandler<GenerateReportCommand, GenerateReportResponse>. Handler logic: (1) Invoke sp_generar_reporte via Npgsql (NO transaction wrapper), (2) Fetch refcursor → ReporteProyectoDto, (3) Select PdfReportExporter from IEnumerable<IReportExporter>, (4) Call ExportAsync → bytes, (5) Return GenerateReportResponse.
- [ ] T025 [US1] Create `src/Kanban.Api/Features/Reports/GenerateReport/GenerateReportEndpoint.cs` as Minimal API handler receiving GenerateReportCommand, sending via IMediator, returning Results.File(response.FileBytes, response.ContentType, response.FileName). Add XML documentation comments and ProducesResponseType for 200, 400, 401, 404, 409.
- [ ] T026 [US1] Register GenerateReportEndpoint in `src/Kanban.Api/Program.cs` with MapGroup("api/reports") POST mapping
- [ ] T027 [US1] Add Bearer JWT security requirement to endpoint (existing auth middleware should handle)
- [ ] T028 [US1] Implement idempotency check in GenerateReportHandler: before calling stored procedure, check idempotency_keys table for existing key + projectId + reportType match. If exists and not expired, return cached bytes. Otherwise, insert new row after generation.

### Verification for User Story 1

- [ ] T029 [US1] Run all T014-T017 tests (they must now PASS - green)
- [ ] T030 [US1] Run Swagger validation: verify POST /api/reports endpoint appears with correct documentation
- [ ] T031 [US1] Perform manual test (Scenario A from quickstart.md): Generate PDF, verify file is valid PDF, check audit row in reportes_generados
- [ ] T032 [US1] Refactor without breaking tests (refactor)

**Checkpoint**: User Story 1 is fully functional and independently testable. PDF generation works end-to-end.

---

## Phase 4: User Story 2 - Generar Reporte Excel (Priority: P1)

**Goal**: Enable users to generate and download Excel reports of projects

**Independent Test**: Executing POST /api/reports with projectId and reportType=1 returns a valid Excel file with 200 OK status

### Tests for User Story 2 (MANDATORY per Constitution)

- [ ] T033 [P] [US2] Write test `Given_ValidProjectAndReportTypeExcel_When_GeneratingReport_Then_ReturnsValidExcelBytes` in `tests/Kanban.Tests/Features/Reports/GenerateReport/GenerateReportHandlerTests.cs` (red) - similar to T014 but reportType=1
- [ ] T034 [P] [US2] Write test `Given_ExcelExporterReceivesDtoAndReturnsBytes_Then_ContentTypeIsExcel` in `tests/Kanban.Tests/Features/Reports/GenerateReport/GenerateReportHandlerTests.cs` (red)
- [ ] T035 [P] [US2] Write test `Given_ValidProjectAndReportTypeExcel_When_EndpointReceivesRequest_Then_ReturnsExcelFileWithCorrectHeaders` in `tests/Kanban.Tests/Features/Reports/GenerateReport/GenerateReportEndpointTests.cs` (red)

### Implementation for User Story 2

- [ ] T036 [US2] Create `src/Kanban.Infrastructure/Reports/ExcelReportExporter.cs` implementing IReportExporter with ClosedXML, properties: SupportedType=Excel, ContentType=application/vnd.openxmlformats-officedocument.spreadsheetml.sheet, FileExtension=xlsx. Implement ExportAsync to generate valid Excel with project name, tasks in worksheet.
- [ ] T037 [US2] Verify GenerateReportHandler already selects ExcelReportExporter when reportType=1 (no changes needed, Handler delegates via Strategy pattern)
- [ ] T038 [US2] Verify GenerateReportEndpoint already returns correct Content-Type for Excel (no changes needed)

### Verification for User Story 2

- [ ] T039 [US2] Run all T033-T035 tests (they must now PASS - green)
- [ ] T040 [US2] Perform manual test (Scenario B from quickstart.md): Generate Excel, verify file is valid XLSX, check audit row in reportes_generados with tipo_reporte=1
- [ ] T041 [US2] Refactor without breaking tests (refactor)

**Checkpoint**: User Stories 1 AND 2 work independently. Both PDF and Excel generation work end-to-end.

---

## Phase 5: User Story 3 - Manejo de Idempotencia (Priority: P2)

**Goal**: Support idempotent report generation - repeated requests with same Idempotency-Key return cached result without re-invoking stored procedure

**Independent Test**: Sending two identical requests with same Idempotency-Key returns same file bytes and only one audit row is inserted

### Tests for User Story 3 (MANDATORY per Constitution)

- [ ] T042 [P] [US3] Write test `Given_SameIdempotencyKey_When_SendingIdenticalRequests_Then_ReturnsIdenticialFileBytesAndSingleAuditRow` in `tests/Kanban.Tests/Features/Reports/GenerateReport/IdempotencyTests.cs` (red)
- [ ] T043 [P] [US3] Write test `Given_ReusedIdempotencyKeyWithDifferentBody_When_SendingRequest_Then_Returns409Conflict` in `tests/Kanban.Tests/Features/Reports/GenerateReport/IdempotencyTests.cs` (red)
- [ ] T044 [P] [US3] Write test `Given_ExpiredIdempotencyKey_When_Requesting_Then_ProcessesAsNewRequest` in `tests/Kanban.Tests/Features/Reports/GenerateReport/IdempotencyTests.cs` (red)

### Implementation for User Story 3

- [ ] T045 [US3] Implement idempotency key retrieval in GenerateReportHandler: query idempotency_keys table for key + projectId + reportType. Check expiry (24 hours). If valid match, return cached respuesta_binaria without invoking stored procedure.
- [ ] T046 [US3] Implement idempotency key storage in GenerateReportHandler: after successful generation, insert row in idempotency_keys with key, projectId, reportType, generated bytes, content_type, file_extension, expiry timestamp (now + 24h).
- [ ] T047 [US3] Implement idempotency conflict detection: if key exists but projectId or reportType differ from previous request, throw InvalidOperationException → 409 Conflict.
- [ ] T048 [US3] Add Idempotency-Key header validation in GenerateReportValidator: key must not be empty, must be RFC 4122 UUID format (or custom string pattern)
- [ ] T049 [US3] Update GenerateReportEndpoint XML documentation to mention Idempotency-Key requirement in summary

### Verification for User Story 3

- [ ] T050 [US3] Run all T042-T044 tests (they must now PASS - green)
- [ ] T051 [US3] Perform manual test (Scenario E from quickstart.md): Repeat request twice with same key, verify md5 hash of returned files are identical
- [ ] T052 [US3] Perform manual test (Scenario F from quickstart.md): Reuse key with different reportType, verify 409 Conflict response
- [ ] T053 [US3] Refactor without breaking tests (refactor)

**Checkpoint**: User Story 3 complete. Idempotency works correctly with 24-hour TTL and conflict detection.

---

## Phase 6: User Story 4 - Validación y Rechazos (Priority: P1)

**Goal**: Validate inputs and reject invalid requests (bad reportType, project not found) before or at stored procedure level

**Independent Test**: Invalid reportType (2) returns 400; non-existent projectId returns 404 without audit row; malformed request returns 400

### Tests for User Story 4 (MANDATORY per Constitution)

- [ ] T054 [P] [US4] Write test `Given_ReportTypeInvalid_When_ValidatorChecks_Then_Rejects400` in `tests/Kanban.Tests/Features/Reports/GenerateReport/GenerateReportValidatorTests.cs` (red)
- [ ] T055 [P] [US4] Write test `Given_ProjectIdNotExists_When_StoredProcedureExecutes_Then_ReturnsNoAuditRow` in `tests/Kanban.Tests/Features/Reports/GenerateReport/GenerateReportHandlerTests.cs` (red) - mock DB, verify stored procedure throws
- [ ] T056 [P] [US4] Write test `Given_MalformedProjectId_When_ValidatorChecks_Then_Rejects400` in `tests/Kanban.Tests/Features/Reports/GenerateReport/GenerateReportValidatorTests.cs` (red)
- [ ] T057 [P] [US4] Write test `Given_StoredProcedureThrows_When_HandlerCatches_Then_Returns404AndNoAuditRow` in `tests/Kanban.Tests/Features/Reports/GenerateReport/GenerateReportHandlerTests.cs` (red)

### Implementation for User Story 4

- [ ] T058 [US4] Enhance GenerateReportValidator to validate projectId is valid UUID (non-empty, Guid.TryParse). Error message in Spanish: "El projectId debe ser un UUID válido."
- [ ] T059 [US4] Enhance GenerateReportValidator to check reportType is strictly 0 or 1. Error message in Spanish: "El tipo de reporte enviado no es valido. Debe ser 0 (Pdf) o 1 (Excel)."
- [ ] T060 [US4] Enhance GenerateReportHandler to catch PostgreSQL exceptions from stored procedure. Map "Proyecto no encontrado" → 404 Not Found (via custom exception or PostgreSQL error code). Map "Tipo de reporte invalido" → 400 Bad Request.
- [ ] T061 [US4] Create custom exception class `ReportGenerationException` in `src/Kanban.Api/Features/Reports/GenerateReport/` with discriminator for error type (ProjectNotFound, InvalidReportType, DatabaseError)
- [ ] T062 [US4] Update GenerateReportEndpoint to catch ReportGenerationException and map to appropriate ActionResult (404 for ProjectNotFound, 400 for InvalidReportType, 500 for DatabaseError)

### Verification for User Story 4

- [ ] T063 [US4] Run all T054-T057 tests (they must now PASS - green)
- [ ] T064 [US4] Perform manual test (Scenario C from quickstart.md): reportType=2 returns 400 JSON error
- [ ] T064b [US4] Perform manual test (Scenario D from quickstart.md): Invalid projectId returns 404 JSON error, verify NO audit row inserted
- [ ] T065 [US4] Refactor without breaking tests (refactor)

**Checkpoint**: All user stories (1-4) complete and independently functional. Validation works correctly.

---

## Phase 7: Polish & Cross-Cutting Concerns

**Purpose**: Improvements that affect multiple user stories, documentation, performance, security

- [ ] T066 [P] Add XML documentation to all public classes and methods in report generation slice (GenerateReportCommand, GenerateReportHandler, GenerateReportValidator, GenerateReportResponse, GenerateReportEndpoint)
- [ ] T067 [P] Verify OpenAPI spec is generated correctly with both media types (application/pdf and application/vnd.openxmlformats-officedocument.spreadsheetml.sheet) via Swashbuckle
- [ ] T068 [P] Add logging statements in GenerateReportHandler (debug: start/end of stored procedure call, info: report generated successfully, error: exceptions)
- [ ] T069 [P] Performance testing: measure report generation time for projects with 100, 500, 1000 tasks. Target: <5 seconds. Log timings.
- [ ] T070 [P] Security review: verify Idempotency-Key cannot be enumerated or brute-forced (stored with salt if needed); verify JWT auth is enforced on endpoint
- [ ] T071 Create `docs/REPORT_GENERATION.md` (if project uses separate docs) with end-to-end walkthrough and troubleshooting guide
- [ ] T072 Update project README.md to mention report generation feature in "What's included" or "Features" section
- [ ] T073 Run full test suite (unit + integration): `dotnet test`
- [ ] T074 Run code quality checks: StyleCop, analyzer warnings
- [ ] T075 Cleanup: verify no debug code, unused imports, commented-out logic remains

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies - can start immediately
- **Foundational (Phase 2)**: Depends on Setup completion - BLOCKS all user stories
- **User Stories (Phase 3+)**: All depend on Foundational phase completion
  - User stories can then proceed in parallel (if staffed) or sequentially in priority order
  - US1 (PDF) → US2 (Excel) → US3 (Idempotency) → US4 (Validation) recommended order
  - But US1, US2, US4 can run in parallel once Foundational is done
  - US3 depends on US1 and US2 being completed (tests the full workflow)
- **Polish (Final Phase)**: Depends on all desired user stories being complete

### User Story Dependencies

- **User Story 1 (P1 - PDF)**: Can start after Foundational (Phase 2) - No dependencies on other stories ✓
- **User Story 2 (P1 - Excel)**: Can start after Foundational (Phase 2) - No dependencies on US1 ✓ (Parallel with US1)
- **User Story 3 (P2 - Idempotency)**: Can start after US1 and US2 complete (needs both exporters working)
- **User Story 4 (P1 - Validation)**: Can start after Foundational (Phase 2) - No dependencies on other stories ✓ (Parallel with US1-US2)

### Within Each User Story

- Tests (Gherkin + AAA) MUST be written and fail BEFORE implementation
- Models/DTOs before Handlers
- Handlers before Endpoints
- Validation before core business logic
- Story complete before moving to next priority

### Parallel Opportunities

```
Phase 1 (Setup) [T001-T005]:
  - T001, T002 can run in parallel (different directories)
  - T003, T004 can run in parallel (db scripts vs NuGet)
  - T005 parallel with others

Phase 2 (Foundational) [T006-T013]:
  - T006, T007, T008 can run in parallel (different SQL scripts)
  - T010, T011 can run in parallel (different contracts)
  - T009 sequential after T006-T008 complete
  - T012, T013 parallel with others

Phase 3 (US1 - PDF) [T014-T032]:
  - T014-T017 (tests) can run in parallel
  - T018-T027 (models, handler, exporter, endpoint) sequential by dependency
  - T028 (idempotency) depends on T024
  - T029-T032 (verification) sequential

Phase 4 (US2 - Excel) [T033-T041]:
  - Can run in PARALLEL with Phase 3
  - T033-T035 (tests) parallel
  - T036-T038 (implementation) sequential

Phase 5 (US3 - Idempotency) [T042-T053]:
  - Depends on Phase 3 & 4 complete
  - T042-T044 (tests) parallel
  - T045-T049 (implementation) sequential

Phase 6 (US4 - Validation) [T054-T065]:
  - Can run in PARALLEL with Phase 3 & 4
  - T054-T057 (tests) parallel
  - T058-T062 (implementation) sequential
```

---

## Implementation Strategy

### MVP First (User Story 1 Only)

1. Complete Phase 1: Setup
2. Complete Phase 2: Foundational (CRITICAL - blocks all stories)
3. Complete Phase 3: User Story 1 (PDF)
4. **STOP and VALIDATE**: Test User Story 1 independently (Scenario A from quickstart.md)
5. Deploy/demo if ready

### Incremental Delivery

1. Complete Setup + Foundational → Foundation ready
2. Add User Story 1 (PDF) → Test independently → Deploy/Demo (MVP!)
3. Add User Story 2 (Excel) → Test independently → Deploy/Demo
4. Add User Story 4 (Validation) → Test independently → Deploy/Demo
5. Add User Story 3 (Idempotency) → Test independently → Deploy/Demo
6. Each story adds value without breaking previous stories

### Parallel Team Strategy

With multiple developers:

1. Team completes Setup + Foundational together
2. Once Foundational is done:
   - Developer A: User Story 1 (PDF)
   - Developer B: User Story 2 (Excel)
   - Developer C: User Story 4 (Validation)
3. Stories complete and integrate independently
4. Once US1+US2 done, Developer D starts US3 (Idempotency)
5. All stories merge and Polish phase begins

---

## Notes

- [P] tasks = different files, no dependencies
- [Story] label maps task to specific user story for traceability
- Each user story should be independently completable and testable
- Verify tests FAIL before implementing
- Commit after each task or logical group (following Constitution rules)
- Stop at any checkpoint to validate story independently
- Avoid: vague tasks, same file conflicts, cross-story dependencies that break independence
- Constitution v1.0.0 enforces: TDD (tests first), Gherkin naming, AAA structure, Vertical Slice, CQRS, Database-First

---

## Task Status Legend

- `- [ ]` = Not started
- `- [x]` = Completed
- Mark complete ONLY when: test passes (green), build succeeds, manual validation done

**Ready to begin**: Start with Phase 1 (Setup), then Phase 2 (Foundational). Phases 3-6 can proceed in parallel or sequentially depending on team capacity.
