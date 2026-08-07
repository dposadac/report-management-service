using System.Data;
using Kanban.Application.Contracts;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Kanban.Application.Features.Reports.GenerateReport;

/// <summary>
/// Handler for GenerateReportCommand using CQRS pattern (Principle II).
/// Invokes stored procedure via Npgsql with connection from IKanbanDbContext.
/// Supports idempotency with 24-hour TTL via IIdempotencyService.
/// </summary>
public class GenerateReportHandler : IRequestHandler<GenerateReportCommand, GenerateReportResponse>
{
    private readonly IKanbanDbContext _dbContext;
    private readonly IEnumerable<IReportExporter> _exporters;
    private readonly IIdempotencyService _idempotencyService;
    private readonly ILogger<GenerateReportHandler> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="GenerateReportHandler"/> class.
    /// </summary>
    /// <param name="dbContext">The database context.</param>
    /// <param name="exporters">The collection of report exporters.</param>
    /// <param name="idempotencyService">The idempotency service.</param>
    /// <param name="logger">The logger instance.</param>
    public GenerateReportHandler(IKanbanDbContext dbContext, IEnumerable<IReportExporter> exporters, IIdempotencyService idempotencyService, ILogger<GenerateReportHandler> logger)
    {
        _dbContext = dbContext;
        _exporters = exporters;
        _idempotencyService = idempotencyService;
        _logger = logger;
    }

    /// <inheritdoc/>
    public async Task<GenerateReportResponse> Handle(GenerateReportCommand request, CancellationToken cancellationToken)
    {
        try
        {
            if (!string.IsNullOrEmpty(request.IdempotencyKey))
            {
                var cachedFileBytes = await _idempotencyService.GetCachedResultAsync(request.IdempotencyKey, request.ProjectId, request.ReportType);
                if (cachedFileBytes != null)
                {
                    _logger.LogInformation("Returning cached report for project {ProjectId} with Idempotency-Key", request.ProjectId);
                    return GetResponseFromFileBytes(cachedFileBytes, request.ReportType, request.ProjectId);
                }
            }

            var reportData = await FetchReportDataAsync(request.ProjectId, cancellationToken);

            var exporter = _exporters.FirstOrDefault(e => e.SupportedType == (ReportType)request.ReportType)
                ?? throw new InvalidOperationException($"No exporter found for report type {request.ReportType}");

            _logger.LogInformation("Generating report for project {ProjectId} in format {ReportType}", request.ProjectId, exporter.SupportedType);

            var fileBytes = await exporter.ExportAsync(reportData);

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

    private static int MapPriorityName(string? priorityName) => priorityName?.ToLower() switch
    {
        "low" => 1,
        "medium" => 2,
        "high" => 3,
        "urgent" => 4,
        _ => 1
    };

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

    private async Task<ReporteProyectoDto> FetchReportDataAsync(Guid projectId, CancellationToken cancellationToken)
    {
        using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var project = await _dbContext.Projects
                .AsNoTracking()
                .Where(p => p.Id == projectId)
                .Include(p => p.Columns)
                    .ThenInclude(c => c.Tasks)
                        .ThenInclude(t => t.User)
                .Include(p => p.Columns)
                    .ThenInclude(c => c.Tasks)
                        .ThenInclude(t => t.Priority)
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new InvalidOperationException("Project not found.");

            await transaction.CommitAsync(cancellationToken);

            var allTasks = project.Columns
                .SelectMany(c => c.Tasks)
                .OrderByDescending(t => t.CreatedAt)
                .ToList();

            var reportData = new ReporteProyectoDto
            {
                ProjectId = project.Id.ToString(),
                ProjectName = project.Name,
                CreatedBy = "N/A",
                CreatedAt = project.CreatedAt.DateTime,
                TotalTasks = allTasks.Count,
                Tasks = allTasks
                    .Select(t => new ReportTaskDto
                    {
                        TaskId = t.Id.ToString(),
                        Title = t.Title,
                        Description = t.Description ?? string.Empty,
                        ColumnName = t.Column?.Name ?? "No Column",
                        Priority = MapPriorityName(t.Priority?.Name),
                        AssignedTo = t.User?.Name ?? "Unassigned",
                        CreatedAt = t.CreatedAt.DateTime,
                        UpdatedAt = t.UpdatedAt.DateTime
                    }).ToList()
            };

            return reportData;
        }
        catch (Exception)
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }
}
