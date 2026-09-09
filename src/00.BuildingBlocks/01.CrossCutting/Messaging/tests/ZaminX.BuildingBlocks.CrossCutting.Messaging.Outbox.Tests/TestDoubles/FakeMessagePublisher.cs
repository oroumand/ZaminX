using ZaminX.BuildingBlocks.CrossCutting.Messaging.Abstractions.Contracts;
using ZaminX.BuildingBlocks.CrossCutting.Messaging.Abstractions.Models;

namespace ZaminX.BuildingBlocks.CrossCutting.Messaging.Outbox.Tests.TestDoubles;

internal sealed class FakeMessagePublisher : IMessagePublisher
{
    public List<OutboundMessage> Published { get; } = [];

    /// <summary>When set, invoked before recording a message so a test can make publishing throw.</summary>
    public Func<OutboundMessage, Task>? OnPublish { get; set; }

    public async Task PublishAsync(OutboundMessage message, CancellationToken cancellationToken = default)
    {
        if (OnPublish is not null)
            await OnPublish(message);
        Published.Add(message);
    }
}
