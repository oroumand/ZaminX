using Apache.NMS;
using Apache.NMS.AMQP;
using Apache.NMS.AMQP.Policies;
using Apache.NMS.Util;
using ZaminX.BuildingBlocks.CrossCutting.Messaging.Abstractions.Contracts;
using ZaminX.BuildingBlocks.CrossCutting.Messaging.Abstractions.Models;
using ZaminX.BuildingBlocks.CrossCutting.Messaging.ActiveMQ.Configurations;
using IMessageConsumer = ZaminX.BuildingBlocks.CrossCutting.Messaging.Abstractions.Contracts.IMessageConsumer;

namespace ZaminX.BuildingBlocks.CrossCutting.Messaging.ActiveMQ.Services;

public sealed class ActiveMqMessageConsumer(ActiveMqOptions options) : IMessageConsumer
{
    private readonly Dictionary<string, int> _deliveryAttempts = new(StringComparer.Ordinal);

    public async Task RunAsync(Func<InboundMessage, CancellationToken, Task> handler,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(handler);
        options.Validate();
        using var connection = CreateConnection();
        using var session = connection.CreateSession(AcknowledgementMode.IndividualAcknowledge);
        var destination = SessionUtil.GetDestination(session, $"queue://{options.Queue}");
        using var consumer = session.CreateConsumer(destination);

        while (!cancellationToken.IsCancellationRequested)
        {
            var brokerMessage = consumer.Receive(options.ReceiveTimeout);
            if (brokerMessage is null) continue;
            if (brokerMessage is not ITextMessage textMessage)
            {
                session.Recover();
                continue;
            }

            var deliveryKey = brokerMessage.NMSMessageId ?? brokerMessage.NMSCorrelationID
                ?? $"body:{textMessage.Text.GetHashCode(StringComparison.Ordinal)}";
            var localDeliveryCount = _deliveryAttempts.TryGetValue(deliveryKey, out var previous)
                ? checked(previous + 1) : 1;
            _deliveryAttempts[deliveryKey] = localDeliveryCount;
            var deliveryCount = Math.Max(ReadDeliveryCount(brokerMessage), localDeliveryCount);
            var inbound = new InboundMessage(options.Queue, textMessage.Text,
                brokerMessage.NMSMessageId, deliveryCount,
                _ =>
                {
                    brokerMessage.Acknowledge();
                    _deliveryAttempts.Remove(deliveryKey);
                    return Task.CompletedTask;
                },
                _ => { session.Recover(); return Task.CompletedTask; });
            await handler(inbound, cancellationToken);
        }
    }

    private IConnection CreateConnection()
    {
        var factory = new NmsConnectionFactory(options.Uri)
        {
            RedeliveryPolicy = new DefaultRedeliveryPolicy
            {
                MaximumRedeliveries = options.MaximumRedeliveries,
                InitialRedeliveryDelay = options.InitialRedeliveryDelayMilliseconds,
                UseExponentialBackOff = false,
                UseCollisionAvoidance = false
            }
        };
        var connection = string.IsNullOrWhiteSpace(options.Username)
            ? factory.CreateConnection()
            : factory.CreateConnection(options.Username, options.Password);
        connection.Start();
        return connection;
    }

    private static int ReadDeliveryCount(IMessage message)
    {
        try
        {
            return message.Properties.Contains("JMSXDeliveryCount")
                ? message.Properties.GetInt("JMSXDeliveryCount")
                : message.NMSRedelivered ? 2 : 1;
        }
        catch (NMSException)
        {
            return message.NMSRedelivered ? 2 : 1;
        }
    }
}
