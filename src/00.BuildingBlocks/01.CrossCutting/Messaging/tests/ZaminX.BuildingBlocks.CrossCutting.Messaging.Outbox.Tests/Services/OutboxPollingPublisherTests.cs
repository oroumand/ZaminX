using ZaminX.BuildingBlocks.CrossCutting.Messaging.Abstractions.Exceptions;
using ZaminX.BuildingBlocks.CrossCutting.Messaging.Abstractions.Models;
using ZaminX.BuildingBlocks.CrossCutting.Messaging.Outbox.Configurations;
using ZaminX.BuildingBlocks.CrossCutting.Messaging.Outbox.Models;
using ZaminX.BuildingBlocks.CrossCutting.Messaging.Outbox.Services;
using ZaminX.BuildingBlocks.CrossCutting.Messaging.Outbox.Tests.TestDoubles;

namespace ZaminX.BuildingBlocks.CrossCutting.Messaging.Outbox.Tests.Services;

public class OutboxPollingPublisherTests
{
    private readonly FakeOutboxStore _store = new();
    private readonly FakeMessagePublisher _publisher = new();
    private readonly StubTimeProvider _time = new(new DateTimeOffset(2026, 9, 9, 12, 0, 0, TimeSpan.Zero));
    private readonly OutboxPublisherOptions _options = new()
    {
        Destination = "zaminx.messaging.events.v1",
        WorkerId = "worker-42"
    };

    private OutboxPollingPublisher CreateSut() =>
        new(_store, _publisher, _time, OutboxLeaseOptions.Default, _options);

    [Fact]
    public async Task RunOnceAsync_Should_Publish_Each_Claimed_Item_And_Mark_It_Published()
    {
        _store.Claimable.Add(OutboxItemFactory.Pending(1, "{\"a\":1}"));
        _store.Claimable.Add(OutboxItemFactory.Pending(2, "{\"b\":2}"));

        var processed = await CreateSut().RunOnceAsync();

        Assert.Equal(2, processed);
        Assert.Equal(new[] { 1L, 2L }, _store.Published);
        Assert.Empty(_store.Failed);
        Assert.Equal(2, _publisher.Published.Count);
        Assert.Equal("zaminx.messaging.events.v1", _publisher.Published[0].Destination);
        Assert.Equal("{\"a\":1}", _publisher.Published[0].Body);
        Assert.Equal(_store.Claimable[0].EventId, _publisher.Published[0].MessageId);
    }

    [Fact]
    public async Task RunOnceAsync_Should_Claim_With_The_Configured_Worker_Id()
    {
        _store.Claimable.Add(OutboxItemFactory.Pending(1));

        await CreateSut().RunOnceAsync();

        Assert.Equal("worker-42", _store.LastClaimWorkerId);
    }

    [Fact]
    public async Task RunOnceAsync_Should_Retry_A_Transient_Publish_Failure()
    {
        _store.Claimable.Add(OutboxItemFactory.Pending(7));
        _publisher.OnPublish = _ => throw new InvalidOperationException("broker unreachable");

        await CreateSut().RunOnceAsync();

        var failure = Assert.Single(_store.Failed);
        Assert.Equal(7, failure.Id);
        Assert.False(failure.Terminal);
        Assert.Equal("MESSAGE_PUBLISH_FAILED", failure.Code);
        Assert.NotNull(failure.NextAttemptAtUtc);
        Assert.Empty(_store.Published);
    }

    [Fact]
    public async Task RunOnceAsync_Should_Fail_A_Contract_Violation_Terminally()
    {
        _store.Claimable.Add(OutboxItemFactory.Pending(8));
        _publisher.OnPublish = _ => throw new MessageContractException("MESSAGE_ENVELOPE_INVALID");

        await CreateSut().RunOnceAsync();

        var failure = Assert.Single(_store.Failed);
        Assert.True(failure.Terminal);
        Assert.Equal("MESSAGE_ENVELOPE_INVALID", failure.Code);
        Assert.Null(failure.NextAttemptAtUtc);
    }

    [Fact]
    public async Task RunOnceAsync_Should_Fail_A_Configuration_Error_Terminally()
    {
        _store.Claimable.Add(OutboxItemFactory.Pending(9));
        _publisher.OnPublish = _ => throw new ArgumentException("bad destination");

        await CreateSut().RunOnceAsync();

        var failure = Assert.Single(_store.Failed);
        Assert.True(failure.Terminal);
        Assert.Equal("MESSAGE_CONFIGURATION_INVALID", failure.Code);
    }

    [Fact]
    public async Task RunOnceAsync_Should_Map_A_Timeout_To_A_Transient_Failure()
    {
        _store.Claimable.Add(OutboxItemFactory.Pending(10));
        _publisher.OnPublish = _ => throw new TimeoutException();

        await CreateSut().RunOnceAsync();

        var failure = Assert.Single(_store.Failed);
        Assert.False(failure.Terminal);
        Assert.Equal("MESSAGE_PUBLISH_TIMEOUT", failure.Code);
    }

    [Fact]
    public async Task RunOnceAsync_Should_Propagate_Cancellation_Without_Settling_The_Item()
    {
        _store.Claimable.Add(OutboxItemFactory.Pending(11));
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        _publisher.OnPublish = _ => throw new OperationCanceledException(cts.Token);

        await Assert.ThrowsAsync<OperationCanceledException>(() => CreateSut().RunOnceAsync(cts.Token));

        Assert.Empty(_store.Failed);
        Assert.Empty(_store.Published);
    }

    [Fact]
    public async Task RunOnceAsync_Should_Return_Zero_When_Nothing_Is_Claimed()
    {
        var processed = await CreateSut().RunOnceAsync();

        Assert.Equal(0, processed);
        Assert.Empty(_publisher.Published);
    }
}
