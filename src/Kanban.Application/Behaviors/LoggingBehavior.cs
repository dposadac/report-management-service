using MediatR;
using Microsoft.Extensions.Logging;

namespace Kanban.Application.Behaviors;

/// <summary>
/// Registra el inicio y el fin de cada request del pipeline.
/// PROHIBIDO volcar el contenido del request: <c>LoginCommand</c> transporta una contrasena en claro
/// y serializarla al log seria una fuga de credenciales (research.md R-01). Solo se registra el
/// NOMBRE del request y el desenlace.
/// </summary>
/// <typeparam name="TRequest">Command o Query interceptado.</typeparam>
/// <typeparam name="TResponse">Resultado del request.</typeparam>
public sealed class LoggingBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly ILogger<LoggingBehavior<TRequest, TResponse>> _logger;

    public LoggingBehavior(ILogger<LoggingBehavior<TRequest, TResponse>> logger)
    {
        _logger = logger;
    }

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var requestName = typeof(TRequest).Name;

        _logger.LogInformation("Procesando {RequestName}", requestName);

        try
        {
            var response = await next().ConfigureAwait(false);
            _logger.LogInformation("{RequestName} completado", requestName);
            return response;
        }
        catch (Exception exception)
        {
            _logger.LogWarning(
                "{RequestName} termino con {ExceptionType}",
                requestName,
                exception.GetType().Name);
            throw;
        }
    }
}
