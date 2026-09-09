namespace ZaminX.BuildingBlocks.CrossCutting.Messaging.Abstractions.Models;

/// <summary>
/// A message received from a broker, together with the callbacks that acknowledge or recover it.
/// </summary>
public sealed record InboundMessage(
    string Destination,
    string Body,
    string? BrokerMessageId,
    int DeliveryCount,
    Func<CancellationToken, Task> AcknowledgeAsync,
    Func<CancellationToken, Task> RecoverAsync);
