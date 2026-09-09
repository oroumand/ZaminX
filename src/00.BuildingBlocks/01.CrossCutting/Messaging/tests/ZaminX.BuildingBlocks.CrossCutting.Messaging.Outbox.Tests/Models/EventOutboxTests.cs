using ZaminX.BuildingBlocks.CrossCutting.Messaging.Outbox.Models;

namespace ZaminX.BuildingBlocks.CrossCutting.Messaging.Outbox.Tests.Models;

public class EventOutboxTests
{
    private static readonly DateTimeOffset OccurredAt = new(2026, 9, 9, 6, 0, 0, TimeSpan.FromHours(3));
    private static readonly DateTimeOffset Now = new(2026, 9, 9, 9, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Lease = TimeSpan.FromMinutes(1);

    private static EventOutbox NewItem() => EventOutbox.Create(Guid.NewGuid(), " order.placed ", 2,
        " Order ", " ORD-1 ", "{\"a\":1}", OccurredAt, "corr", "cause");

    [Fact]
    public void Create_Should_Start_Pending_And_Normalize_Values()
    {
        var item = NewItem();

        Assert.Equal(OutboxStatus.Pending, item.Status);
        Assert.Equal("order.placed", item.EventType);
        Assert.Equal("Order", item.AggregateType);
        Assert.Equal("ORD-1", item.AggregateId);
        Assert.Equal(OccurredAt.ToUniversalTime(), item.OccurredAtUtc);
        Assert.Equal(item.OccurredAtUtc, item.CreatedAtUtc);
        Assert.Equal(0, item.PublishAttemptCount);
    }

    [Fact]
    public void Create_Should_Throw_When_EventId_Is_Empty() =>
        Assert.Throws<ArgumentException>(() => EventOutbox.Create(Guid.Empty, "t", 1, "A", "1", "{}", OccurredAt));

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void Create_Should_Throw_When_Version_Is_Not_Positive(int version) =>
        Assert.Throws<ArgumentOutOfRangeException>(
            () => EventOutbox.Create(Guid.NewGuid(), "t", version, "A", "1", "{}", OccurredAt));

    [Theory]
    [InlineData("", "A", "1", "{}")]
    [InlineData("t", " ", "1", "{}")]
    [InlineData("t", "A", "", "{}")]
    [InlineData("t", "A", "1", "  ")]
    public void Create_Should_Throw_When_Contract_Values_Are_Blank(string type, string aggType, string aggId,
        string payload) =>
        Assert.Throws<ArgumentException>(
            () => EventOutbox.Create(Guid.NewGuid(), type, 1, aggType, aggId, payload, OccurredAt));

    [Fact]
    public void Claim_Should_Move_Pending_To_Publishing_And_Take_A_Lease()
    {
        var item = NewItem();

        item.Claim("worker-1", Now, Lease);

        Assert.Equal(OutboxStatus.Publishing, item.Status);
        Assert.Equal("worker-1", item.LockedBy);
        Assert.Equal(Now.Add(Lease), item.LockedUntilUtc);
    }

    [Fact]
    public void Claim_Should_Throw_When_Worker_Is_Blank() =>
        Assert.Throws<ArgumentException>(() => NewItem().Claim(" ", Now, Lease));

    [Fact]
    public void Claim_Should_Throw_When_Already_Published()
    {
        var item = NewItem();
        item.Claim("worker-1", Now, Lease);
        item.MarkPublished(Now);

        var exception = Assert.Throws<InvalidOperationException>(() => item.Claim("worker-2", Now, Lease));

        Assert.Equal("OUTBOX_NOT_CLAIMABLE", exception.Message);
    }

    [Fact]
    public void Claim_Should_Throw_When_Next_Attempt_Is_In_The_Future()
    {
        var item = NewItem();
        item.Claim("worker-1", Now, Lease);
        item.MarkFailure("MESSAGE_PUBLISH_FAILED", Now, Now.AddMinutes(5));

        Assert.Throws<InvalidOperationException>(() => item.Claim("worker-2", Now, Lease));
    }

    [Fact]
    public void Claim_Should_Throw_While_Another_Worker_Holds_A_Live_Lease()
    {
        var item = NewItem();
        item.Claim("worker-1", Now, Lease);

        Assert.Throws<InvalidOperationException>(() => item.Claim("worker-2", Now.AddSeconds(30), Lease));
    }

    [Fact]
    public void Claim_Should_Succeed_Once_The_Previous_Lease_Has_Expired()
    {
        var item = NewItem();
        item.Claim("worker-1", Now, Lease);

        item.Claim("worker-2", Now.Add(Lease).AddSeconds(1), Lease);

        Assert.Equal("worker-2", item.LockedBy);
    }

    [Fact]
    public void MarkPublished_Should_Complete_The_Item_And_Release_The_Lease()
    {
        var item = NewItem();
        item.Claim("worker-1", Now, Lease);

        item.MarkPublished(Now.AddSeconds(2));

        Assert.Equal(OutboxStatus.Published, item.Status);
        Assert.Equal(Now.AddSeconds(2), item.PublishedAtUtc);
        Assert.Null(item.NextAttemptAtUtc);
        Assert.Null(item.LockedBy);
        Assert.Null(item.LockedUntilUtc);
    }

    [Fact]
    public void MarkPublished_Should_Throw_When_Not_Publishing()
    {
        var exception = Assert.Throws<InvalidOperationException>(() => NewItem().MarkPublished(Now));

        Assert.Equal("OUTBOX_NOT_PUBLISHING", exception.Message);
    }

    [Fact]
    public void MarkFailure_NonTerminal_Should_Return_To_Pending_With_Retry_Time()
    {
        var item = NewItem();
        item.Claim("worker-1", Now, Lease);

        item.MarkFailure("MESSAGE_PUBLISH_FAILED", Now, Now.AddMinutes(2));

        Assert.Equal(OutboxStatus.Pending, item.Status);
        Assert.Equal(1, item.PublishAttemptCount);
        Assert.Equal("MESSAGE_PUBLISH_FAILED", item.LastFailureCode);
        Assert.Equal(Now.AddMinutes(2), item.NextAttemptAtUtc);
        Assert.Null(item.LockedBy);
    }

    [Fact]
    public void MarkFailure_Terminal_Should_Fail_The_Item_And_Clear_Retry_Time()
    {
        var item = NewItem();
        item.Claim("worker-1", Now, Lease);

        item.MarkFailure("MESSAGE_CONTRACT_INVALID", Now, Now.AddMinutes(2), terminal: true);

        Assert.Equal(OutboxStatus.PublishFailed, item.Status);
        Assert.Null(item.NextAttemptAtUtc);
    }

    [Fact]
    public void MarkFailure_Should_Throw_When_Code_Is_Blank()
    {
        var item = NewItem();
        item.Claim("worker-1", Now, Lease);

        Assert.Throws<ArgumentException>(() => item.MarkFailure(" ", Now, Now.AddMinutes(1)));
    }

    [Fact]
    public void MarkFailure_Should_Throw_When_Not_Publishing() =>
        Assert.Throws<InvalidOperationException>(() => NewItem().MarkFailure("x", Now, Now.AddMinutes(1)));
}
