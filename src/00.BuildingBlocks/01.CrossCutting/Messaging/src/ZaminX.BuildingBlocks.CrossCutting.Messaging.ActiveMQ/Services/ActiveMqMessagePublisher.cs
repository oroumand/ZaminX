using Apache.NMS;
using Apache.NMS.AMQP;
using Apache.NMS.Util;
using ZaminX.BuildingBlocks.CrossCutting.Messaging.Abstractions.Contracts;
using ZaminX.BuildingBlocks.CrossCutting.Messaging.Abstractions.Models;
using ZaminX.BuildingBlocks.CrossCutting.Messaging.ActiveMQ.Configurations;

namespace ZaminX.BuildingBlocks.CrossCutting.Messaging.ActiveMQ.Services;

public sealed class ActiveMqMessagePublisher(ActiveMqOptions options) : IMessagePublisher
{
    public Task PublishAsync(OutboundMessage message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);
        options.Validate();
        cancellationToken.ThrowIfCancellationRequested();
        using var connection = CreateConnection();
        using var session = connection.CreateSession(AcknowledgementMode.AutoAcknowledge);
        var destination = SessionUtil.GetDestination(session, $"queue://{message.Destination}");
        using var producer = session.CreateProducer(destination);
        producer.DeliveryMode = message.Persistent ? MsgDeliveryMode.Persistent : MsgDeliveryMode.NonPersistent;
        var brokerMessage = session.CreateTextMessage(message.Body);
        brokerMessage.NMSCorrelationID = message.MessageId.ToString("D");
        producer.Send(brokerMessage);
        return Task.CompletedTask;
    }

    private IConnection CreateConnection()
    {
        var factory = new NmsConnectionFactory(options.Uri);
        var connection = string.IsNullOrWhiteSpace(options.Username)
            ? factory.CreateConnection()
            : factory.CreateConnection(options.Username, options.Password);
        connection.Start();
        return connection;
    }
}
