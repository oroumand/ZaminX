using Microsoft.Extensions.DependencyInjection.Extensions;
using ZaminX.BuildingBlocks.CrossCutting.Messaging.Outbox.Configurations;
using ZaminX.BuildingBlocks.CrossCutting.Messaging.Outbox.Models;
using ZaminX.BuildingBlocks.CrossCutting.Messaging.Outbox.Services;

namespace Microsoft.Extensions.DependencyInjection;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers the outbox polling publisher and its options. A persistence provider must also register
    /// an <c>IOutboxStore</c> (for example <c>AddPostgreSqlOutboxStore&lt;TContext&gt;()</c>) and a broker
    /// provider an <c>IMessagePublisher</c>. Hosting the publisher loop is left to the consumer.
    /// </summary>
    public static IServiceCollection AddMessagingOutbox(
        this IServiceCollection services,
        Action<OutboxPublisherOptions>? configurePublisher = null,
        OutboxLeaseOptions? leaseOptions = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        var publisherOptions = new OutboxPublisherOptions();
        configurePublisher?.Invoke(publisherOptions);
        publisherOptions.Validate();

        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton(publisherOptions);
        services.TryAddSingleton(leaseOptions ?? OutboxLeaseOptions.Default);
        services.TryAddSingleton<OutboxPollingPublisher>();

        return services;
    }
}
