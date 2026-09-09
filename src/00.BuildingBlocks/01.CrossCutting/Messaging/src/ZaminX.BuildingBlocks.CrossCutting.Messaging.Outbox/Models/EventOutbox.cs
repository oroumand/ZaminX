using ZaminX.BuildingBlocks.Domain.Entities;

namespace ZaminX.BuildingBlocks.CrossCutting.Messaging.Outbox.Models;

/// <summary>
/// A durable record of an integration message captured inside the same transaction as the state change
/// that produced it. The publisher claims, publishes and settles rows through <see cref="Contracts.IOutboxStore"/>.
/// </summary>
public sealed class EventOutbox : Entity<long>
{
    private EventOutbox() { }

    private EventOutbox(Guid eventId, string eventType, int eventVersion, string aggregateType,
        string aggregateId, string payload, DateTimeOffset occurredAtUtc)
    {
        EventId = eventId;
        EventType = eventType;
        EventVersion = eventVersion;
        AggregateType = aggregateType;
        AggregateId = aggregateId;
        Payload = payload;
        OccurredAtUtc = occurredAtUtc.ToUniversalTime();
        Status = OutboxStatus.Pending;
        CreatedAtUtc = OccurredAtUtc;
    }

    public Guid EventId { get; private set; }
    public string EventType { get; private set; } = string.Empty;
    public int EventVersion { get; private set; }
    public string AggregateType { get; private set; } = string.Empty;
    public string AggregateId { get; private set; } = string.Empty;
    public string Payload { get; private set; } = string.Empty;
    public DateTimeOffset OccurredAtUtc { get; private set; }
    public string? CorrelationId { get; private set; }
    public string? CausationId { get; private set; }
    public OutboxStatus Status { get; private set; }
    public int PublishAttemptCount { get; private set; }
    public DateTimeOffset? NextAttemptAtUtc { get; private set; }
    public string? LockedBy { get; private set; }
    public DateTimeOffset? LockedUntilUtc { get; private set; }
    public DateTimeOffset? PublishedAtUtc { get; private set; }
    public string? LastFailureCode { get; private set; }
    public DateTimeOffset? LastFailureAtUtc { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    public static EventOutbox Create(Guid eventId, string eventType, int eventVersion, string aggregateType,
        string aggregateId, string payload, DateTimeOffset occurredAtUtc,
        string? correlationId = null, string? causationId = null)
    {
        if (eventId == Guid.Empty) throw new ArgumentException("EventId is required.", nameof(eventId));
        if (eventVersion <= 0) throw new ArgumentOutOfRangeException(nameof(eventVersion));
        if (string.IsNullOrWhiteSpace(eventType) || string.IsNullOrWhiteSpace(aggregateType)
            || string.IsNullOrWhiteSpace(aggregateId) || string.IsNullOrWhiteSpace(payload))
            throw new ArgumentException("Outbox contract values are required.");
        var item = new EventOutbox(eventId, eventType.Trim(), eventVersion, aggregateType.Trim(),
            aggregateId.Trim(), payload, occurredAtUtc);
        item.CorrelationId = correlationId;
        item.CausationId = causationId;
        return item;
    }

    public void Claim(string workerId, DateTimeOffset now, TimeSpan lease)
    {
        if (string.IsNullOrWhiteSpace(workerId) || lease <= TimeSpan.Zero)
            throw new ArgumentException("A worker and positive lease are required.");
        if (Status == OutboxStatus.Published || Status == OutboxStatus.PublishFailed
            || NextAttemptAtUtc > now || (Status == OutboxStatus.Publishing && LockedUntilUtc > now))
            throw new InvalidOperationException("OUTBOX_NOT_CLAIMABLE");
        Status = OutboxStatus.Publishing;
        LockedBy = workerId;
        LockedUntilUtc = now.ToUniversalTime().Add(lease);
    }

    public void MarkFailure(string code, DateTimeOffset failedAtUtc, DateTimeOffset? nextAttemptAtUtc,
        bool terminal = false)
    {
        EnsurePublishing();
        if (string.IsNullOrWhiteSpace(code)) throw new ArgumentException("Failure code is required.", nameof(code));
        PublishAttemptCount = checked(PublishAttemptCount + 1);
        Status = terminal ? OutboxStatus.PublishFailed : OutboxStatus.Pending;
        LastFailureCode = code.Trim();
        LastFailureAtUtc = failedAtUtc.ToUniversalTime();
        NextAttemptAtUtc = terminal ? null : nextAttemptAtUtc?.ToUniversalTime();
        ReleaseLease();
    }

    public void MarkPublished(DateTimeOffset publishedAtUtc)
    {
        EnsurePublishing();
        Status = OutboxStatus.Published;
        PublishedAtUtc = publishedAtUtc.ToUniversalTime();
        NextAttemptAtUtc = null;
        ReleaseLease();
    }

    private void EnsurePublishing()
    {
        if (Status != OutboxStatus.Publishing) throw new InvalidOperationException("OUTBOX_NOT_PUBLISHING");
    }

    private void ReleaseLease()
    {
        LockedBy = null;
        LockedUntilUtc = null;
    }
}
