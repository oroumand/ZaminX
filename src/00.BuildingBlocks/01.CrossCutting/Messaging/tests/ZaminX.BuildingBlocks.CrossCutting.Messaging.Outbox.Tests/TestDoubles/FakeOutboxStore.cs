using ZaminX.BuildingBlocks.CrossCutting.Messaging.Outbox.Contracts;
using ZaminX.BuildingBlocks.CrossCutting.Messaging.Outbox.Models;

namespace ZaminX.BuildingBlocks.CrossCutting.Messaging.Outbox.Tests.TestDoubles;

internal sealed class FakeOutboxStore : IOutboxStore
{
    public List<EventOutbox> Claimable { get; } = [];
    public List<long> Published { get; } = [];
    public List<FailureRecord> Failed { get; } = [];
    public string? LastClaimWorkerId { get; private set; }

    public Task<IReadOnlyList<EventOutbox>> ClaimAsync(string workerId, int batchSize, DateTimeOffset now,
        TimeSpan lease, CancellationToken cancellationToken = default)
    {
        LastClaimWorkerId = workerId;
        return Task.FromResult<IReadOnlyList<EventOutbox>>(Claimable.Take(batchSize).ToList());
    }

    public Task MarkPublishedAsync(long id, string workerId, DateTimeOffset now,
        CancellationToken cancellationToken = default)
    {
        Published.Add(id);
        return Task.CompletedTask;
    }

    public Task MarkFailedAsync(long id, string workerId, string failureCode, DateTimeOffset now,
        DateTimeOffset? nextAttemptAtUtc, bool terminal, CancellationToken cancellationToken = default)
    {
        Failed.Add(new FailureRecord(id, failureCode, terminal, nextAttemptAtUtc));
        return Task.CompletedTask;
    }

    internal sealed record FailureRecord(long Id, string Code, bool Terminal, DateTimeOffset? NextAttemptAtUtc);
}
