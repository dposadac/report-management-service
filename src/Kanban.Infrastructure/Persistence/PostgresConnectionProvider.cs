using Kanban.Application.Contracts;

namespace Kanban.Infrastructure.Persistence;

/// <summary>
/// Provides Postgres connection string from the configured database.
/// Used by handlers that need direct Npgsql access for stored procedures.
/// </summary>
public class PostgresConnectionProvider : IConnectionProvider
{
    private readonly string _connectionString;

    /// <summary>
    /// Initializes a new instance of the PostgresConnectionProvider class.
    /// </summary>
    /// <param name="connectionString">Connection string for PostgreSQL.</param>
    public PostgresConnectionProvider(string connectionString)
    {
        _connectionString = connectionString;
    }

    /// <inheritdoc/>
    public string GetConnectionString()
    {
        return _connectionString;
    }
}
