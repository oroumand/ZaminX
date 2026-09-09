namespace ZaminX.BuildingBlocks.CrossCutting.Messaging.Outbox.Tests.TestDoubles;

/// <summary>A <see cref="TimeProvider"/> whose current time is fixed and settable.</summary>
internal sealed class StubTimeProvider(DateTimeOffset now) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = now;

    public override DateTimeOffset GetUtcNow() => Now;
}
