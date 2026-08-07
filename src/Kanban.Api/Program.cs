using FluentValidation;
using Kanban.Api;
using Kanban.Application.Behaviors;
using Kanban.Application.Contracts;
using Kanban.Application.Features.Reports.GenerateReport;
using Kanban.Infrastructure.Persistence;
using Kanban.Infrastructure.Reports;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<PerformanceOptions>(
    builder.Configuration.GetSection(PerformanceOptions.SectionName));

var connectionString = builder.Configuration.GetConnectionString("Postgres")
    ?? throw new InvalidOperationException(
        "Falta la cadena de conexion 'Postgres'. Definala con ConnectionStrings__Postgres.");

builder.Services.AddDbContext<KanbanDbContext>((provider, options) =>
{
    options.UseNpgsql(connectionString);
});

builder.Services.AddScoped<IKanbanDbContext>(provider => provider.GetRequiredService<KanbanDbContext>());

AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

builder.Services.AddScoped<IReportExporter, PdfReportExporter>();
builder.Services.AddScoped<IReportExporter, ExcelReportExporter>();

builder.Services.AddSingleton<IIdempotencyService, InMemoryIdempotencyService>();

var applicationAssembly = typeof(GenerateReportCommand).Assembly;

builder.Services.AddMediatR(configuration =>
{
    configuration.RegisterServicesFromAssembly(applicationAssembly);
    configuration.AddOpenBehavior(typeof(LoggingBehavior<,>));
    configuration.AddOpenBehavior(typeof(PerformanceBehavior<,>));
    configuration.AddOpenBehavior(typeof(ValidationBehavior<,>));
});

builder.Services.AddValidatorsFromAssembly(applicationAssembly);
builder.Services.AddControllers().AddApplicationPart(applicationAssembly);
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddProblemDetails();

const string PermissiveCors = "flowboard-permissive";

builder.Services.AddCors(options => options.AddPolicy(
    PermissiveCors,
    policy => policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader()));

builder.Services.AddAuthentication("Bearer")
    .AddScheme<BearerAuthenticationSchemeOptions, BearerAuthenticationHandler>("Bearer", null);

builder.Services.AddAuthorization();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Flowboard Backend API",
        Version = "v1",
        Description = "API para generacion de reportes en PDF y Excel de proyectos Flowboard. " +
                      "Requiere autenticacion JWT Bearer en el header Authorization."
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Token JWT emitido por autenticacion. Proporcione el token sin el prefijo 'Bearer '."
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

    var applicationXml = Path.Combine(AppContext.BaseDirectory, $"{applicationAssembly.GetName().Name}.xml");

    if (File.Exists(applicationXml))
    {
        options.IncludeXmlComments(applicationXml, includeControllerXmlComments: true);
    }
});

var app = builder.Build();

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

await app.RunAsync();

public partial class Program
{
}
