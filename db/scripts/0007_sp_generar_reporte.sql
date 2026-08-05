-- =============================================================================
-- Stored Procedure: sp_generar_reporte
-- Purpose: Generate report data for a project with validation
--
-- Parameters:
--   p_proyecto_id: UUID of the project
--   p_tipo_reporte: Report type (0=PDF, 1=Excel)
--   p_cursor: OUT REFCURSOR with report data
--
-- Behavior:
--   1. Validate project exists
--   2. Validate report type is 0 or 1
--   3. If validation passes: open cursor with project and task data, COMMIT
--   4. If validation fails: ROLLBACK and RAISE exception
-- =============================================================================

CREATE OR REPLACE PROCEDURE sp_generar_reporte(
    p_proyecto_id UUID,
    p_tipo_reporte SMALLINT,
    OUT p_cursor REFCURSOR
)
LANGUAGE plpgsql
AS $$
BEGIN
    -- Validate report type
    IF p_tipo_reporte NOT IN (0, 1) THEN
        ROLLBACK;
        RAISE EXCEPTION 'Tipo de reporte invalido: %', p_tipo_reporte
            USING ERRCODE = '22003';
    END IF;

    -- Validate project exists
    IF NOT EXISTS (SELECT 1 FROM proyectos WHERE id = p_proyecto_id) THEN
        ROLLBACK;
        RAISE EXCEPTION 'Proyecto no encontrado: %', p_proyecto_id
            USING ERRCODE = '23503';
    END IF;

    -- Open cursor with report data
    -- Returns: project info, task count, and task list with column/assignee/priority
    OPEN p_cursor FOR
    SELECT
        p.id::TEXT as proyecto_id,
        p.nombre as project_name,
        COALESCE(u.nombre, 'N/A') as creado_por,
        p.creado_en,
        COUNT(DISTINCT t.id)::INTEGER as total_tareas,
        COALESCE(
            JSON_AGG(
                JSON_BUILD_OBJECT(
                    'taskId', t.id::TEXT,
                    'title', t.titulo,
                    'description', COALESCE(t.descripcion, ''),
                    'columnName', COALESCE(c.nombre, 'Sin columna'),
                    'priority', COALESCE(t.prioridad, 1)::INTEGER,
                    'assignedTo', COALESCE(au.nombre, 'Sin asignar'),
                    'createdAt', t.creado_en,
                    'updatedAt', t.actualizado_en
                ) ORDER BY t.creado_en DESC
            ),
            '[]'::JSON
        ) as tasks
    FROM proyectos p
    LEFT JOIN usuarios u ON p.usuario_creador_id = u.id
    LEFT JOIN tareas t ON t.proyecto_id = p.id
    LEFT JOIN columnas c ON t.columna_id = c.id
    LEFT JOIN usuarios au ON t.asignado_a_id = au.id
    WHERE p.id = p_proyecto_id
    GROUP BY p.id, p.nombre, p.creado_en, u.nombre;

    -- Commit transaction
    COMMIT;

EXCEPTION WHEN OTHERS THEN
    -- Rollback on any error
    ROLLBACK;
    RAISE;
END;
$$;

-- Grant execute permission (adjust role as needed)
-- GRANT EXECUTE ON PROCEDURE sp_generar_reporte(UUID, SMALLINT, REFCURSOR) TO app_user;
