using Microsoft.Extensions.Options;
using Npgsql;
using ZaminX.BuildingBlocks.CrossCutting.Translator.Abstractions.Contracts;
using ZaminX.BuildingBlocks.CrossCutting.Translator.Abstractions.Models;
using ZaminX.BuildingBlocks.CrossCutting.Translator.PostgreSQL.Configurations;

namespace ZaminX.BuildingBlocks.CrossCutting.Translator.PostgreSQL.Services;

internal sealed class PostgreSQLTranslationDataProvider(
    IOptions<ParrotPostgreSQLOptions> options) : ITranslationDataProvider
{
    private readonly ParrotPostgreSQLOptions _options = options.Value;
    private readonly SemaphoreSlim _initializationLock = new(1, 1);
    private volatile bool _initialized;

    public async Task<IReadOnlyCollection<TranslationEntry>> LoadAsync(CancellationToken cancellationToken = default)
    {
        ValidateOptions();

        await EnsureInitializedAsync(cancellationToken).ConfigureAwait(false);

        var entries = new List<TranslationEntry>();

        await using var connection = new NpgsqlConnection(_options.ConnectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

        await using var command = connection.CreateCommand();

        command.CommandText =
            $"""
            SELECT "Key","Culture","Value"
            FROM {GetQualifiedTableName()}
            ORDER BY "Id";
            """;

        ApplyCommandTimeout(command);

        await using var reader =
            await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
        {
            entries.Add(new TranslationEntry(
                reader.GetString(0),
                reader.IsDBNull(1) ? null : reader.GetString(1),
                reader.GetString(2)));
        }

        return entries;
    }

    private async Task EnsureInitializedAsync(CancellationToken cancellationToken)
    {
        if (_initialized)
        {
            return;
        }

        await _initializationLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_initialized)
            {
                return;
            }

            await using var connection = new NpgsqlConnection(_options.ConnectionString);
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

            if (_options.EnsureTableCreated)
            {
                await EnsureTableCreatedAsync(connection, cancellationToken).ConfigureAwait(false);
            }

            if (_options.SeedTranslations.Count > 0)
            {
                await SeedTranslationsAsync(connection, cancellationToken).ConfigureAwait(false);
            }

            _initialized = true;
        }
        finally
        {
            _initializationLock.Release();
        }
    }

    private async Task EnsureTableCreatedAsync(NpgsqlConnection connection,
                                               CancellationToken cancellationToken)
    {
        var schema = EscapeIdentifier(_options.Schema);
        var table = EscapeIdentifier(_options.TableName);
        var qualifiedTable = $"{schema}.{table}";
        var index = EscapeIdentifier($"UX_{_options.TableName}_Key_Culture");

        var sql =
            $"""
            CREATE SCHEMA IF NOT EXISTS {schema};

            CREATE TABLE IF NOT EXISTS {qualifiedTable}
            (
                "Id" BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
                "Key" VARCHAR(450) NOT NULL,
                "Culture" VARCHAR(32),
                "Value" TEXT NOT NULL,
                "CreatedAtUtc" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
                "UpdatedAtUtc" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
            );

            CREATE UNIQUE INDEX IF NOT EXISTS {index}
            ON {qualifiedTable}
            ("Key","Culture");
            """;

        await using var command = new NpgsqlCommand(sql, connection);

        ApplyCommandTimeout(command);

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private async Task SeedTranslationsAsync(NpgsqlConnection connection,
                                             CancellationToken cancellationToken)
    {
        foreach (var translation in _options.SeedTranslations)
        {
            await using var command = connection.CreateCommand();

            command.CommandText =
                $"""
            INSERT INTO {GetQualifiedTableName()}
            ("Key","Culture","Value")
            VALUES (@Key,@Culture,@Value)
            ON CONFLICT ("Key","Culture")
            DO NOTHING;
            """;

            ApplyCommandTimeout(command);

            command.Parameters.AddWithValue("Key", translation.Key);
            command.Parameters.AddWithValue(
                "Culture",
                (object?)translation.Culture ?? DBNull.Value);
            command.Parameters.AddWithValue("Value", translation.Value);

            await command.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    private string GetQualifiedTableName()
    {
        return $"{EscapeIdentifier(_options.Schema)}.{EscapeIdentifier(_options.TableName)}";
    }

    private void ApplyCommandTimeout(NpgsqlCommand command)
    {
        if (_options.CommandTimeoutSeconds.HasValue)
            command.CommandTimeout = _options.CommandTimeoutSeconds.Value;
    }

    private void ValidateOptions()
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(_options.ConnectionString);
        ArgumentException.ThrowIfNullOrWhiteSpace(_options.Schema);
        ArgumentException.ThrowIfNullOrWhiteSpace(_options.TableName);

        if (_options.ReloadMode == TranslationReloadMode.Periodic &&
            (!_options.ReloadInterval.HasValue || _options.ReloadInterval.Value <= TimeSpan.Zero))
        {
            throw new InvalidOperationException(
                "ReloadInterval must be greater than zero when ReloadMode is Periodic.");
        }
    }

    private static string EscapeIdentifier(string name)
    {
        return $"\"{name.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";
    }

    private static string EscapeSqlLiteral(string value)
    {
        return value.Replace("'", "''", StringComparison.Ordinal);
    }
}