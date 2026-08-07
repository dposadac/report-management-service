namespace Kanban.Application.Contracts;

/// <summary>
/// Service for managing idempotency keys with 24-hour TTL.
/// Prevents duplicate processing of identical requests.
/// </summary>
public interface IIdempotencyService
{
    /// <summary>
    /// Checks if an idempotency key has been processed and returns cached result if valid.
    /// </summary>
    /// <param name="idempotencyKey">The client-provided idempotency key.</param>
    /// <param name="projectId">Project ID from the request.</param>
    /// <param name="reportType">Report type from the request.</param>
    /// <returns>Cached file bytes if found and valid; null if not found or expired.</returns>
    Task<byte[]?> GetCachedResultAsync(string idempotencyKey, Guid projectId, int reportType);

    /// <summary>
    /// Stores the result of an idempotent operation for future cache hits.
    /// </summary>
    /// <param name="idempotencyKey">The client-provided idempotency key.</param>
    /// <param name="projectId">Project ID from the request.</param>
    /// <param name="reportType">Report type from the request.</param>
    /// <param name="fileBytes">The generated file bytes to cache.</param>
    /// <returns>True if stored successfully; false if conflict detected (different projectId/reportType).</returns>
    Task<bool> StoreResultAsync(string idempotencyKey, Guid projectId, int reportType, byte[] fileBytes);
}
