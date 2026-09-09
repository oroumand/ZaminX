using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using ZaminX.BuildingBlocks.CrossCutting.Messaging.Outbox.Models;
using ZaminX.BuildingBlocks.CrossCutting.Messaging.Postgres.Extensions;

namespace ZaminX.BuildingBlocks.CrossCutting.Messaging.Postgres.Tests.Configurations;

public class EventOutboxConfigurationTests
{
    private sealed class TestContext(DbContextOptions<TestContext> options) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
            => modelBuilder.AddEventOutbox("audit");
    }

    private static IEntityType OutboxEntity()
    {
        var options = new DbContextOptionsBuilder<TestContext>()
            .UseNpgsql("Host=localhost;Database=test")
            .Options;
        using var context = new TestContext(options);
        return context.GetService<IDesignTimeModel>().Model.FindEntityType(typeof(EventOutbox))!;
    }

    [Fact]
    public void Should_Map_To_The_Event_Outbox_Table_In_The_Configured_Schema()
    {
        var entity = OutboxEntity();

        Assert.Equal("event_outbox", entity.GetTableName());
        Assert.Equal("audit", entity.GetSchema());
    }

    [Fact]
    public void Should_Make_EventId_Unique()
    {
        var unique = OutboxEntity().GetIndexes()
            .Where(index => index.IsUnique)
            .Select(index => string.Join(",", index.Properties.Select(property => property.Name)));

        Assert.Contains("EventId", unique);
    }

    [Fact]
    public void Should_Store_Payload_As_Jsonb()
    {
        Assert.Equal("jsonb", OutboxEntity().FindProperty(nameof(EventOutbox.Payload))!.GetColumnType());
    }

    [Fact]
    public void Should_Declare_The_Guard_Check_Constraints()
    {
        var names = OutboxEntity().GetCheckConstraints().Select(constraint => constraint.Name).ToList();

        Assert.Contains("ck_event_outbox_event_version", names);
        Assert.Contains("ck_event_outbox_publish_attempt_count", names);
    }
}
