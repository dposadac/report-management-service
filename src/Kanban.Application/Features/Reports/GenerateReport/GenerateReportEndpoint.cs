using Kanban.Application.Contracts;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Kanban.Application.Features.Reports.GenerateReport;

/// <summary>
/// Endpoint for generating project reports in PDF or Excel format.
/// Thin layer: maps HTTP request to command, delegates to handler via MediatR.
/// Requires valid JWT Bearer token in Authorization header.
/// </summary>
[ApiController]
[Route("api/reports")]
[Authorize]
public class GenerateReportEndpoint : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the GenerateReportEndpoint class.
    /// </summary>
    /// <param name="mediator">MediatR mediator for sending commands to handlers.</param>
    public GenerateReportEndpoint(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Generates and returns a project report in PDF or Excel format.
    /// Requires valid JWT Bearer token in Authorization header.
    /// Supports request deduplication with Idempotency-Key header (24-hour TTL).
    /// </summary>
    /// <param name="command">Report generation request containing projectId and reportType.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>
    /// 200 OK with binary file content (PDF or Excel).
    /// 400 Bad Request if validation fails.
    /// 401 Unauthorized if Bearer token is missing or invalid.
    /// 404 Not Found if project does not exist.
    /// 409 Conflict if Idempotency-Key was used with different request data.
    /// </returns>
    [HttpPost]
    [ProducesResponseType(typeof(FileStreamResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> GenerateReport(
        [FromBody] GenerateReportCommand command,
        CancellationToken cancellationToken)
    {
        try
        {
            // Extract Idempotency-Key from request headers (T043)
            if (HttpContext.Request.Headers.TryGetValue("Idempotency-Key", out var idempotencyKey))
            {
                command.IdempotencyKey = idempotencyKey.ToString();
            }

            var result = await _mediator.Send(command, cancellationToken);

            return File(
                fileContents: result.FileBytes,
                contentType: result.ContentType,
                fileDownloadName: result.FileName);
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("proyecto solicitado", StringComparison.OrdinalIgnoreCase))
        {
            return NotFound(new ProblemDetails
            {
                Title = "Not Found",
                Detail = "No se encontro el proyecto solicitado.",
                Status = StatusCodes.Status404NotFound
            });
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("Idempotency-Key", StringComparison.OrdinalIgnoreCase))
        {
            return Conflict(new ProblemDetails
            {
                Title = "Conflict",
                Detail = "La Idempotency-Key ya fue utilizada previamente con datos diferentes.",
                Status = StatusCodes.Status409Conflict
            });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Bad Request",
                Detail = ex.Message,
                Status = StatusCodes.Status400BadRequest
            });
        }
    }
}
