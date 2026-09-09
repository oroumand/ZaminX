using ZaminX.BuildingBlocks.CrossCutting.Messaging.Abstractions.Models;

namespace ZaminX.BuildingBlocks.CrossCutting.Messaging.Abstractions.Contracts;

/// <summary>
/// Runs a receive loop against a broker destination, handing each message to the supplied delegate.
/// </summary>
public interface IMessageConsumer
{
    Task RunAsync(Func<InboundMessage, CancellationToken, Task> handler,
        CancellationToken cancellationToken = default);
}
