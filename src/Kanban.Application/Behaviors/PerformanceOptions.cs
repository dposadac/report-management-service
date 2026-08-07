namespace Kanban.Application.Behaviors;

/// <summary>
/// Configuracion de <see cref="PerformanceBehavior{TRequest,TResponse}"/>, seccion
/// <c>Performance</c> de appsettings.
/// </summary>
public sealed class PerformanceOptions
{
    public const string SectionName = "Performance";

    public int SlowRequestThresholdMs { get; set; } = 500;
}
