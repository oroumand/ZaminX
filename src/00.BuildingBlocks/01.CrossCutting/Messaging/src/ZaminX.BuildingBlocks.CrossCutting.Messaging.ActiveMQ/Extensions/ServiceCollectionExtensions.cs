using Microsoft.Extensions.DependencyInjection.Extensions;
using ZaminX.BuildingBlocks.CrossCutting.Messaging.Abstractions.Contracts;
using ZaminX.BuildingBlocks.CrossCutting.Messaging.ActiveMQ.Configurations;
using ZaminX.BuildingBlocks.CrossCutting.Messaging.ActiveMQ.Services;

namespace Microsoft.Extensions.DependencyInjection;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers the ActiveMQ (AMQP) publisher and consumer as the messaging broker binding.
    /// Options are validated eagerly so a bad broker configuration fails at startup.
    /// </summary>
    public static IServiceCollection AddActiveMqMessaging(
        this IServiceCollection services,
        Action<ActiveMqOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        var options = new ActiveMqOptions();
        configure?.Invoke(options);
        options.Validate();

        services.TryAddSingleton(options);
        services.TryAddSingleton<IMessagePublisher, ActiveMqMessagePublisher>();
        services.TryAddSingleton<IMessageConsumer, ActiveMqMessageConsumer>();

        return services;
    }
}
