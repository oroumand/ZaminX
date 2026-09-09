using ZaminX.BuildingBlocks.CrossCutting.Messaging.Outbox.Models;

namespace ZaminX.BuildingBlocks.CrossCutting.Messaging.Outbox.Contracts;

/// <summary>
/// Storage-facing contract for the outbox: lease a batch, then settle each row as published or failed.
/// Implementations are provided per persistence provider.
/// </summary>
public interface IOutboxStore
{
    Task<IReadOnlyList<EventOutbox>> ClaimAsync(string workerId, int batchSize, DateTimeOffset now,
        TimeSpan lease, CancellationToken cancellationToken = default);
    Task MarkPublishedAsync(long id, string workerId, DateTimeOffset now,
        CancellationToken cancellationToken = default);
    Task MarkFailedAsync(long id, string workerId, string failureCode, DateTimeOffset now,
        DateTimeOffset? nextAttemptAtUtc, bool terminal, CancellationToken cancellationToken = default);
}
