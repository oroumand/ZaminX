using ZaminX.BuildingBlocks.CrossCutting.Messaging.Abstractions.Exceptions;
using ZaminX.BuildingBlocks.CrossCutting.Messaging.Abstractions.Models;

namespace ZaminX.BuildingBlocks.CrossCutting.Messaging.Abstractions.Tests.Models;

public class MessageEnvelopeSerializerTests
{
    private sealed record SamplePayload(string Name, int Count);

    private static MessageEnvelope SampleEnvelope() => MessageEnvelope.Create(
        Guid.Parse("22222222-2222-2222-2222-222222222222"), "order.placed", 3,
        new DateTimeOffset(2026, 9, 9, 8, 0, 0, TimeSpan.Zero), new SamplePayload("book", 2),
        correlationId: "corr");

    [Fact]
    public void Serialize_Then_Deserialize_Should_Round_Trip()
    {
        var original = SampleEnvelope();

        var restored = MessageEnvelopeSerializer.Deserialize(MessageEnvelopeSerializer.Serialize(original));

        Assert.Equal(original.EventId, restored.EventId);
        Assert.Equal(original.EventType, restored.EventType);
        Assert.Equal(original.EventVersion, restored.EventVersion);
        Assert.Equal(original.OccurredAtUtc, restored.OccurredAtUtc);
        Assert.Equal(original.CorrelationId, restored.CorrelationId);
        Assert.Equal(original.Payload.GetRawText(), restored.Payload.GetRawText());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Deserialize_Should_Throw_MESSAGE_EMPTY_For_Blank_Input(string json)
    {
        var exception = Assert.Throws<MessageContractException>(() => MessageEnvelopeSerializer.Deserialize(json));

        Assert.Equal("MESSAGE_EMPTY", exception.Code);
    }

    [Fact]
    public void Deserialize_Should_Throw_MESSAGE_EMPTY_For_Json_Null()
    {
        var exception = Assert.Throws<MessageContractException>(() => MessageEnvelopeSerializer.Deserialize("null"));

        Assert.Equal("MESSAGE_EMPTY", exception.Code);
    }

    [Fact]
    public void Deserialize_Should_Throw_MESSAGE_JSON_INVALID_For_Malformed_Json()
    {
        var exception = Assert.Throws<MessageContractException>(
            () => MessageEnvelopeSerializer.Deserialize("{ not json "));

        Assert.Equal("MESSAGE_JSON_INVALID", exception.Code);
        Assert.IsType<System.Text.Json.JsonException>(exception.InnerException);
    }

    [Fact]
    public void Deserialize_Should_Throw_MESSAGE_ENVELOPE_INVALID_When_EventId_Is_Empty()
    {
        const string json = """
            {"eventId":"00000000-0000-0000-0000-000000000000","eventType":"x","eventVersion":1,
             "occurredAtUtc":"2026-01-01T00:00:00+00:00","payload":{"a":1}}
            """;

        var exception = Assert.Throws<MessageContractException>(() => MessageEnvelopeSerializer.Deserialize(json));

        Assert.Equal("MESSAGE_ENVELOPE_INVALID", exception.Code);
    }

    [Fact]
    public void Deserialize_Should_Throw_MESSAGE_ENVELOPE_INVALID_When_Payload_Is_Missing()
    {
        const string json = """
            {"eventId":"22222222-2222-2222-2222-222222222222","eventType":"x","eventVersion":1,
             "occurredAtUtc":"2026-01-01T00:00:00+00:00"}
            """;

        var exception = Assert.Throws<MessageContractException>(() => MessageEnvelopeSerializer.Deserialize(json));

        Assert.Equal("MESSAGE_ENVELOPE_INVALID", exception.Code);
    }
}
