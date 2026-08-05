using FluentValidation;

namespace Kanban.Application.Features.Reports.GenerateReport;

/// <summary>
/// Validator for GenerateReportCommand using FluentValidation (Principle III).
/// Error messages are in Spanish for end-user clarity.
/// </summary>
public class GenerateReportValidator : AbstractValidator<GenerateReportCommand>
{
    /// <summary>
    /// Initializes a new instance of the GenerateReportValidator class.
    /// </summary>
    public GenerateReportValidator()
    {
        RuleFor(x => x.ProjectId)
            .NotEmpty()
            .WithMessage("El projectId no puede estar vacío.");

        RuleFor(x => x.ReportType)
            .Must(x => x is 0 or 1)
            .WithMessage("El tipo de reporte enviado no es valido. Debe ser 0 (Pdf) o 1 (Excel).");
    }
}
