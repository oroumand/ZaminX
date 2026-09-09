namespace ZaminX.BuildingBlocks.CrossCutting.Messaging.Postgres.Configurations;

/// <summary>
/// PostgreSQL placement for the outbox table. The same schema must be passed to
/// <c>ModelBuilder.AddEventOutbox(schema)</c> and used by the store.
/// </summary>
public sealed class OutboxStoreOptions
{
    public const string SectionName = "Messaging:Outbox:Store";
    public const string DefaultSchema = "messaging";

    private string _schema = DefaultSchema;

    /// <summary>Database schema that holds the <c>event_outbox</c> table. Must be a plain SQL identifier.</summary>
    public string Schema
    {
        get => _schema;
        set
        {
            if (!IsSimpleIdentifier(value))
                throw new ArgumentException(
                    "Messaging:Outbox:Store:Schema must be a simple SQL identifier.", nameof(value));
            _schema = value;
        }
    }

    private static bool IsSimpleIdentifier(string? value)
    {
        if (string.IsNullOrEmpty(value) || !(char.IsLetter(value[0]) || value[0] == '_'))
            return false;
        foreach (var character in value)
        {
            if (!char.IsLetterOrDigit(character) && character != '_')
                return false;
        }
        return true;
    }
}
