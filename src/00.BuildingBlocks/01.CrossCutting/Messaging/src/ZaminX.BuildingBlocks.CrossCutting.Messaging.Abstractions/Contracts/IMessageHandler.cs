using ZaminX.BuildingBlocks.CrossCutting.Messaging.Abstractions.Models;

namespace ZaminX.BuildingBlocks.CrossCutting.Messaging.Abstractions.Contracts;

/// <summary>
/// Processes a decoded <see cref="MessageEnvelope"/> that was received from a broker.
/// </summary>
public interface IMessageHandler
{
    Task HandleAsync(MessageEnvelope envelope, CancellationToken cancellationToken = default);
}
