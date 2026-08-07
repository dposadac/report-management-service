using Xunit;

namespace Kanban.Application.Tests.Features.Reports.GenerateReport;

/// <summary>
/// Validator tests for GenerateReportCommand using TDD (Test-First Discipline).
/// T017: Validator rejects invalid reportType with Spanish error message (Gherkin naming + AAA).
/// </summary>
public class GenerateReportValidatorTests
{
    /// <summary>
    /// T017: Given invalid reportType (not 0 or 1), When validator checks, Then reject with Spanish message.
    /// </summary>
    [Fact]
    public void Given_InvalidReportType_When_ValidatorChecksInput_Then_RejectsWithValidationError()
    {
        // Arrange: Setup test data
        _ = Guid.NewGuid(); // projectId
        _ = 99; // invalidReportType (not 0 or 1)

        // Act: TODO implement GenerateReportValidator and validate command

        // Assert: TODO verify validation fails with Spanish error message
        throw new NotImplementedException("GenerateReportValidator not yet implemented - RED test");
    }
}
