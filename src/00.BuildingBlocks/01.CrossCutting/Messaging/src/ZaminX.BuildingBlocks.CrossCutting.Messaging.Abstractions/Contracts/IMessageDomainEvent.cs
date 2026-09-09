using ZaminX.BuildingBlocks.Domain.Events;

namespace ZaminX.BuildingBlocks.CrossCutting.Messaging.Abstractions.Contracts;

/// <summary>
/// A domain event that is also meant to leave the process as an integration message.
/// </summary>
public interface IMessageDomainEvent : IDomainEvent
{
    Guid EventId { get; }
    string EventType { get; }
    int EventVersion => 1;
    DateTimeOffset OccurredAtUtc { get; }
    string AggregateType { get; }
    string AggregateId { get; }
    string? CorrelationId => null;
    string? CausationId => null;
}
