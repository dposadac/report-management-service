# Quickstart: Validación de la Generación de Reportes

**Phase**: 1 - Design  
**Date**: 2026-08-04

## Prerequisites

1. Backend corriendo en `http://localhost:8080`
   ```bash
   docker compose up --build
   ```

2. Token JWT válido (obtener del endpoint `/api/auth/login`)
   ```bash
   curl -X POST http://localhost:8080/api/auth/login \
     -H "Content-Type: application/json" \
     -d '{"email":"ana.torres@flowboard.test","password":"Flowboard2026!"}'
   ```
   Guarda el `token` de la respuesta.

3. Un proyecto existente con ID conocido (usar un proyecto creado en la HU anterior o consultar BD)

---

## Scenario A: Generar Reporte PDF

**Given**: Usuario autenticado, proyecto existe  
**When**: POST /api/reports con reportType=0  
**Then**: Recibe archivo PDF binario

### Pasos

1. Establece variables:
   ```bash
   BEARER_TOKEN="eyJhbGc..." # del login
   PROJECT_ID="3fa85f64-5717-4562-b3fc-2c963f66afa6" # proyecto existente
   IDEMPOTENCY_KEY="pdf-report-$(uuidgen)"
   ```

2. Envía solicitud:
   ```bash
   curl -X POST http://localhost:8080/api/reports \
     -H "Authorization: Bearer $BEARER_TOKEN" \
     -H "Content-Type: application/json" \
     -H "Idempotency-Key: $IDEMPOTENCY_KEY" \
     -d '{"projectId":"'"$PROJECT_ID"'","reportType":0}' \
     -o reporte.pdf
   ```

3. Valida resultado:
   ```bash
   file reporte.pdf  # Debe mostrar: "PDF document, version 1.4"
   ls -lh reporte.pdf  # Debe tener tamaño > 0
   ```

4. Verifica entrada de auditoría en BD:
   ```sql
   SELECT * FROM reportes_generados 
   WHERE proyecto_id = '3fa85f64-5717-4562-b3fc-2c963f66afa6' 
   ORDER BY generado_en DESC LIMIT 1;
   -- Debe mostrar tipo_reporte=0
   ```

---

## Scenario B: Generar Reporte Excel

**Given**: Usuario autenticado, proyecto existe  
**When**: POST /api/reports con reportType=1  
**Then**: Recibe archivo Excel binario

### Pasos

1. Establece variables:
   ```bash
   IDEMPOTENCY_KEY="excel-report-$(uuidgen)"
   ```

2. Envía solicitud:
   ```bash
   curl -X POST http://localhost:8080/api/reports \
     -H "Authorization: Bearer $BEARER_TOKEN" \
     -H "Content-Type: application/json" \
     -H "Idempotency-Key: $IDEMPOTENCY_KEY" \
     -d '{"projectId":"'"$PROJECT_ID"'","reportType":1}' \
     -o reporte.xlsx
   ```

3. Valida resultado:
   ```bash
   file reporte.xlsx  # Debe mostrar: "Microsoft Word 2007+"
   # O abre manualmente en Excel/LibreOffice para verificar contenido
   ```

4. Verifica entrada de auditoría:
   ```sql
   SELECT * FROM reportes_generados 
   WHERE proyecto_id = '3fa85f64-5717-4562-b3fc-2c963f66afa6' 
   ORDER BY generado_en DESC LIMIT 1;
   -- Debe mostrar tipo_reporte=1
   ```

---

## Scenario C: Rechazar reportType Inválido

**Given**: Usuario autenticado  
**When**: POST /api/reports con reportType=2  
**Then**: Responde 400 Bad Request

### Pasos

1. Envía solicitud con tipo inválido:
   ```bash
   curl -X POST http://localhost:8080/api/reports \
     -H "Authorization: Bearer $BEARER_TOKEN" \
     -H "Content-Type: application/json" \
     -d '{"projectId":"'"$PROJECT_ID"'","reportType":2}'
   ```

2. Valida error:
   ```json
   {
     "status": 400,
     "error": "ValidationError",
     "message": "El tipo de reporte enviado no es valido. Debe ser 0 (Pdf) o 1 (Excel)."
   }
   ```

3. Verifica que NO se insertó auditoría:
   ```sql
   SELECT COUNT(*) FROM reportes_generados 
   WHERE proyecto_id = '3fa85f64-5717-4562-b3fc-2c963f66afa6' 
   AND tipo_reporte = 2;
   -- Debe ser 0 (no se ejecutó el stored procedure)
   ```

---

## Scenario D: Proyecto No Existe

**Given**: Usuario autenticado  
**When**: POST /api/reports con projectId inexistente  
**Then**: Responde 404 Not Found, sin insertar auditoría

### Pasos

1. Establece ID ficticio:
   ```bash
   FAKE_PROJECT_ID="00000000-0000-0000-0000-000000000000"
   ```

2. Envía solicitud:
   ```bash
   curl -X POST http://localhost:8080/api/reports \
     -H "Authorization: Bearer $BEARER_TOKEN" \
     -H "Content-Type: application/json" \
     -H "Idempotency-Key: fake-project-test" \
     -d '{"projectId":"'"$FAKE_PROJECT_ID"'","reportType":0}'
   ```

3. Valida error:
   ```json
   {
     "status": 404,
     "error": "NotFound",
     "message": "No se encontro el proyecto solicitado."
   }
   ```

4. Verifica que NO se insertó auditoría:
   ```sql
   SELECT COUNT(*) FROM reportes_generados 
   WHERE proyecto_id = '00000000-0000-0000-0000-000000000000';
   -- Debe ser 0 (stored procedure ejecutó ROLLBACK)
   ```

---

## Scenario E: Idempotencia - Misma Clave

**Given**: Ya se generó un reporte con Idempotency-Key "rep-123"  
**When**: Se repite POST con la misma clave y mismo cuerpo  
**Then**: Devuelve 200 OK con el mismo archivo, sin insertar fila de auditoría

### Pasos

1. Primera solicitud (Scenario A o B):
   ```bash
   IDEMPOTENCY_KEY="test-idempotency-key"
   # ... primer curl ...
   # Guarda el archivo recibido
   cp reporte.pdf reporte_1.pdf
   ```

2. Segunda solicitud (idéntica):
   ```bash
   curl -X POST http://localhost:8080/api/reports \
     -H "Authorization: Bearer $BEARER_TOKEN" \
     -H "Content-Type: application/json" \
     -H "Idempotency-Key: $IDEMPOTENCY_KEY" \
     -d '{"projectId":"'"$PROJECT_ID"'","reportType":0}' \
     -o reporte_2.pdf
   ```

3. Valida que ambos archivos son idénticos:
   ```bash
   md5sum reporte_1.pdf reporte_2.pdf
   # Debe mostrar el mismo hash para ambos
   ```

4. Verifica que se insertó solo UNA fila de auditoría:
   ```sql
   SELECT COUNT(*) FROM reportes_generados 
   WHERE proyecto_id = '3fa85f64-5717-4562-b3fc-2c963f66afa6' 
   AND tipo_reporte = 0;
   -- Debe ser 1 (no duplica)
   ```

---

## Scenario F: Idempotencia - Clave Reutilizada con Datos Distintos

**Given**: Ya se generó un reporte con Idempotency-Key "rep-123" para PDF (reportType=0)  
**When**: Se intenta reutilizar la misma clave con reportType=1 (Excel)  
**Then**: Responde 409 Conflict

### Pasos

1. Primera solicitud (PDF, reportType=0):
   ```bash
   IDEMPOTENCY_KEY="conflict-test-key"
   curl -X POST http://localhost:8080/api/reports \
     -H "Authorization: Bearer $BEARER_TOKEN" \
     -H "Content-Type: application/json" \
     -H "Idempotency-Key: $IDEMPOTENCY_KEY" \
     -d '{"projectId":"'"$PROJECT_ID"'","reportType":0}'
   # Responde 200 OK con PDF
   ```

2. Segunda solicitud (Excel, mismo projectId pero reportType=1):
   ```bash
   curl -X POST http://localhost:8080/api/reports \
     -H "Authorization: Bearer $BEARER_TOKEN" \
     -H "Content-Type: application/json" \
     -H "Idempotency-Key: $IDEMPOTENCY_KEY" \
     -d '{"projectId":"'"$PROJECT_ID"'","reportType":1}'
   ```

3. Valida error:
   ```json
   {
     "status": 409,
     "error": "Conflict",
     "message": "La Idempotency-Key ya fue utilizada previamente con datos diferentes."
   }
   ```

---

## Scenario G: Sin Autenticación

**Given**: Sin encabezado Authorization  
**When**: POST /api/reports  
**Then**: Responde 401 Unauthorized

### Pasos

1. Solicitud sin token:
   ```bash
   curl -X POST http://localhost:8080/api/reports \
     -H "Content-Type: application/json" \
     -d '{"projectId":"'"$PROJECT_ID"'","reportType":0}'
   ```

2. Valida error:
   ```json
   {
     "status": 401,
     "error": "Unauthorized",
     "message": "No se proporcionó un token de autenticación válido."
   }
   ```

---

## Verificación de Swagger

1. Abre http://localhost:8080/swagger
2. Busca el endpoint `POST /api/reports`
3. Valida:
   - ✅ Descripción en español
   - ✅ Parámetros documentados (projectId, reportType)
   - ✅ Esquema de seguridad: Bearer (JWT)
   - ✅ Codigos de respuesta: 200, 400, 401, 404, 409
   - ✅ Media types: application/pdf y application/vnd.openxmlformats-officedocument.spreadsheetml.sheet

---

## Troubleshooting

| Problema | Solución |
|----------|----------|
| 500 Internal Server Error | Revisa logs de la aplicación; verifica stored procedure está creado |
| 403 Forbidden | Token JWT expirado; re-genera con endpoint `/api/auth/login` |
| Archivo descargado vacío | Verifica que proyecto tiene tareas; DTO no contiene datos |
| `Cannot find server instance` en DB | Verifica PostgreSQL está corriendo: `docker compose ps` |

---

## Próximos Pasos

Una vez validados los 7 escenarios:
1. Proceder a `/speckit-tasks` para generar desglose TDD
2. Implementar tests, commands, handlers, validators, endpoints
3. Ejecutar build y pruebas
