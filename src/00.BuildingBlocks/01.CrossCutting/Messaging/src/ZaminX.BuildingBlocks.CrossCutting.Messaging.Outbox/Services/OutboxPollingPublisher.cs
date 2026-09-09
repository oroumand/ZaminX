using ZaminX.BuildingBlocks.CrossCutting.Messaging.Abstractions.Contracts;
using ZaminX.BuildingBlocks.CrossCutting.Messaging.Abstractions.Exceptions;
using ZaminX.BuildingBlocks.CrossCutting.Messaging.Abstractions.Models;
using ZaminX.BuildingBlocks.CrossCutting.Messaging.Outbox.Configurations;
using ZaminX.BuildingBlocks.CrossCutting.Messaging.Outbox.Contracts;
using ZaminX.BuildingBlocks.CrossCutting.Messaging.Outbox.Models;

namespace ZaminX.BuildingBlocks.CrossCutting.Messaging.Outbox.Services;

/// <summary>
/// Claims pending outbox rows, publishes them and settles the result. Hosting is left to the consumer:
/// call <see cref="RunOnceAsync"/> from a scheduler or <see cref="RunAsync"/> from a background worker.
/// </summary>
public sealed class OutboxPollingPublisher(
    IOutboxStore store,
    IMessagePublisher publisher,
    TimeProvider timeProvider,
    OutboxLeaseOptions leaseOptions,
    OutboxPublisherOptions publisherOptions)
{
    public async Task<int> RunOnceAsync(CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow();
        var items = await store.ClaimAsync(publisherOptions.WorkerId, leaseOptions.BatchSize, now,
            leaseOptions.LeaseDuration, cancellationToken);
        foreach (var item in items)
        {
            try
            {
                await publisher.PublishAsync(
                    new OutboundMessage(publisherOptions.Destination, item.Payload, item.EventId),
                    cancellationToken);
                await store.MarkPublishedAsync(item.Id, publisherOptions.WorkerId, timeProvider.GetUtcNow(),
                    cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                var attempt = checked(item.PublishAttemptCount + 1);
                var terminal = IsTerminal(exception);
                DateTimeOffset? next = terminal ? null : timeProvider.GetUtcNow().Add(
                    OutboxRetryBackoff.Calculate(Math.Min(attempt, leaseOptions.MaximumAutomaticAttempts),
                        TimeSpan.FromMinutes(15)));
                await store.MarkFailedAsync(item.Id, publisherOptions.WorkerId, SafeCode(exception),
                    timeProvider.GetUtcNow(), next, terminal, cancellationToken);
            }
        }
        return items.Count;
    }

    public async Task RunAsync(CancellationToken cancellationToken = default)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            var count = await RunOnceAsync(cancellationToken);
            if (count == 0)
                await Task.Delay(leaseOptions.PollInterval, timeProvider, cancellationToken);
        }
    }

    private static string SafeCode(Exception exception) => exception switch
    {
        MessageContractException value => value.Code,
        ArgumentException => "MESSAGE_CONFIGURATION_INVALID",
        TimeoutException => "MESSAGE_PUBLISH_TIMEOUT",
        _ => "MESSAGE_PUBLISH_FAILED"
    };

    // Contract and argument failures will not fix themselves on retry; everything else is transient.
    private static bool IsTerminal(Exception exception) =>
        exception is MessageContractException or ArgumentException;
}
