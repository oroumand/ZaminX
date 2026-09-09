using System.Text.Json;
using ZaminX.BuildingBlocks.CrossCutting.Messaging.Abstractions.Models;

namespace ZaminX.BuildingBlocks.CrossCutting.Messaging.Abstractions.Tests.Models;

public class MessageEnvelopeTests
{
    private sealed record SamplePayload(string Name, int Count);

    private static readonly Guid EventId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly DateTimeOffset OccurredAt =
        new(2026, 9, 9, 10, 30, 0, TimeSpan.FromHours(3));

    [Fact]
    public void Create_Should_Populate_Envelope_From_Arguments()
    {
        var envelope = MessageEnvelope.Create(EventId, "order.placed", 2, OccurredAt,
            new SamplePayload("book", 3), correlationId: "corr", causationId: "cause");

        Assert.Equal(EventId, envelope.EventId);
        Assert.Equal("order.placed", envelope.EventType);
        Assert.Equal(2, envelope.EventVersion);
        Assert.Equal("corr", envelope.CorrelationId);
        Assert.Equal("cause", envelope.CausationId);
        Assert.Equal("book", envelope.Payload.GetProperty("name").GetString());
        Assert.Equal(3, envelope.Payload.GetProperty("count").GetInt32());
    }

    [Fact]
    public void Create_Should_Trim_EventType_And_Normalize_Time_To_Utc()
    {
        var envelope = MessageEnvelope.Create(EventId, "  order.placed  ", 1, OccurredAt,
            new SamplePayload("x", 1));

        Assert.Equal("order.placed", envelope.EventType);
        Assert.Equal(TimeSpan.Zero, envelope.OccurredAtUtc.Offset);
        Assert.Equal(OccurredAt.UtcDateTime, envelope.OccurredAtUtc.UtcDateTime);
    }

    [Fact]
    public void Create_Should_Throw_When_EventId_Is_Empty()
    {
        Assert.Throws<ArgumentException>(() =>
            MessageEnvelope.Create(Guid.Empty, "order.placed", 1, OccurredAt, new SamplePayload("x", 1)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Namespace.Type, Assembly")]
    public void Create_Should_Throw_When_EventType_Is_Missing_Or_Contains_Comma(string eventType)
    {
        Assert.Throws<ArgumentException>(() =>
            MessageEnvelope.Create(EventId, eventType, 1, OccurredAt, new SamplePayload("x", 1)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_Should_Throw_When_EventVersion_Is_Not_Positive(int version)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            MessageEnvelope.Create(EventId, "order.placed", version, OccurredAt, new SamplePayload("x", 1)));
    }

    [Fact]
    public void Create_Should_Throw_When_OccurredAt_Is_Default()
    {
        Assert.Throws<ArgumentException>(() =>
            MessageEnvelope.Create(EventId, "order.placed", 1, default, new SamplePayload("x", 1)));
    }

    [Fact]
    public void Create_Should_Throw_When_Payload_Is_Null()
    {
        Assert.Throws<ArgumentNullException>(() =>
            MessageEnvelope.Create<SamplePayload>(EventId, "order.placed", 1, OccurredAt, null!));
    }

    [Fact]
    public void Create_Should_Accept_A_JsonElement_Payload()
    {
        var element = JsonSerializer.SerializeToElement(new SamplePayload("y", 9));

        var envelope = MessageEnvelope.Create(EventId, "order.placed", 1, OccurredAt, element);

        Assert.Equal("y", envelope.Payload.GetProperty("Name").GetString());
    }
}
