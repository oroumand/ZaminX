namespace ZaminX.BuildingBlocks.CrossCutting.Messaging.ActiveMQ.Configurations;

public sealed class ActiveMqOptions
{
    public const string SectionName = "ActiveMQ";
    public string Uri { get; set; } = "amqp://localhost:5672";
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string Queue { get; set; } = "zaminx.messaging.events.v1";
    public string DeadLetterQueue { get; set; } = "zaminx.messaging.events.v1.dlq";
    public TimeSpan ReceiveTimeout { get; set; } = TimeSpan.FromSeconds(1);
    public int MaximumRedeliveries { get; set; } = 100;
    public int InitialRedeliveryDelayMilliseconds { get; set; } = 100;

    public void Validate()
    {
        if (!System.Uri.TryCreate(Uri, UriKind.Absolute, out var uri) || uri.Scheme != "amqp")
            throw new InvalidOperationException("ActiveMQ:Uri must be an AMQP URI.");
        if (string.IsNullOrWhiteSpace(Queue) || string.IsNullOrWhiteSpace(DeadLetterQueue))
            throw new InvalidOperationException("ActiveMQ queue names are required.");
        if (ReceiveTimeout <= TimeSpan.Zero || MaximumRedeliveries < 5
            || InitialRedeliveryDelayMilliseconds < 0)
            throw new InvalidOperationException("ActiveMQ receive and redelivery settings are invalid.");
    }
}
