using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ZaminX.BuildingBlocks.CrossCutting.Messaging.Postgres.Configurations;
using ZaminX.BuildingBlocks.CrossCutting.Messaging.Postgres.Services;
using ZaminX.BuildingBlocks.CrossCutting.Messaging.Outbox.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Microsoft.Extensions.DependencyInjection;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers the PostgreSQL outbox store for <typeparamref name="TContext"/> and the save-changes
    /// interceptor that captures message domain events. The context must be registered with
    /// <c>AddDbContextFactory&lt;TContext&gt;</c>, map the table via <c>ModelBuilder.AddEventOutbox(schema)</c>
    /// and add <see cref="OutboxSaveChangesInterceptor"/> to its interceptors.
    /// </summary>
    public static IServiceCollection AddPostgreSqlOutboxStore<TContext>(
        this IServiceCollection services,
        Action<OutboxStoreOptions>? configure = null)
        where TContext : DbContext
    {
        ArgumentNullException.ThrowIfNull(services);

        var options = new OutboxStoreOptions();
        configure?.Invoke(options);

        services.TryAddSingleton(options);
        services.TryAddSingleton<IOutboxStore, PostgreSqlOutboxStore<TContext>>();
        services.TryAddEnumerable(
            ServiceDescriptor.Singleton<ISaveChangesInterceptor>(OutboxSaveChangesInterceptor.Instance));

        return services;
    }
}
