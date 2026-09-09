using System.Text.Json;
using System.Text.Json.Serialization;
using ZaminX.BuildingBlocks.CrossCutting.Messaging.Abstractions.Exceptions;

namespace ZaminX.BuildingBlocks.CrossCutting.Messaging.Abstractions.Models;

/// <summary>
/// The single JSON policy used to read and write <see cref="MessageEnvelope"/> instances.
/// </summary>
public static class MessageEnvelopeSerializer
{
    public static JsonSerializerOptions Options { get; } = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.Never
    };

    public static string Serialize(MessageEnvelope envelope)
    {
        ArgumentNullException.ThrowIfNull(envelope);
        return JsonSerializer.Serialize(envelope, Options);
    }

    public static MessageEnvelope Deserialize(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) throw new MessageContractException("MESSAGE_EMPTY");
        try
        {
            var envelope = JsonSerializer.Deserialize<MessageEnvelope>(json, Options)
                ?? throw new MessageContractException("MESSAGE_EMPTY");
            if (envelope.EventId == Guid.Empty || string.IsNullOrWhiteSpace(envelope.EventType)
                || envelope.EventVersion <= 0 || envelope.OccurredAtUtc == default
                || envelope.Payload.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null)
            {
                throw new MessageContractException("MESSAGE_ENVELOPE_INVALID");
            }
            return envelope;
        }
        catch (JsonException exception)
        {
            throw new MessageContractException("MESSAGE_JSON_INVALID", exception);
        }
    }
}
