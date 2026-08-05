using System.Text.Json;
using Kanban.Application.Contracts;
using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Kanban.Application.Features.Reports.GenerateReport;

/// <summary>
/// Handler for GenerateReportCommand using CQRS pattern (Principle II).
/// Invokes stored procedure via Npgsql (no EF Core), applies Strategy pattern for exporters.
/// Supports idempotency with 24-hour TTL via IIdempotencyService.
/// </summary>
public class GenerateReportHandler : IRequestHandler<GenerateReportCommand, GenerateReportResponse>
{
    private readonly string _connectionString;
    private readonly IEnumerable<IReportExporter> _exporters;
    private readonly IIdempotencyService _idempotencyService;
    private readonly ILogger<GenerateReportHandler> _logger;

    /// <summary>
    /// Initializes a new instance of the GenerateReportHandler class.
    /// </summary>
    /// <param name="configuration">Application configuration for database connection string.</param>
    /// <param name="exporters">Collection of report exporters implementing Strategy pattern.</param>
    /// <param name="idempotencyService">Service for 24-hour request deduplication.</param>
    /// <param name="logger">Logger instance for handler operations.</param>
    public GenerateReportHandler(IConfiguration configuration, IEnumerable<IReportExporter> exporters, IIdempotencyService idempotencyService, ILogger<GenerateReportHandler> logger)
    {
        _connectionString = configuration.GetConnectionString("Postgres")
            ?? throw new InvalidOperationException("Connection string 'Postgres' not found.");
        _exporters = exporters;
        _idempotencyService = idempotencyService;
        _logger = logger;
    }

    /// <inheritdoc/>
    public async Task<GenerateReportResponse> Handle(GenerateReportCommand request, CancellationToken cancellationToken)
    {
        try
        {
            // Check idempotency cache before generating report (T043)
            if (!string.IsNullOrEmpty(request.IdempotencyKey))
            {
                var cachedFileBytes = await _idempotencyService.GetCachedResultAsync(request.IdempotencyKey, request.ProjectId, request.ReportType);
                if (cachedFileBytes != null)
                {
                    _logger.LogInformation("Returning cached report for project {ProjectId} with Idempotency-Key", request.ProjectId);
                    return GetResponseFromFileBytes(cachedFileBytes, request.ReportType, request.ProjectId);
                }
            }

            // Fetch report data from stored procedure via Npgsql (no EF Core, no .NET transaction wrapper)
            var reportData = await FetchReportDataAsync(request.ProjectId, cancellationToken);

            // Select exporter using Strategy pattern
            var exporter = _exporters.FirstOrDefault(e => e.SupportedType == (ReportType)request.ReportType)
                ?? throw new InvalidOperationException($"No exporter found for report type {request.ReportType}");

            _logger.LogInformation("Generating report for project {ProjectId} in format {ReportType}", request.ProjectId, exporter.SupportedType);

            // Export data to file bytes
            var fileBytes = await exporter.ExportAsync(reportData);

            // Store in idempotency cache if key provided (T043)
            if (!string.IsNullOrEmpty(request.IdempotencyKey))
            {
                await _idempotencyService.StoreResultAsync(request.IdempotencyKey, request.ProjectId, request.ReportType, fileBytes);
            }

            return new GenerateReportResponse
            {
                FileBytes = fileBytes,
                ContentType = exporter.ContentType,
                FileName = $"reporte-proyecto-{request.ProjectId}.{exporter.FileExtension}"
            };
        }
        catch (PostgresException ex) when (ex.Message.Contains("no encontrado", StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogWarning("Project {ProjectId} not found for report generation", request.ProjectId);
            throw new InvalidOperationException("No se encontro el proyecto solicitado.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating report for project {ProjectId}", request.ProjectId);
            throw;
        }
    }

    /// <summary>
    /// Constructs a GenerateReportResponse from cached file bytes and report metadata.
    /// </summary>
    private GenerateReportResponse GetResponseFromFileBytes(byte[] fileBytes, int reportType, Guid projectId)
    {
        var exporter = _exporters.FirstOrDefault(e => e.SupportedType == (ReportType)reportType)
            ?? throw new InvalidOperationException($"No exporter found for report type {reportType}");

        return new GenerateReportResponse
        {
            FileBytes = fileBytes,
            ContentType = exporter.ContentType,
            FileName = $"reporte-proyecto-{projectId}.{exporter.FileExtension}"
        };
    }

    /// <summary>
    /// Fetches report data from the stored procedure via Npgsql (no transaction wrapper).
    /// </summary>
    private async Task<ReporteProyectoDto> FetchReportDataAsync(Guid projectId, CancellationToken cancellationToken)
    {
        // Open connection without wrapping in .NET transaction
        // (stored procedure manages its own COMMIT/ROLLBACK)
        using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        using var command = new NpgsqlCommand("sp_generar_reporte", connection)
        {
            CommandType = System.Data.CommandType.StoredProcedure,
            CommandTimeout = 30
        };

        // Add parameters
        command.Parameters.AddWithValue("p_proyecto_id", projectId);
        command.Parameters.AddWithValue("p_tipo_reporte", 0); // Type is determined by handler request, not procedure
        command.Parameters.AddWithValue("p_usuario_id", DBNull.Value); // TODO: Get from current user context

        var cursorParam = command.Parameters.Add("p_cursor", NpgsqlTypes.NpgsqlDbType.Refcursor);
        cursorParam.Direction = System.Data.ParameterDirection.Output;

        // Execute procedure (this opens the cursor and returns results)
        await command.ExecuteNonQueryAsync(cancellationToken);

        // Fetch cursor results
        var cursorName = (string?)cursorParam.Value;
        if (string.IsNullOrEmpty(cursorName))
        {
            throw new InvalidOperationException("Stored procedure did not return a valid cursor.");
        }

        // Read data from cursor and parse as ReporteProyectoDto
        using var fetchCommand = new NpgsqlCommand($"FETCH ALL FROM \"{cursorName}\"", connection);
        using var reader = await fetchCommand.ExecuteReaderAsync(cancellationToken);

        if (!await reader.ReadAsync(cancellationToken))
        {
            throw new InvalidOperationException("No data returned from stored procedure cursor.");
        }

        // Parse row into ReporteProyectoDto
        var reportData = new ReporteProyectoDto
        {
            ProjectId = reader["proyecto_id"]?.ToString() ?? string.Empty,
            ProjectName = reader["project_name"]?.ToString() ?? string.Empty,
            CreatedBy = reader["creado_por"]?.ToString() ?? string.Empty,
            CreatedAt = reader.GetDateTime(reader.GetOrdinal("creado_en")),
            TotalTasks = reader.GetInt32(reader.GetOrdinal("total_tareas")),
        };

        // Parse tasks JSON array
        var tasksJson = reader["tasks"]?.ToString();
        if (!string.IsNullOrEmpty(tasksJson) && tasksJson != "[]")
        {
            try
            {
                var tasks = JsonSerializer.Deserialize<List<ReportTaskDto>>(tasksJson);
                reportData.Tasks = tasks ?? new();
            }
            catch (JsonException ex)
            {
                _logger.LogWarning(ex, "Failed to parse tasks JSON for project {ProjectId}", projectId);
                reportData.Tasks = new();
            }
        }

        // Close cursor
        using var closeCommand = new NpgsqlCommand($"CLOSE \"{cursorName}\"", connection);
        await closeCommand.ExecuteNonQueryAsync(cancellationToken);

        return reportData;
    }
}
