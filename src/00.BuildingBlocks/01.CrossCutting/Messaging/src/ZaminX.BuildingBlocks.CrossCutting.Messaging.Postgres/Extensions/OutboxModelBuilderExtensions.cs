using Microsoft.EntityFrameworkCore;
using ZaminX.BuildingBlocks.CrossCutting.Messaging.Postgres.Configurations;

namespace ZaminX.BuildingBlocks.CrossCutting.Messaging.Postgres.Extensions;

public static class OutboxModelBuilderExtensions
{
    /// <summary>
    /// Maps the <c>event_outbox</c> table into the model. Call from <c>OnModelCreating</c> with the same
    /// schema configured on <see cref="OutboxStoreOptions"/>.
    /// </summary>
    public static ModelBuilder AddEventOutbox(this ModelBuilder modelBuilder,
        string schema = OutboxStoreOptions.DefaultSchema)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.ApplyConfiguration(new EventOutboxConfiguration(schema));
        return modelBuilder;
    }
}
