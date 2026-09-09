namespace ZaminX.BuildingBlocks.CrossCutting.Messaging.Outbox.Configurations;

/// <summary>
/// Identifies where claimed outbox rows are published and which worker claims them.
/// </summary>
public sealed class OutboxPublisherOptions
{
    public const string SectionName = "Messaging:Outbox";

    /// <summary>Broker destination that claimed rows are published to.</summary>
    public string Destination { get; set; } = "zaminx.messaging.events.v1";

    /// <summary>
    /// Stable identity for the claiming worker. Defaults to the machine name plus a per-process suffix so
    /// several instances never share a lease identity.
    /// </summary>
    public string WorkerId { get; set; } = $"{Environment.MachineName}:{Guid.NewGuid():N}";

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Destination))
            throw new InvalidOperationException("Messaging:Outbox:Destination is required.");
        if (string.IsNullOrWhiteSpace(WorkerId))
            throw new InvalidOperationException("Messaging:Outbox:WorkerId is required.");
    }
}
