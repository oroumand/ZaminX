using Serilog;

namespace ZaminX.BuildingBlocks.RuntimeAndRegistration.Logging.Runtime;

internal static class SerilogLoggerConfigurator
{
    public static LoggerConfiguration CreateBaseConfiguration(IConfiguration configuration)
    {
        return new LoggerConfiguration()
            .ReadFrom.Configuration(configuration);
    }

    public static void Configure(LoggerConfiguration loggerConfiguration,
                                 IConfiguration configuration,
                                 IServiceProvider services)
    {
        loggerConfiguration
            .ReadFrom.Configuration(configuration)
            .ReadFrom.Services(services);
    }
}