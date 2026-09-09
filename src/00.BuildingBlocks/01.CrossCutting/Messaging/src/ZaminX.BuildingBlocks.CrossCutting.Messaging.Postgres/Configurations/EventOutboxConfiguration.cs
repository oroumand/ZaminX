using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ZaminX.BuildingBlocks.CrossCutting.Messaging.Outbox.Models;

namespace ZaminX.BuildingBlocks.CrossCutting.Messaging.Postgres.Configurations;

/// <summary>
/// EF Core mapping for <see cref="EventOutbox"/> onto the <c>event_outbox</c> table in the given schema.
/// </summary>
public sealed class EventOutboxConfiguration(string schema) : IEntityTypeConfiguration<EventOutbox>
{
    public const string TableName = "event_outbox";

    private readonly string _schema = string.IsNullOrWhiteSpace(schema)
        ? throw new ArgumentException("Schema is required.", nameof(schema))
        : schema;

    public void Configure(EntityTypeBuilder<EventOutbox> builder)
    {
        builder.ToTable(TableName, _schema);
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).UseIdentityByDefaultColumn();
        builder.Property(item => item.EventType).HasMaxLength(200).IsRequired();
        builder.Property(item => item.AggregateType).HasMaxLength(200).IsRequired();
        builder.Property(item => item.AggregateId).HasMaxLength(200).IsRequired();
        builder.Property(item => item.Payload).HasColumnType("jsonb").IsRequired();
        builder.Property(item => item.CorrelationId).HasMaxLength(100);
        builder.Property(item => item.CausationId).HasMaxLength(100);
        builder.Property(item => item.LockedBy).HasMaxLength(200);
        builder.Property(item => item.LastFailureCode).HasMaxLength(100);
        builder.HasIndex(item => item.EventId).IsUnique();
        builder.HasIndex(item => new { item.Status, item.NextAttemptAtUtc, item.OccurredAtUtc, item.Id });
        builder.HasIndex(item => item.LockedUntilUtc);
        builder.ToTable(table =>
        {
            table.HasCheckConstraint("ck_event_outbox_event_version", "\"EventVersion\" > 0");
            table.HasCheckConstraint("ck_event_outbox_publish_attempt_count", "\"PublishAttemptCount\" >= 0");
        });
    }
}
