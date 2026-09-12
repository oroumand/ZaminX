using Serilog;
using Serilog.Events;
using Serilog.Formatting;
using Serilog.Formatting.Json;
using ZaminX.BuildingBlocks.RuntimeAndRegistration.Logging.Configurations;

namespace ZaminX.BuildingBlocks.RuntimeAndRegistration.Logging.Runtime;

internal static class SerilogLoggerConfigurator
{
    public static LoggerConfiguration CreateBaseConfiguration(IConfiguration configuration, ZaminXLoggingOptions options)
    {
        var loggerConfiguration = new LoggerConfiguration()
            .ReadFrom.Configuration(configuration)
            .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
            .MinimumLevel.Override("System", LogEventLevel.Warning)
            .Enrich.FromLogContext();

        ApplyConfiguredSinks(loggerConfiguration, options);
        ApplyConfiguredEnrichers(loggerConfiguration, options);

        return loggerConfiguration;
    }

    public static void Configure(
        LoggerConfiguration loggerConfiguration,
        IConfiguration configuration,
        IServiceProvider services,
        ZaminXLoggingOptions options)
    {
        loggerConfiguration
            .ReadFrom.Configuration(configuration)
            .ReadFrom.Services(services)
            .Enrich.FromLogContext();

        ApplyConfiguredSinks(loggerConfiguration, options);
        ApplyConfiguredEnrichers(loggerConfiguration, options);
    }

    private static void ApplyConfiguredSinks(LoggerConfiguration loggerConfiguration, ZaminXLoggingOptions options)
    {
        if (options.Sinks.Console.Enabled)
        {
            loggerConfiguration.WriteTo.Console();
        }

        if (options.Sinks.File.Enabled)
        {
            var formatter = CreateFileFormatter(options.Sinks.File.Formatter);

            if (formatter is null)
            {
                loggerConfiguration.WriteTo.File(
                    path: options.Sinks.File.Path,
                    outputTemplate: options.Sinks.File.Format,
                    rollingInterval: options.Sinks.File.RollingInterval,
                    shared: options.Sinks.File.Shared,
                    fileSizeLimitBytes: options.Sinks.File.FileSizeLimitBytes,
                    retainedFileCountLimit: options.Sinks.File.RetainedFileCountLimit);
            }
            else
            {
                loggerConfiguration.WriteTo.File(
                    formatter: formatter,
                    path: options.Sinks.File.Path,
                    rollingInterval: options.Sinks.File.RollingInterval,
                    shared: options.Sinks.File.Shared,
                    fileSizeLimitBytes: options.Sinks.File.FileSizeLimitBytes,
                    retainedFileCountLimit: options.Sinks.File.RetainedFileCountLimit);
            }
        }

        if (options.Sinks.Seq.Enabled && string.IsNullOrWhiteSpace(options.Sinks.Seq.ServerUrl) is false)
        {
            loggerConfiguration.WriteTo.Seq(options.Sinks.Seq.ServerUrl!, apiKey: options.Sinks.Seq.ApiKey);
        }
    }

    private static ITextFormatter? CreateFileFormatter(string? formatterName)
    {
        if (string.IsNullOrWhiteSpace(formatterName))
        {
            return null;
        }

        var formatterType = Type.GetType(formatterName, throwOnError: false)
                            ?? typeof(JsonFormatter).Assembly.GetType(formatterName, throwOnError: false);

        if (formatterType is null || !typeof(ITextFormatter).IsAssignableFrom(formatterType))
        {
            throw new InvalidOperationException($"Logging:Sinks:File:Formatter '{formatterName}' must implement {nameof(ITextFormatter)}.");
        }

        var constructor = formatterType.GetConstructor(Type.EmptyTypes)
                          ?? formatterType.GetConstructors().FirstOrDefault(candidate => candidate.GetParameters().All(parameter => parameter.IsOptional));

        if (constructor is null)
        {
            throw new InvalidOperationException($"Logging:Sinks:File:Formatter '{formatterName}' must have a parameterless constructor.");
        }

        var arguments = constructor.GetParameters().Select(parameter => parameter.DefaultValue).ToArray();
        return (ITextFormatter)constructor.Invoke(arguments);
    }

    private static void ApplyConfiguredEnrichers(LoggerConfiguration loggerConfiguration, ZaminXLoggingOptions options)
    {
        if (options.Enrichers.UseMachineName)
        {
            loggerConfiguration.Enrich.WithMachineName();
        }

        if (options.Enrichers.UseEnvironmentName)
        {
            loggerConfiguration.Enrich.WithEnvironmentName();
        }

        if (options.Enrichers.UseThreadId)
        {
            loggerConfiguration.Enrich.WithThreadId();
        }
    }
}
