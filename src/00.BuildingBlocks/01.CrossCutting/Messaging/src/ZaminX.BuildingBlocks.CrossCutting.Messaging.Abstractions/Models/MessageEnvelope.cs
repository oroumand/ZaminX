using System.Text.Json;

namespace ZaminX.BuildingBlocks.CrossCutting.Messaging.Abstractions.Models;

/// <summary>
/// The transport-neutral shape every integration message takes on the wire.
/// </summary>
public sealed record MessageEnvelope(
    Guid EventId,
    string EventType,
    int EventVersion,
    DateTimeOffset OccurredAtUtc,
    string? CorrelationId,
    string? CausationId,
    JsonElement Payload)
{
    public static MessageEnvelope Create<TPayload>(Guid eventId, string eventType, int eventVersion,
        DateTimeOffset occurredAtUtc, TPayload payload, string? correlationId = null, string? causationId = null)
    {
        if (eventId == Guid.Empty) throw new ArgumentException("EventId is required.", nameof(eventId));
        if (string.IsNullOrWhiteSpace(eventType) || eventType.Contains(','))
            throw new ArgumentException("A logical EventType is required.", nameof(eventType));
        if (eventVersion <= 0) throw new ArgumentOutOfRangeException(nameof(eventVersion));
        if (occurredAtUtc == default) throw new ArgumentException("OccurredAtUtc is required.", nameof(occurredAtUtc));
        ArgumentNullException.ThrowIfNull(payload);

        return new MessageEnvelope(eventId, eventType.Trim(), eventVersion, occurredAtUtc.ToUniversalTime(),
            correlationId, causationId, JsonSerializer.SerializeToElement(payload, MessageEnvelopeSerializer.Options));
    }
}
