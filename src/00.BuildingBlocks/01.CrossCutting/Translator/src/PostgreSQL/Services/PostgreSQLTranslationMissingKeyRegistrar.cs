using Microsoft.Extensions.Options;
using Npgsql;
using System.Globalization;
using ZaminX.BuildingBlocks.CrossCutting.Translator.Abstractions.Contracts;
using ZaminX.BuildingBlocks.CrossCutting.Translator.PostgreSQL.Configurations;

namespace ZaminX.BuildingBlocks.CrossCutting.Translator.PostgreSql.Services;

internal sealed class PostgreSQLTranslationMissingKeyRegistrar(
    IOptions<ParrotPostgreSQLOptions> options) : ITranslationMissingKeyRegistrar
{
    private readonly ParrotPostgreSQLOptions _options = options.Value;

    public async Task RegisterIfNeededAsync(string key,
                                            CultureInfo? culture,
                                            CancellationToken cancellationToken = default)
    {
        if (!_options.RegisterMissingKeys || string.IsNullOrWhiteSpace(key))
        {
            return;
        }

        await using var connection = new NpgsqlConnection(_options.ConnectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

        await using var command = connection.CreateCommand();

        command.CommandText =
            $"""
            INSERT INTO {GetQualifiedTableName()}
            ("Key", "Culture", "Value")
            VALUES (@Key, @Culture, @Value)
            ON CONFLICT ("Key", "Culture")
            DO NOTHING;
            """;

        ApplyCommandTimeout(command);

        command.Parameters.AddWithValue("Key", key);
        command.Parameters.AddWithValue(
            "Culture",
            (object?)culture?.Name ?? DBNull.Value);
        command.Parameters.AddWithValue(
            "Value",
            string.Format(
                CultureInfo.InvariantCulture,
                _options.MissingKeyDefaultValueTemplate,
                key));

        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private string GetQualifiedTableName()
    {
        return $"{EscapeIdentifier(_options.Schema)}.{EscapeIdentifier(_options.TableName)}";
    }

    private void ApplyCommandTimeout(NpgsqlCommand command)
    {
        if (_options.CommandTimeoutSeconds.HasValue)
        {
            command.CommandTimeout = _options.CommandTimeoutSeconds.Value;
        }
    }

    private static string EscapeIdentifier(string name)
    {
        return $"\"{name.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";
    }
}
