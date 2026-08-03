using FluentValidation;
using MediatR;

namespace Kanban.Application.Behaviors;

/// <summary>
/// Ejecuta los <see cref="IValidator{T}"/> del request ANTES de llegar al Handler (Principio III).
/// Si alguno falla, lanza <see cref="ValidationException"/> y el Handler nunca se invoca: ningun
/// Handler puede ejecutarse con datos invalidos, sin depender de que su autor lo recuerde.
/// </summary>
/// <typeparam name="TRequest">Command o Query interceptado.</typeparam>
/// <typeparam name="TResponse">Resultado del request.</typeparam>
public sealed class ValidationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly IEnumerable<IValidator<TRequest>> _validators;

    public ValidationBehavior(IEnumerable<IValidator<TRequest>> validators)
    {
        _validators = validators;
    }

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (!_validators.Any())
        {
            return await next().ConfigureAwait(false);
        }

        var context = new ValidationContext<TRequest>(request);

        var results = await Task.WhenAll(
            _validators.Select(validator => validator.ValidateAsync(context, cancellationToken)))
            .ConfigureAwait(false);

        var failures = results
            .SelectMany(result => result.Errors)
            .Where(failure => failure is not null)
            .ToList();

        if (failures.Count > 0)
        {
            throw new ValidationException(failures);
        }

        return await next().ConfigureAwait(false);
    }
}
