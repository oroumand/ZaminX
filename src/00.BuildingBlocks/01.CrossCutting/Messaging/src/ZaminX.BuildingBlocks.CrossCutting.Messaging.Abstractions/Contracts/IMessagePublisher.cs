using ZaminX.BuildingBlocks.CrossCutting.Messaging.Abstractions.Models;

namespace ZaminX.BuildingBlocks.CrossCutting.Messaging.Abstractions.Contracts;

/// <summary>
/// Sends an already-serialized message to a broker destination.
/// </summary>
public interface IMessagePublisher
{
    Task PublishAsync(OutboundMessage message, CancellationToken cancellationToken = default);
}
