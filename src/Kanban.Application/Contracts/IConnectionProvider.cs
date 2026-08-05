namespace Kanban.Application.Contracts;

/// <summary>
/// Provides database connection for low-level Npgsql access when EF Core is not suitable.
/// Implementations obtain the connection from the configured DbContext.
/// </summary>
public interface IConnectionProvider
{
    /// <summary>
    /// Gets the database connection string for Npgsql direct access.
    /// </summary>
    /// <returns>The PostgreSQL connection string.</returns>
    string GetConnectionString();
}
