using ZaminX.BuildingBlocks.CrossCutting.Messaging.Outbox.Models;

namespace ZaminX.BuildingBlocks.CrossCutting.Messaging.Outbox.Tests.Models;

public class OutboxRetryBackoffTests
{
    private static readonly TimeSpan Cap = TimeSpan.FromMinutes(15);

    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 2)]
    [InlineData(4, 8)]
    [InlineData(6, 32)]
    public void Calculate_Should_Grow_Exponentially_With_The_Mid_Jitter(int attempt, double expectedSeconds)
    {
        var delay = OutboxRetryBackoff.Calculate(attempt, Cap, jitterUnit: 0.5);

        Assert.Equal(expectedSeconds, delay.TotalSeconds, precision: 3);
    }

    [Fact]
    public void Calculate_Should_Never_Exceed_The_Maximum()
    {
        var delay = OutboxRetryBackoff.Calculate(20, TimeSpan.FromSeconds(5));

        Assert.Equal(TimeSpan.FromSeconds(5), delay);
    }

    [Fact]
    public void Calculate_Should_Apply_The_Lower_Jitter_Bound()
    {
        var delay = OutboxRetryBackoff.Calculate(3, Cap, jitterUnit: 0.0);

        Assert.Equal(4d * 0.75d, delay.TotalSeconds, precision: 3);
    }

    [Fact]
    public void Calculate_Should_Apply_The_Upper_Jitter_Bound()
    {
        var delay = OutboxRetryBackoff.Calculate(3, Cap, jitterUnit: 1.0);

        Assert.Equal(4d * 1.25d, delay.TotalSeconds, precision: 3);
    }

    [Theory]
    [InlineData(0, 60, 0.5)]
    [InlineData(-1, 60, 0.5)]
    [InlineData(3, 0, 0.5)]
    [InlineData(3, 60, -0.1)]
    [InlineData(3, 60, 1.1)]
    public void Calculate_Should_Reject_Invalid_Arguments(int attempt, int maxSeconds, double jitter) =>
        Assert.Throws<ArgumentOutOfRangeException>(
            () => OutboxRetryBackoff.Calculate(attempt, TimeSpan.FromSeconds(maxSeconds), jitter));
}
