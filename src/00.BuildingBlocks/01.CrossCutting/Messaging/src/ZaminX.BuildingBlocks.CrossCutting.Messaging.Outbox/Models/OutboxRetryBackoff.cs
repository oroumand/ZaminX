namespace ZaminX.BuildingBlocks.CrossCutting.Messaging.Outbox.Models;

/// <summary>
/// Jittered exponential backoff for automatic publish retries.
/// </summary>
public static class OutboxRetryBackoff
{
    public static TimeSpan Calculate(int attempt, TimeSpan maximum, double jitterUnit = 0.5)
    {
        if (attempt <= 0 || maximum <= TimeSpan.Zero || jitterUnit is < 0 or > 1)
            throw new ArgumentOutOfRangeException(nameof(attempt));
        var exponentialSeconds = Math.Pow(2, Math.Min(attempt - 1, 20));
        var jittered = exponentialSeconds * (0.75 + (0.5 * jitterUnit));
        return TimeSpan.FromSeconds(Math.Min(jittered, maximum.TotalSeconds));
    }
}
