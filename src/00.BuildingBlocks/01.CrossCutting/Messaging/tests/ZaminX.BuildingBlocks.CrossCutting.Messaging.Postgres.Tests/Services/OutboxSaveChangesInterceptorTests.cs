using Microsoft.EntityFrameworkCore;
using ZaminX.BuildingBlocks.CrossCutting.Messaging.Abstractions.Contracts;
using ZaminX.BuildingBlocks.CrossCutting.Messaging.Abstractions.Models;
using ZaminX.BuildingBlocks.CrossCutting.Messaging.Outbox.Models;
using ZaminX.BuildingBlocks.CrossCutting.Messaging.Postgres.Services;
using ZaminX.BuildingBlocks.Domain.Entities;
using ZaminX.BuildingBlocks.Domain.Events;

namespace ZaminX.BuildingBlocks.CrossCutting.Messaging.Postgres.Tests.Services;

public class OutboxSaveChangesInterceptorTests
{
    private sealed class TestAggregate : AggregateRoot<long>
    {
        public string Name { get; set; } = string.Empty;
        public void Emit(IMessageDomainEvent domainEvent) => AddDomainEvent(domainEvent);
        public void EmitPlain(IDomainEvent domainEvent) => AddDomainEvent(domainEvent);
    }

    private sealed record TestMessageEvent : IMessageDomainEvent
    {
        public Guid EventId { get; init; } = Guid.NewGuid();
        public string EventType { get; init; } = "test.happened";
        public DateTimeOffset OccurredAtUtc { get; init; } = DateTimeOffset.UtcNow;
        public string AggregateType { get; init; } = "TestAggregate";
        public string AggregateId { get; init; } = "1";
    }

    private sealed record PlainDomainEvent : IDomainEvent;

    private sealed class TestContext(DbContextOptions<TestContext> options) : DbContext(options)
    {
        public DbSet<TestAggregate> Aggregates => Set<TestAggregate>();
        public DbSet<EventOutbox> Outbox => Set<EventOutbox>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<TestAggregate>(entity =>
            {
                entity.HasKey(aggregate => aggregate.Id);
                entity.Ignore(aggregate => aggregate.DomainEvents);
            });
            modelBuilder.Entity<EventOutbox>().HasKey(item => item.Id);
        }
    }

    private static TestContext NewContext() =>
        new(new DbContextOptionsBuilder<TestContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .AddInterceptors(OutboxSaveChangesInterceptor.Instance)
            .Options);

    [Fact]
    public void SaveChanges_Should_Write_One_Outbox_Row_For_Each_Message_Domain_Event()
    {
        using var context = NewContext();
        var aggregate = new TestAggregate { Name = "order" };
        aggregate.Emit(new TestMessageEvent { EventType = "order.placed" });
        context.Aggregates.Add(aggregate);

        context.SaveChanges();

        var row = Assert.Single(context.Outbox);
        Assert.Equal("order.placed", row.EventType);
        Assert.Equal("TestAggregate", row.AggregateType);
        var envelope = MessageEnvelopeSerializer.Deserialize(row.Payload);
        Assert.Equal(row.EventId, envelope.EventId);
    }

    [Fact]
    public void SaveChanges_Should_Clear_The_Aggregate_Domain_Events()
    {
        using var context = NewContext();
        var aggregate = new TestAggregate { Name = "order" };
        aggregate.Emit(new TestMessageEvent());
        context.Aggregates.Add(aggregate);

        context.SaveChanges();

        Assert.Empty(aggregate.DomainEvents);
    }

    [Fact]
    public void SaveChanges_Should_Not_Duplicate_When_The_Same_EventId_Is_Raised_Twice()
    {
        using var context = NewContext();
        var eventId = Guid.NewGuid();
        var aggregate = new TestAggregate { Name = "order" };
        aggregate.Emit(new TestMessageEvent { EventId = eventId });
        aggregate.Emit(new TestMessageEvent { EventId = eventId });
        context.Aggregates.Add(aggregate);

        context.SaveChanges();

        Assert.Single(context.Outbox);
    }

    [Fact]
    public void SaveChanges_Should_Ignore_Domain_Events_That_Are_Not_Message_Events()
    {
        using var context = NewContext();
        var aggregate = new TestAggregate { Name = "order" };
        aggregate.EmitPlain(new PlainDomainEvent());
        context.Aggregates.Add(aggregate);

        context.SaveChanges();

        Assert.Empty(context.Outbox);
    }
}
