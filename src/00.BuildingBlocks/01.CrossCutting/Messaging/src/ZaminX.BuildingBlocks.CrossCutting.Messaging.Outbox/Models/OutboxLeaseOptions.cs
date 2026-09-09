namespace ZaminX.BuildingBlocks.CrossCutting.Messaging.Outbox.Models;

/// <summary>
/// Controls how the polling publisher claims and paces batches of outbox work.
/// </summary>
public sealed record OutboxLeaseOptions(int BatchSize, TimeSpan LeaseDuration, TimeSpan PollInterval,
    int MaximumAutomaticAttempts)
{
    public static OutboxLeaseOptions Default { get; } = new(100, TimeSpan.FromMinutes(1),
        TimeSpan.FromSeconds(1), 10);
}
