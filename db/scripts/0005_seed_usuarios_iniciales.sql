-- =============================================================================
-- 0005_seed_usuarios_iniciales.sql
-- Dos usuarios precargados para la evaluacion.
--
-- Numeracion: la constitucion (Principio IV) fija la secuencia
--   0001_create_usuarios / 0002_create_proyectos / 0003_create_columnas /
--   0004_create_tareas / 0005_seed_usuarios_iniciales.
-- Los huecos 0002-0004 estan RESERVADOS para las HUs del tablero. Renumerar esta
-- semilla a 0002 romperia esa secuencia normativa (conflicto C-3 del spec).
--
-- PROHIBIDO texto plano: los hashes se calcularon previamente con el mismo
-- servicio que usa LoginHandler (BCryptPasswordHasher: BCrypt work factor 12
-- sobre HMAC-SHA256(password, pepper)), con el pepper por defecto de
-- .env.example. Las contrasenas en claro se comunican al evaluador por el README.
--
-- Los UUID son literales fijos para que las credenciales documentadas sean
-- reproducibles entre arranques.
--
-- ON CONFLICT es una segunda linea de defensa: la tabla diario de DbUp ya impide
-- reejecutar el script, pero esto protege si alguien lo aplica a mano con psql.
-- =============================================================================

INSERT INTO usuarios (id, correo, hash_contrasena, nombre_para_mostrar)
VALUES
    (
        '11111111-1111-4111-8111-111111111111',
        'ana.torres@flowboard.test',
        '$2a$12$/kaPbVHfpqrKeS41N65yT.19QukRysd14r0DKmfhNc1ua6lKY6Mgq',
        'Ana Torres'
    ),
    (
        '22222222-2222-4222-8222-222222222222',
        'luis.mendez@flowboard.test',
        '$2a$12$9wbOATSq.idprPArYbaj7e8/KIke5ie.BPGFSwXrTXYukeuIzcLxS',
        'Luis Mendez'
    )
ON CONFLICT (correo) DO NOTHING;
