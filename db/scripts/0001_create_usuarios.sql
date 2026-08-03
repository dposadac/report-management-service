-- =============================================================================
-- 0001_create_usuarios.sql
-- Tabla de usuarios de Flowboard.
--
-- Principio IV (Database First): este script es la FUENTE DE VERDAD del esquema.
-- El DbContext y UsuarioConfiguration se escriben a mano para reflejarlo, nunca
-- al reves. PROHIBIDO usar migraciones de EF Core.
--
-- Nomenclatura: espanol y snake_case, sin comillas (FR-022), coherente con los
-- nombres de script que fija la constitucion (usuarios, proyectos, columnas,
-- tareas).
-- =============================================================================

CREATE TABLE IF NOT EXISTS usuarios (
    -- gen_random_uuid() es una funcion INTEGRADA desde PostgreSQL 13: no hace
    -- falta CREATE EXTENSION pgcrypto (research.md R-11).
    id                  uuid        PRIMARY KEY DEFAULT gen_random_uuid(),

    -- Credencial de acceso. El CHECK garantiza en la propia base que la unicidad
    -- del correo no dependa de mayusculas, aunque alguien inserte por otra via.
    correo              text        NOT NULL UNIQUE
                                    CHECK (correo = lower(correo)),

    -- Hash BCrypt del pepper-HMAC (FR-021). Nunca sale del backend.
    hash_contrasena     text        NOT NULL,

    nombre_para_mostrar text        NOT NULL,

    -- timestamptz y no timestamp: la fecha no debe depender de la zona horaria
    -- del contenedor ni de la maquina del evaluador.
    fecha_creacion      timestamptz NOT NULL DEFAULT now()
);

COMMENT ON TABLE  usuarios                     IS 'Personas que pueden autenticarse en Flowboard.';
COMMENT ON COLUMN usuarios.correo              IS 'Credencial de acceso, siempre en minusculas.';
COMMENT ON COLUMN usuarios.hash_contrasena     IS 'BCrypt(HMAC-SHA256(password, pepper)), work factor 12.';
COMMENT ON COLUMN usuarios.nombre_para_mostrar IS 'Nombre visible del usuario.';
