using ZaminX.BuildingBlocks.CrossCutting.Messaging.ActiveMQ.Configurations;

namespace ZaminX.BuildingBlocks.CrossCutting.Messaging.ActiveMQ.Tests.Configurations;

public class ActiveMqOptionsTests
{
    private static ActiveMqOptions Valid() => new()
    {
        Uri = "amqp://localhost:5672",
        Queue = "zaminx.messaging.events.v1",
        DeadLetterQueue = "zaminx.messaging.events.v1.dlq",
        ReceiveTimeout = TimeSpan.FromSeconds(1),
        MaximumRedeliveries = 100,
        InitialRedeliveryDelayMilliseconds = 100
    };

    [Fact]
    public void Validate_Should_Pass_For_The_Defaults()
    {
        var exception = Record.Exception(() => new ActiveMqOptions().Validate());

        Assert.Null(exception);
    }

    [Theory]
    [InlineData("http://localhost:5672")]
    [InlineData("localhost:5672")]
    [InlineData("not a uri")]
    public void Validate_Should_Reject_A_Non_Amqp_Uri(string uri)
    {
        var options = Valid();
        options.Uri = uri;

        Assert.Throws<InvalidOperationException>(options.Validate);
    }

    [Theory]
    [InlineData("", "dlq")]
    [InlineData("queue", "")]
    [InlineData("  ", "dlq")]
    public void Validate_Should_Reject_Blank_Queue_Names(string queue, string deadLetterQueue)
    {
        var options = Valid();
        options.Queue = queue;
        options.DeadLetterQueue = deadLetterQueue;

        Assert.Throws<InvalidOperationException>(options.Validate);
    }

    [Fact]
    public void Validate_Should_Reject_A_Non_Positive_Receive_Timeout()
    {
        var options = Valid();
        options.ReceiveTimeout = TimeSpan.Zero;

        Assert.Throws<InvalidOperationException>(options.Validate);
    }

    [Fact]
    public void Validate_Should_Reject_Too_Few_Maximum_Redeliveries()
    {
        var options = Valid();
        options.MaximumRedeliveries = 4;

        Assert.Throws<InvalidOperationException>(options.Validate);
    }

    [Fact]
    public void Validate_Should_Reject_A_Negative_Initial_Redelivery_Delay()
    {
        var options = Valid();
        options.InitialRedeliveryDelayMilliseconds = -1;

        Assert.Throws<InvalidOperationException>(options.Validate);
    }
}
