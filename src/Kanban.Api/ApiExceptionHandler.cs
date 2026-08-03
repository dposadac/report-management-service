using FluentValidation;
using Kanban.Domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Kanban.Api;

/// <summary>
/// Traduce las excepciones del dominio y del pipeline a respuestas HTTP.
/// Es middleware puro: no contiene logica de negocio, solo el mapeo excepcion -> codigo, que es
/// responsabilidad de la capa de comunicacion (Principio I).
/// </summary>
public sealed class ApiExceptionHandler : IExceptionHandler
{
    private readonly ILogger<ApiExceptionHandler> _logger;

    /// <summary>
    /// Crea el manejador con su registro de eventos.
    /// </summary>
    /// <param name="logger">Registro de diagnostico.</param>
    public ApiExceptionHandler(ILogger<ApiExceptionHandler> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Intenta convertir la excepcion en una respuesta HTTP conocida.
    /// </summary>
    /// <param name="httpContext">Contexto de la peticion.</param>
    /// <param name="exception">Excepcion capturada.</param>
    /// <param name="cancellationToken">Token de cancelacion.</param>
    /// <returns><c>true</c> si la excepcion fue manejada.</returns>
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(httpContext);

        switch (exception)
        {
            case ValidationException validationException:
                await WriteValidationProblemAsync(httpContext, validationException, cancellationToken)
                    .ConfigureAwait(false);
                return true;

            case InvalidCredentialsException:
                // Sin detalle adicional: la respuesta es identica para correo inexistente y para
                // contrasena incorrecta (FR-006).
                await WriteProblemAsync(
                    httpContext,
                    StatusCodes.Status401Unauthorized,
                    "Credenciales invalidas",
                    InvalidCredentialsException.GenericMessage,
                    cancellationToken).ConfigureAwait(false);
                return true;

            default:
                _logger.LogError(exception, "Excepcion no controlada");
                return false;
        }
    }

    private static async Task WriteValidationProblemAsync(
        HttpContext httpContext,
        ValidationException exception,
        CancellationToken cancellationToken)
    {
        var errors = exception.Errors
            .GroupBy(failure => failure.PropertyName)
            .ToDictionary(
                group => group.Key,
                group => group.Select(failure => failure.ErrorMessage).ToArray());

        var problem = new ValidationProblemDetails(errors)
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Los datos enviados no son validos"
        };

        httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
        await httpContext.Response.WriteAsJsonAsync(
            problem,
            problem.GetType(),
            options: null,
            contentType: "application/problem+json",
            cancellationToken).ConfigureAwait(false);
    }

    private static async Task WriteProblemAsync(
        HttpContext httpContext,
        int statusCode,
        string title,
        string detail,
        CancellationToken cancellationToken)
    {
        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail
        };

        httpContext.Response.StatusCode = statusCode;
        await httpContext.Response.WriteAsJsonAsync(
            problem,
            problem.GetType(),
            options: null,
            contentType: "application/problem+json",
            cancellationToken).ConfigureAwait(false);
    }
}
