using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Serilog;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace ZaminX.BuildingBlocks.RuntimeAndRegistration.Logging.Tests;

public sealed class FileSinkFormatterTests
{
    [Fact]
    public void Writes_json_when_json_formatter_is_configured()
    {
        var logFilePath = Path.Combine(Path.GetTempPath(), $"zaminx-{Guid.NewGuid():N}.json");

        try
        {
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(
                [
                    new KeyValuePair<string, string?>("Logging:Sinks:Console:Enabled", "false"),
                    new KeyValuePair<string, string?>("Logging:Sinks:File:Enabled", "true"),
                    new KeyValuePair<string, string?>("Logging:Sinks:File:Path", logFilePath),
                    new KeyValuePair<string, string?>("Logging:Sinks:File:Formatter", "Serilog.Formatting.Json.JsonFormatter"),
                    new KeyValuePair<string, string?>("Logging:Sinks:File:RollingInterval", "Infinite")
                ])
                .Build();

            var builder = WebApplication.CreateBuilder();
            builder.Configuration.AddConfiguration(configuration);
            builder.AddZaminXLogging();

            Log.Information("Processed order {OrderId}", 42);
            Log.CloseAndFlush();

            using var document = JsonDocument.Parse(File.ReadAllText(logFilePath));
            var root = document.RootElement;

            Assert.Equal("Processed order {OrderId}", root.GetProperty("MessageTemplate").GetString());
            Assert.Equal(42, root.GetProperty("Properties").GetProperty("OrderId").GetInt32());
        }
        finally
        {
            Log.CloseAndFlush();

            if (File.Exists(logFilePath))
            {
                File.Delete(logFilePath);
            }
        }
    }

    [Fact]
    public void Writes_compact_json_when_compact_json_formatter_is_configured()
    {
        var logFilePath = Path.Combine(Path.GetTempPath(), $"zaminx-{Guid.NewGuid():N}.json");

        try
        {
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(
                [
                    new KeyValuePair<string, string?>("Logging:Sinks:Console:Enabled", "false"),
                    new KeyValuePair<string, string?>("Logging:Sinks:File:Enabled", "true"),
                    new KeyValuePair<string, string?>("Logging:Sinks:File:Path", logFilePath),
                    new KeyValuePair<string, string?>("Logging:Sinks:File:Formatter", "Serilog.Formatting.Compact.CompactJsonFormatter"),
                    new KeyValuePair<string, string?>("Logging:Sinks:File:RollingInterval", "Infinite")
                ])
                .Build();

            var builder = WebApplication.CreateBuilder();
            builder.Configuration.AddConfiguration(configuration);
            builder.AddZaminXLogging();

            Log.Information("Processed order {OrderId}", 42);
            Log.CloseAndFlush();

            using var document = JsonDocument.Parse(File.ReadAllText(logFilePath));
            var root = document.RootElement;

            Assert.Equal("Processed order {OrderId}", root.GetProperty("@mt").GetString());
            Assert.Equal(42, root.GetProperty("OrderId").GetInt32());
        }
        finally
        {
            Log.CloseAndFlush();

            if (File.Exists(logFilePath))
            {
                File.Delete(logFilePath);
            }
        }
    }
}
