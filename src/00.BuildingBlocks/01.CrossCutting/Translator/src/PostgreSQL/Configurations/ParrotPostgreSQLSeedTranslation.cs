namespace ZaminX.BuildingBlocks.CrossCutting.Translator.PostgreSQL.Configurations;

public sealed record ParrotPostgreSQLSeedTranslation(
    string Key,
    string? Culture,
    string Value);
