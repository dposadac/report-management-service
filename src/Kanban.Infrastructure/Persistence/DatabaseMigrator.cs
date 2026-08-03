using System.Reflection;
using DbUp;
using DbUp.Engine;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Kanban.Infrastructure.Persistence;

/// <summary>
/// Aplica los scripts SQL de <c>db/scripts/</c> en orden estricto usando DbUp (Principio IV).
/// <para>
/// Los scripts viajan EMBEBIDOS en este ensamblado, asi que el contenedor de la Api es
/// autosuficiente y no depende de montar la carpeta <c>db/</c> como volumen (research.md R-09).
/// </para>
/// <para>
/// La tabla diario <c>SchemaVersions</c> hace la operacion idempotente: reiniciar el contenedor sin
/// borrar el volumen no reaplica nada ni duplica la semilla. Los huecos 0002-0004 reservados para
/// las HUs del tablero no le afectan, porque el orden es alfabetico por nombre de recurso.
/// </para>
/// </summary>
public sealed class DatabaseMigrator
{
    private readonly ILogger<DatabaseMigrator> _logger;

    public DatabaseMigrator(ILogger<DatabaseMigrator> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Espera a que PostgreSQL acepte conexiones y aplica los scripts pendientes.
    /// </summary>
    /// <param name="connectionString">Cadena de conexion a PostgreSQL.</param>
    /// <param name="maxAttempts">Intentos maximos de conexion antes de rendirse.</param>
    /// <param name="delayBetweenAttempts">Espera entre intentos.</param>
    /// <param name="cancellationToken">Token de cancelacion.</param>
    /// <exception cref="InvalidOperationException">
    /// Si la base nunca responde o si algun script falla. En ambos casos la Api DEBE abortar el
    /// arranque en vez de servir peticiones contra un esquema incompleto.
    /// </exception>
    /// <returns>Tarea que completa cuando el esquema esta al dia.</returns>
    public async Task ApplyAsync(
        string connectionString,
        int maxAttempts = 10,
        TimeSpan? delayBetweenAttempts = null,
        CancellationToken cancellationToken = default)
    {
        var delay = delayBetweenAttempts ?? TimeSpan.FromSeconds(3);

        await WaitForDatabaseAsync(connectionString, maxAttempts, delay, cancellationToken)
            .ConfigureAwait(false);

        EnsureDatabase.For.PostgresqlDatabase(connectionString);

        var upgrader = DeployChanges.To
            .PostgresqlDatabase(connectionString)
            .WithScriptsEmbeddedInAssembly(Assembly.GetExecutingAssembly())
            .WithTransactionPerScript()

            // IMPRESCINDIBLE: DbUp interpreta $nombre$ como sustitucion de variable, y un hash
            // BCrypt empieza por "$2a$". Sin esto, el script semilla revienta con
            // "Variable 2a has no value defined".
            .WithVariablesDisabled()
            .LogToNowhere()
            .Build();

        DatabaseUpgradeResult result = upgrader.PerformUpgrade();

        if (!result.Successful)
        {
            throw new InvalidOperationException(
                $"Fallo al aplicar los scripts de esquema. Script: {result.ErrorScript?.Name ?? "desconocido"}.",
                result.Error);
        }

        if (result.Scripts.Any())
        {
            foreach (var script in result.Scripts)
            {
                _logger.LogInformation("Script aplicado: {ScriptName}", script.Name);
            }
        }
        else
        {
            _logger.LogInformation("Esquema ya al dia: no habia scripts pendientes");
        }
    }

    private async Task WaitForDatabaseAsync(
        string connectionString,
        int maxAttempts,
        TimeSpan delay,
        CancellationToken cancellationToken)
    {
        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            try
            {
                await using var connection = new NpgsqlConnection(connectionString);
                await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
                _logger.LogInformation("PostgreSQL acepta conexiones (intento {Attempt})", attempt);
                return;
            }
            catch (NpgsqlException)
            {
                if (attempt == maxAttempts)
                {
                    throw new InvalidOperationException(
                        $"PostgreSQL no acepto conexiones tras {maxAttempts} intentos. " +
                        "La Api no arranca sin base de datos.");
                }

                _logger.LogWarning(
                    "PostgreSQL aun no responde (intento {Attempt}/{MaxAttempts}); reintentando",
                    attempt,
                    maxAttempts);

                await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
            }
        }
    }
}
