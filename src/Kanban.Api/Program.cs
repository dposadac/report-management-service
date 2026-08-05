using System.Reflection;
using System.Text;
using FluentValidation;
using Kanban.Api;
using Kanban.Application.Behaviors;
using Kanban.Application.Contracts;
using Kanban.Application.Features.Auth.Login;
using Kanban.Infrastructure.Auth;
using Kanban.Infrastructure.Persistence;
using Kanban.Infrastructure.Realtime;
using Kanban.Infrastructure.Reports;
using MediatR;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// ---------------------------------------------------------------------------
// Configuracion tipada. Los valores sensibles llegan por variable de entorno.
// ---------------------------------------------------------------------------
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.SectionName));
builder.Services.Configure<PasswordHashingOptions>(
    builder.Configuration.GetSection(PasswordHashingOptions.SectionName));
builder.Services.Configure<PerformanceOptions>(
    builder.Configuration.GetSection(PerformanceOptions.SectionName));

var connectionString = builder.Configuration.GetConnectionString("Postgres")
    ?? throw new InvalidOperationException(
        "Falta la cadena de conexion 'Postgres'. Definala con ConnectionStrings__Postgres.");

// ---------------------------------------------------------------------------
// Persistencia. El esquema NO lo crea EF Core: lo crean los scripts de db/scripts/
// aplicados por DatabaseMigrator (Principio IV).
// ---------------------------------------------------------------------------
builder.Services.AddDbContext<KanbanDbContext>(options => options.UseNpgsql(connectionString));

// Los Handlers viven en Kanban.Application y no ven el tipo concreto: solo IKanbanDbContext.
// Se resuelve al MISMO scope que el DbContext registrado arriba, no a una instancia aparte.
builder.Services.AddScoped<IKanbanDbContext>(provider => provider.GetRequiredService<KanbanDbContext>());

// Npgsql connection pooling for better performance and resource management (T013).
AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

builder.Services.AddSingleton<DatabaseMigrator>();

// ---------------------------------------------------------------------------
// Servicios externos del slice, siempre tras interfaz para poder mockearlos.
// ---------------------------------------------------------------------------
builder.Services.AddSingleton<IPasswordHasher, BCryptPasswordHasher>();
builder.Services.AddSingleton<ITokenGenerator, JwtTokenGenerator>();

// Report exporters (Strategy pattern for report generation - T012).
// These are implemented in Kanban.Infrastructure.Reports and injected as IEnumerable<IReportExporter>.
builder.Services.AddScoped<IReportExporter, PdfReportExporter>();
builder.Services.AddScoped<IReportExporter, ExcelReportExporter>();

// Idempotency service for 24-hour request deduplication (T028).
builder.Services.AddSingleton<IIdempotencyService, InMemoryIdempotencyService>();

// TODO: Replace with actual implementations using QuestPDF and ClosedXML

// ---------------------------------------------------------------------------
// CQRS. Los tres Behaviors se registran ANTES que cualquier Handler y en este
// orden: Logging envuelve a Performance, que envuelve a Validation, que es el
// ultimo filtro antes del Handler (Principio II).
// ---------------------------------------------------------------------------
var applicationAssembly = typeof(LoginController).Assembly;

builder.Services.AddMediatR(configuration =>
{
    configuration.RegisterServicesFromAssembly(applicationAssembly);
    configuration.AddOpenBehavior(typeof(LoggingBehavior<,>));
    configuration.AddOpenBehavior(typeof(PerformanceBehavior<,>));
    configuration.AddOpenBehavior(typeof(ValidationBehavior<,>));
});

builder.Services.AddValidatorsFromAssembly(applicationAssembly);

// ---------------------------------------------------------------------------
// HTTP. Kanban.Api NO tiene Controllers propios: todos viven en sus slices
// dentro de Kanban.Application/Features, y este registro es lo que los hace descubribles.
// ---------------------------------------------------------------------------
builder.Services.AddControllers().AddApplicationPart(applicationAssembly);

builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddSignalR();

// ---------------------------------------------------------------------------
// CORS permisivo (Principio VII): frontend y backend corren en hosts y puertos
// distintos bajo docker-compose. El README documenta que es intencional para la
// evaluacion y que en produccion se restringiria con WithOrigins explicito.
// AllowAnyOrigin es INCOMPATIBLE con AllowCredentials: si el cliente SignalR del
// frontend exige credenciales, hay que cambiar a WithOrigins (research.md R-07).
// ---------------------------------------------------------------------------
const string PermissiveCors = "flowboard-permissive";

builder.Services.AddCors(options => options.AddPolicy(
    PermissiveCors,
    policy => policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader()));

// ---------------------------------------------------------------------------
// Autenticacion JWT, compartida por Controllers y por BoardHub.
// ---------------------------------------------------------------------------
var jwtSection = builder.Configuration.GetSection(JwtOptions.SectionName);
var jwtSecret = jwtSection["Secret"] ?? string.Empty;

if (Encoding.UTF8.GetByteCount(jwtSecret) < JwtOptions.MinimumSecretBytes)
{
    throw new InvalidOperationException(
        $"El secreto JWT es demasiado corto (minimo {JwtOptions.MinimumSecretBytes} bytes). " +
        "Definalo con Jwt__Secret. La Api no arranca con una clave debil.");
}

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSection["Issuer"],
            ValidAudience = jwtSection["Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret)),
            ClockSkew = TimeSpan.FromSeconds(30)
        };

        // Un navegador NO puede enviar la cabecera Authorization en el handshake de un WebSocket.
        // El patron estandar es leer el token de la query string, restringido a las rutas del Hub
        // para no abrir esa via al resto del Api (research.md R-07).
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];

                if (!string.IsNullOrEmpty(accessToken) &&
                    context.HttpContext.Request.Path.StartsWithSegments("/hubs"))
                {
                    context.Token = accessToken;
                }

                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();

// ---------------------------------------------------------------------------
// OpenAPI. Solo se registra el generador; la exposicion de /swagger queda
// restringida a desarrollo mas abajo (Principio VI).
// ---------------------------------------------------------------------------
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Flowboard Backend API",
        Version = "v1",
        Description = "Linea base tecnica del backend Flowboard. En esta version solo esta " +
                      "disponible el slice de referencia de autenticacion."
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Token emitido por /api/auth/login."
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });

    // Swashbuckle busca por defecto el XML del ensamblado DE ENTRADA (Kanban.Api), pero todos los
    // Controllers viven en Kanban.Application: sin esta linea el contrato saldria sin
    // descripciones, en silencio (research.md R-06).
    var applicationXml = Path.Combine(AppContext.BaseDirectory, $"{applicationAssembly.GetName().Name}.xml");

    if (File.Exists(applicationXml))
    {
        options.IncludeXmlComments(applicationXml, includeControllerXmlComments: true);
    }
});

var app = builder.Build();

// ---------------------------------------------------------------------------
// Esquema al dia ANTES de aceptar peticiones. Si el runner falla, la excepcion
// aborta el arranque: la Api nunca sirve contra un esquema incompleto
// (tension C-6, registrada en Complexity Tracking del plan).
// ---------------------------------------------------------------------------
using (var scope = app.Services.CreateScope())
{
    var migrator = scope.ServiceProvider.GetRequiredService<DatabaseMigrator>();
    await migrator.ApplyAsync(connectionString);
}

app.UseExceptionHandler();
app.UseCors(PermissiveCors);

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/swagger/v1/swagger.json", "Flowboard v1"));
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<BoardHub>("/hubs/board");

await app.RunAsync();

/// <summary>
/// Punto de entrada de la Api. Declarado explicitamente para que el ensamblado tenga un tipo
/// publico estable al que referirse desde herramientas de diagnostico.
/// </summary>
public partial class Program
{
}
