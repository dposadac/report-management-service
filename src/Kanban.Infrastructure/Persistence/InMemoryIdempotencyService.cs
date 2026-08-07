using System.Collections.Concurrent;
using Kanban.Application.Contracts;

namespace Kanban.Infrastructure.Persistence;

/// <summary>
/// In-memory implementation of idempotency service with 24-hour TTL.
/// For production, replace with Redis or database-backed implementation.
/// </summary>
public class InMemoryIdempotencyService : IIdempotencyService
{
    private const int TtlHours = 24;
    private readonly ConcurrentDictionary<string, IdempotencyEntry> _cache = new();

    /// <inheritdoc/>
    public async Task<byte[]?> GetCachedResultAsync(string idempotencyKey, Guid projectId, int reportType)
    {
        if (string.IsNullOrEmpty(idempotencyKey))
        {
            return null;
        }

        if (!_cache.TryGetValue(idempotencyKey, out var entry))
        {
            return null;
        }

        // Check if expired
        if (DateTime.UtcNow > entry.ExpiresAt)
        {
            _cache.TryRemove(idempotencyKey, out _);
            return null;
        }

        // Check for conflict: same key, different projectId or reportType
        if (entry.ProjectId != projectId || entry.ReportType != reportType)
        {
            throw new InvalidOperationException("La Idempotency-Key ya fue utilizada previamente con datos diferentes.");
        }

        return await Task.FromResult(entry.FileBytes);
    }

    /// <inheritdoc/>
    public async Task<bool> StoreResultAsync(string idempotencyKey, Guid projectId, int reportType, byte[] fileBytes)
    {
        if (string.IsNullOrEmpty(idempotencyKey))
        {
            return true; // No idempotency key provided, proceed without caching
        }

        var entry = new IdempotencyEntry
        {
            IdempotencyKey = idempotencyKey,
            ProjectId = projectId,
            ReportType = reportType,
            FileBytes = fileBytes,
            ExpiresAt = DateTime.UtcNow.AddHours(TtlHours)
        };

        // If key already exists, check for conflict
        if (_cache.TryGetValue(idempotencyKey, out var existing))
        {
            if (existing.ProjectId != projectId || existing.ReportType != reportType)
            {
                throw new InvalidOperationException("La Idempotency-Key ya fue utilizada previamente con datos diferentes.");
            }

            // Same key, same data - update expiry
            _cache[idempotencyKey] = entry;
            return true;
        }

        // Add new entry
        _cache.TryAdd(idempotencyKey, entry);
        return true;
    }

    /// <summary>
    /// Internal class representing a cached idempotency entry.
    /// </summary>
    private class IdempotencyEntry
    {
        public string IdempotencyKey { get; set; } = string.Empty;
        public Guid ProjectId { get; set; }
        public int ReportType { get; set; }
        public byte[] FileBytes { get; set; } = Array.Empty<byte>();
        public DateTime ExpiresAt { get; set; }
    }
}
