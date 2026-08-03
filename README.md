# Flowboard — Backend (HU-000: línea base técnica)

Backend del tablero kanban **Flowboard**: .NET 8, PostgreSQL, Vertical Slice Architecture con CQRS.

Esta entrega es la **línea base técnica**. No implementa proyectos, columnas ni tareas: deja levantado
y verificable el esqueleto sobre el que se construirán esas features, con un único slice de referencia
end-to-end (`Auth/Login`) que sirve de plantilla exacta.

---

## Arranque en un comando

Necesita solo **Docker**. No hace falta instalar .NET ni PostgreSQL.

```bash
cp .env.example .env
docker compose up --build
```

Cuando el log muestre `Now listening on: http://[::]:8080`, abra <http://localhost:8080/swagger>.

> Los valores por defecto de `.env.example` funcionan sin editar nada. El puerto de PostgreSQL se
> publica en el **55432** a propósito, para no chocar con una instalación local en el 5432.

## Credenciales precargadas

| Correo | Contraseña | Nombre |
|---|---|---|
| `ana.torres@flowboard.test` | `Flowboard2026!` | Ana Torres |
| `luis.mendez@flowboard.test` | `Kanban2026!` | Luis Mendez |

Son credenciales **de evaluación**. En la base solo se guarda el hash; las contraseñas en claro viven
únicamente en este README, porque el script semilla tiene prohibido contener texto plano.

### Probar el login sin Swagger

```bash
curl -X POST http://localhost:8080/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email":"ana.torres@flowboard.test","password":"Flowboard2026!"}'
```

Devuelve el token, su expiración y los datos públicos del usuario. Un correo inexistente y una
contraseña incorrecta devuelven **exactamente la misma** respuesta 401: así no es posible averiguar qué
cuentas existen.

---

## Qué hay dentro

```text
src/
├── Kanban.Api/            Único ejecutable. Solo HTTP: hosting, middleware, CORS, auth, MapHub
├── Kanban.Application/    La capa de aplicación completa
│   ├── Features/          Un directorio por feature, un subdirectorio por slice
│   │   └── Auth/Login/    Los cinco archivos del slice, juntos
│   ├── Behaviors/         Validation, Logging, Performance
│   └── Contracts/         IKanbanDbContext, IPasswordHasher, ITokenGenerator
├── Kanban.Domain/         Entities/, Exceptions/
└── Kanban.Infrastructure/ Persistence/, Auth/, Realtime/
db/scripts/                Esquema y semilla en SQL numerado
tests/                     xUnit con nombres Gherkin y cuerpo AAA
```

`Kanban.Api` **no contiene ningún Controller**: todos viven en su slice dentro de
`Kanban.Application/Features`, y `Program.cs` registra ese ensamblado como *Application Part* para que
el enrutador los descubra.

Las dependencias van en una sola dirección — `Domain ← Application ← Infrastructure ← Api` — y nunca se
cierra un ciclo. Como los slices viven en `Kanban.Application`, esa biblioteca **no** referencia a
`Kanban.Infrastructure`: cuando un Handler necesita algo de infraestructura, la interfaz se declara en
`Kanban.Application/Contracts` y la implementación vive en `Kanban.Infrastructure`. Por eso el acceso a
datos se inyecta como `IKanbanDbContext`, que implementa `KanbanDbContext`.

## Base de datos

El esquema **no** se genera con migraciones de EF Core. Nace y evoluciona solo con los scripts numerados
de `db/scripts/`, que **DbUp** aplica en orden estricto al arrancar la Api. La tabla diario
`SchemaVersions` hace la operación idempotente: reiniciar sin borrar el volumen no reaplica nada ni
duplica la semilla.

Los scripts viajan **embebidos** en `Kanban.Infrastructure`, así que el contenedor es autosuficiente y
no depende de montar `db/` como volumen.

La numeración salta de `0001` a `0005` a propósito: `0002`-`0004` están reservados para proyectos,
columnas y tareas.

## Seguridad

- **Contraseñas**: BCrypt con work factor 12 sobre `HMAC-SHA256(contraseña, pepper)`. El pepper se lee
  de variable de entorno y **nunca** se guarda en la base: quien robe un volcado no tiene con qué
  verificar contraseñas. Si cambia `PASSWORD_PEPPER`, los usuarios precargados dejarán de poder
  autenticarse y habrá que regenerar la semilla.
- **Token**: JWT HS256, 60 minutos. La Api **se niega a arrancar** si `JWT_SECRET` mide menos de 32
  bytes, en vez de emitir tokens con una clave débil.

## CORS

La política es **deliberadamente permisiva** (`AllowAnyOrigin`, `AllowAnyMethod`, `AllowAnyHeader`)
porque frontend y backend corren en hosts y puertos distintos bajo `docker-compose` y así la evaluación
no se traba con un preflight.

**En producción se restringiría** con `WithOrigins` explícito, limitado al origen real del frontend.

> **Aviso para la HU del frontend**: `AllowAnyOrigin` es **incompatible** con `AllowCredentials`, y el
> cliente JavaScript de SignalR activa credenciales por defecto. Cuando llegue Angular habrá que elegir
> una de dos vías y documentar cuál quedó aplicada: (a) el cliente configura `withCredentials: false` al
> conectar al Hub y la política permisiva sobrevive, o (b) se sustituye por `WithOrigins` +
> `AllowCredentials`. Hoy está aplicada la permisiva, porque todavía no existe ningún cliente de
> navegador.

## Tiempo real

`BoardHub` está mapeado en `/hubs/board` y exige el **mismo JWT** que el resto del Api: la autenticación
ocurre en la conexión, no solo en los Controllers. Cada conexión se suscribe al grupo de su proyecto y
`OnDisconnectedAsync` limpia el rastro.

En esta entrega el Hub **todavía no emite eventos de negocio**, porque no hay tableros que notificar. Se
activará en las HUs funcionales.

Como un navegador no puede enviar la cabecera `Authorization` en el handshake de un WebSocket, el token
también se acepta por query string (`?access_token=...`), restringido a las rutas `/hubs/`.

## Documentación del API

`/swagger` se expone **solo en entorno de desarrollo**, con el esquema de seguridad Bearer (JWT) ya
declarado. En `Production` la misma condición de `Program.cs` lo deja fuera y devuelve 404 — puede
comprobarlo cambiando `ASPNETCORE_ENVIRONMENT` en `.env`.

El `docker-compose.yml` declara `Development` a propósito: es lo que permite al evaluador probar el
login desde Swagger sin cliente propio.

## Desarrollo local (sin Docker)

```bash
dotnet build authentication-service.slnx
dotnet test  authentication-service.slnx
dotnet run --project src/Kanban.Api
```

Necesita un PostgreSQL accesible en la cadena de conexión de `appsettings.Development.json`. DbUp
aplicará los scripts igual, porque van embebidos en el ensamblado.

> `global.json` fija el SDK 10 porque el archivo de solución `.slnx` lo requiere. El **target framework
> sigue siendo `net8.0`** en todos los proyectos, y la imagen Docker compila con el SDK 8: la solución
> es .NET 8 en todos los casos.

### Puertas de calidad

El build **falla** —no avisa— ante una violación de estilo o una versión de paquete declarada en un
`.csproj`. Puede comprobarlo:

1. Añada `Version="12.4.1"` a cualquier `<PackageReference>` → error `NU1008` por Centralized Package
   Management.
2. Quite el prefijo `_` a un campo privado → error `IDE1006`.

## Documentación del proyecto

| Documento | Contenido |
|---|---|
| `.specify/memory/constitution.md` | Reglas innegociables del proyecto |
| `specs/001-backend-vertical-slice/spec.md` | Especificación funcional y conflictos registrados |
| `specs/001-backend-vertical-slice/plan.md` | Plan técnico y desviaciones justificadas |
| `specs/001-backend-vertical-slice/research.md` | Decisiones técnicas y sus alternativas |
| `specs/001-backend-vertical-slice/quickstart.md` | Escenarios de validación A–F |
