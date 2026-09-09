using ZaminX.BuildingBlocks.Domain.Entities;
using ZaminX.BuildingBlocks.CrossCutting.Messaging.Outbox.Models;

namespace ZaminX.BuildingBlocks.CrossCutting.Messaging.Outbox.Tests.TestDoubles;

/// <summary>Builds <see cref="EventOutbox"/> instances for tests, including the persistence-owned Id.</summary>
internal static class OutboxItemFactory
{
    public static EventOutbox Pending(long id, string payload = "{}")
    {
        var item = EventOutbox.Create(Guid.NewGuid(), "order.placed", 1, "Order", "ORD-1", payload,
            new DateTimeOffset(2026, 9, 9, 0, 0, 0, TimeSpan.Zero));
        SetId(item, id);
        return item;
    }

    public static EventOutbox Claimed(long id, string workerId, DateTimeOffset now, TimeSpan lease)
    {
        var item = Pending(id);
        item.Claim(workerId, now, lease);
        return item;
    }

    public static void SetId(EventOutbox item, long id) =>
        typeof(Entity<long>).GetProperty(nameof(Entity<long>.Id))!
            .GetSetMethod(nonPublic: true)!.Invoke(item, [id]);
}
