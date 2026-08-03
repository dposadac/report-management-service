namespace Kanban.Application.Contracts;

/// <summary>
/// Token emitido y el instante en que expira, en UTC.
/// </summary>
/// <param name="Value">Cadena JWT firmada.</param>
/// <param name="ExpiresAt">Momento de expiracion.</param>
public sealed record AccessToken(string Value, DateTimeOffset ExpiresAt);
