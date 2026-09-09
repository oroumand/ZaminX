using Microsoft.EntityFrameworkCore;
using ZaminX.BuildingBlocks.CrossCutting.Messaging.Postgres.Configurations;
using ZaminX.BuildingBlocks.CrossCutting.Messaging.Outbox.Contracts;
using ZaminX.BuildingBlocks.CrossCutting.Messaging.Outbox.Models;

namespace ZaminX.BuildingBlocks.CrossCutting.Messaging.Postgres.Services;

/// <summary>
/// PostgreSQL outbox store. Claiming uses <c>FOR UPDATE SKIP LOCKED</c> so multiple workers can poll the
/// same table without contending.
/// </summary>
public sealed class PostgreSqlOutboxStore<TContext>(
    IDbContextFactory<TContext> contextFactory,
    OutboxStoreOptions options) : IOutboxStore
    where TContext : DbContext
{
    private const string ClaimSqlTemplate =
        """
        SELECT * FROM {SCHEMA}.{TABLE}
        WHERE "Status" IN (1, 2)
          AND ("NextAttemptAtUtc" IS NULL OR "NextAttemptAtUtc" <= {0})
          AND ("Status" = 1 OR "LockedUntilUtc" IS NULL OR "LockedUntilUtc" <= {0})
        ORDER BY "OccurredAtUtc", "Id"
        FOR UPDATE SKIP LOCKED
        LIMIT {1}
        """;

    private readonly string _claimSql = ClaimSqlTemplate
        .Replace("{SCHEMA}", options.Schema)
        .Replace("{TABLE}", EventOutboxConfiguration.TableName);

    public async Task<IReadOnlyList<EventOutbox>> ClaimAsync(string workerId, int batchSize,
        DateTimeOffset now, TimeSpan lease, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(workerId) || batchSize <= 0 || lease <= TimeSpan.Zero)
            throw new ArgumentException("A worker, positive batch size and lease are required.");

        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var candidates = await context.Set<EventOutbox>()
            .FromSqlRaw(_claimSql, now, batchSize)
            .ToListAsync(cancellationToken);

        foreach (var candidate in candidates)
            candidate.Claim(workerId, now, lease);

        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return candidates;
    }

    public async Task MarkPublishedAsync(long id, string workerId, DateTimeOffset now,
        CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        var item = await OwnedPublishingItemAsync(context, id, workerId, cancellationToken);
        item.MarkPublished(now);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task MarkFailedAsync(long id, string workerId, string failureCode, DateTimeOffset now,
        DateTimeOffset? nextAttemptAtUtc, bool terminal, CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        var item = await OwnedPublishingItemAsync(context, id, workerId, cancellationToken);
        item.MarkFailure(failureCode, now, nextAttemptAtUtc, terminal);
        await context.SaveChangesAsync(cancellationToken);
    }

    private static async Task<EventOutbox> OwnedPublishingItemAsync(TContext context, long id,
        string workerId, CancellationToken cancellationToken)
    {
        var item = await context.Set<EventOutbox>().SingleOrDefaultAsync(candidate => candidate.Id == id,
            cancellationToken) ?? throw new InvalidOperationException("OUTBOX_NOT_FOUND");
        if (!string.Equals(item.LockedBy, workerId, StringComparison.Ordinal))
            throw new InvalidOperationException("OUTBOX_LEASE_LOST");
        return item;
    }
}
