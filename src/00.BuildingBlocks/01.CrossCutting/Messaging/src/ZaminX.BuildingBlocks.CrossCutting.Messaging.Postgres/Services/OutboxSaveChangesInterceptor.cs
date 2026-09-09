using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using ZaminX.BuildingBlocks.CrossCutting.Messaging.Abstractions.Contracts;
using ZaminX.BuildingBlocks.CrossCutting.Messaging.Abstractions.Models;
using ZaminX.BuildingBlocks.CrossCutting.Messaging.Outbox.Models;
using ZaminX.BuildingBlocks.Domain.Entities;

namespace ZaminX.BuildingBlocks.CrossCutting.Messaging.Postgres.Services;

/// <summary>
/// Captures <see cref="IMessageDomainEvent"/> instances raised by tracked aggregates into the outbox table
/// as part of the same <c>SaveChanges</c>, then clears the aggregates' event lists afterwards.
/// </summary>
public sealed class OutboxSaveChangesInterceptor : SaveChangesInterceptor
{
    public static OutboxSaveChangesInterceptor Instance { get; } = new();
    private OutboxSaveChangesInterceptor() { }

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        Capture(eventData.Context);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
        InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Capture(eventData.Context);
        return ValueTask.FromResult(result);
    }

    public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
    {
        Clear(eventData.Context);
        return result;
    }

    public override ValueTask<int> SavedChangesAsync(SaveChangesCompletedEventData eventData, int result,
        CancellationToken cancellationToken = default)
    {
        Clear(eventData.Context);
        return ValueTask.FromResult(result);
    }

    private static void Capture(DbContext? context)
    {
        if (context is null) return;
        var trackedIds = context.ChangeTracker.Entries<EventOutbox>()
            .Select(entry => entry.Entity.EventId).ToHashSet();
        // Materialize before adding rows: adding to the set below mutates the change tracker and would
        // otherwise invalidate a lazy Entries<T>() enumeration.
        var aggregates = context.ChangeTracker.Entries<AggregateRoot<long>>()
            .Select(entry => entry.Entity).ToList();
        foreach (var aggregate in aggregates)
        {
            foreach (var domainEvent in aggregate.DomainEvents.OfType<IMessageDomainEvent>())
            {
                if (!trackedIds.Add(domainEvent.EventId)) continue;
                var payloadElement = System.Text.Json.JsonSerializer.SerializeToElement(domainEvent,
                    domainEvent.GetType(), MessageEnvelopeSerializer.Options);
                var envelope = MessageEnvelope.Create(domainEvent.EventId, domainEvent.EventType,
                    domainEvent.EventVersion, domainEvent.OccurredAtUtc, payloadElement,
                    domainEvent.CorrelationId, domainEvent.CausationId);
                var payload = MessageEnvelopeSerializer.Serialize(envelope);
                context.Set<EventOutbox>().Add(EventOutbox.Create(domainEvent.EventId, domainEvent.EventType,
                    domainEvent.EventVersion, domainEvent.AggregateType, domainEvent.AggregateId, payload,
                    domainEvent.OccurredAtUtc, domainEvent.CorrelationId, domainEvent.CausationId));
            }
        }
    }

    private static void Clear(DbContext? context)
    {
        if (context is null) return;
        foreach (var entry in context.ChangeTracker.Entries<AggregateRoot<long>>().ToList())
            entry.Entity.ClearDomainEvents();
    }
}
