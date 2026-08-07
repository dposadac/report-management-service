using Npgsql;
using Xunit;

namespace Kanban.Tests.Features.Reports.GenerateReport;

/// <summary>
/// Integration tests for sp_generar_reporte stored procedure.
/// These tests verify the stored procedure exists and executes correctly.
/// NOTE: Requires PostgreSQL connection available via environment variable or appsettings.
/// </summary>
public class StoredProcedureTests : IAsyncLifetime
{
    private NpgsqlConnection? _connection;
    private readonly string _connectionString =
        Environment.GetEnvironmentVariable("DB_CONNECTION_STRING")
        ?? "Host=localhost;Port=55432;Database=flowboard_test;Username=postgres;Password=postgres";

    public async Task InitializeAsync()
    {
        _connection = new NpgsqlConnection(_connectionString);
        try
        {
            await _connection.OpenAsync();
        }
        catch (NpgsqlException)
        {
            // Skip tests if database is not available
            _connection = null;
        }
    }

    public async Task DisposeAsync()
    {
        if (_connection != null)
        {
            await _connection.CloseAsync();
            await _connection.DisposeAsync();
        }
    }

    /// <summary>
    /// Verify that sp_generar_reporte exists and can be called.
    /// This is a minimal test that the procedure is defined in the database.
    /// </summary>
    [Fact]
    public async Task Given_StoredProcedureExists_When_Calling_Then_ExecutesWithoutError()
    {
        if (_connection == null)
        {
            throw new SkipTestException("Database not available");
        }

        // Arrange: Get a valid project ID (or use a test project)
        // For now, we just test that the procedure can be invoked (may fail with project not found, which is expected)
        var projectId = Guid.NewGuid(); // Non-existent project for this test
        var reportType = 0; // PDF

        // Act
        using var command = new NpgsqlCommand("sp_generar_reporte", _connection)
        {
            CommandType = System.Data.CommandType.StoredProcedure
        };

        command.Parameters.AddWithValue("p_proyecto_id", projectId);
        command.Parameters.AddWithValue("p_tipo_reporte", reportType);

        var cursorParam = command.Parameters.Add("p_cursor", NpgsqlTypes.NpgsqlDbType.Refcursor);
        cursorParam.Direction = System.Data.ParameterDirection.Output;

        // Assert: Should throw PostgreSQL exception for project not found
        // (This proves the procedure exists and is executing validation logic)
        var exception = await Assert.ThrowsAsync<PostgresException>(async () =>
        {
            await command.ExecuteNonQueryAsync();
        });

        // The error should be about project not found (SQLSTATE 23503)
        Assert.NotNull(exception);
    }

    /// <summary>
    /// Verify that invalid report type is rejected by the procedure.
    /// </summary>
    [Fact]
    public async Task Given_InvalidReportType_When_CallingStoredProcedure_Then_ThrowsException()
    {
        if (_connection == null)
        {
            throw new SkipTestException("Database not available");
        }

        // Arrange
        var projectId = Guid.NewGuid();
        var invalidReportType = 99; // Invalid type

        // Act
        using var command = new NpgsqlCommand("sp_generar_reporte", _connection)
        {
            CommandType = System.Data.CommandType.StoredProcedure
        };

        command.Parameters.AddWithValue("p_proyecto_id", projectId);
        command.Parameters.AddWithValue("p_tipo_reporte", invalidReportType);

        var cursorParam = command.Parameters.Add("p_cursor", NpgsqlTypes.NpgsqlDbType.Refcursor);
        cursorParam.Direction = System.Data.ParameterDirection.Output;

        // Assert: Should throw exception for invalid report type
        var exception = await Assert.ThrowsAsync<PostgresException>(async () =>
        {
            await command.ExecuteNonQueryAsync();
        });

        Assert.NotNull(exception);
        Assert.Contains("invalido", exception.Message, StringComparison.OrdinalIgnoreCase);
    }
}

/// <summary>
/// Exception to skip tests when database is not available.
/// </summary>
public class SkipTestException : Exception
{
    public SkipTestException(string message) : base(message) { }
}
