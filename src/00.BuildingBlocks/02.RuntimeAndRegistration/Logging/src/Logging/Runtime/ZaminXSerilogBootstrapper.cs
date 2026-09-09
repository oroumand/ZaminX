using ZaminX.BuildingBlocks.RuntimeAndRegistration.Logging.Builders;

namespace ZaminX.BuildingBlocks.RuntimeAndRegistration.Logging.Runtime;

internal static class ZaminXSerilogBootstrapper
{
    public static void Initialize(ZaminXLoggingBuilder builder, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(configuration);

        if (builder.Options.Enabled is false)
        {
            return;
        }

        Log.Logger = SerilogLoggerConfigurator
            .CreateBaseConfiguration(configuration)
            .CreateBootstrapLogger();
    }
}
