using Microsoft.Extensions.DependencyInjection.Extensions;
using ZaminX.BuildingBlocks.CrossCutting.Translator.Abstractions.Builders;
using ZaminX.BuildingBlocks.CrossCutting.Translator.Abstractions.Contracts;
using ZaminX.BuildingBlocks.CrossCutting.Translator.PostgreSql.Services;
using ZaminX.BuildingBlocks.CrossCutting.Translator.PostgreSQL.Configurations;
using ZaminX.BuildingBlocks.CrossCutting.Translator.PostgreSQL.Services;
using ZaminX.BuildingBlocks.CrossCutting.Translator.SqlServer.Services;

namespace Microsoft.Extensions.DependencyInjection;

public static class ParrotPostgreSQLBuilderExtensions
{
    public static IParrotBuilder UsePostgreSQL(
         this IParrotBuilder builder,
         Action<ParrotPostgreSQLOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(configure);

        builder.Services.AddOptions<ParrotPostgreSQLOptions>().Configure(configure);

        builder.Services.TryAddEnumerable(
            ServiceDescriptor.Singleton<ITranslationDataProvider, PostgreSQLTranslationDataProvider>());

        builder.Services.AddHostedService<PostgreSQLTranslationReloadHostedService>();

        builder.Services.Replace(
            ServiceDescriptor.Singleton<ITranslationMissingKeyRegistrar, PostgreSQLTranslationMissingKeyRegistrar>());

        return builder;
    }
}