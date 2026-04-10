using System;
using System.IO;
using System.Text;
using Microsoft.Extensions.Hosting;
using Serilog;
using Serilog.Events;
using WarehouseAIWorkstation.Shared.IO;

namespace WarehouseAIWorkstation.App.Bootstrap;

public static class HostingExtensions
{
    private const string OutputTemplate =
        "[{Timestamp:HH:mm:ss} {Level:u3}] {SourceContext}: {Message:lj}{NewLine}{Exception}";

    public static IHost CreateWarehouseAiHost()
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.InputEncoding = Encoding.UTF8;
        Directory.CreateDirectory(AppDataPaths.LogsDirectory);

        Log.Logger = CreateLogger();
        Log.Information("Application starting");
        Log.Debug("Log directory prepared at {LogDirectory}", AppDataPaths.LogsDirectory);

        var host = Host.CreateDefaultBuilder()
            .UseSerilog(Log.Logger, dispose: true)
            .ConfigureServices((_, services) =>
            {
                Log.Debug("Registering dependency injection services");
                services.AddWarehouseAiWorkstation();
                Log.Information("Dependency injection services registered");
            })
            .Build();

        Log.Information("Host initialized");
        return host;
    }

    private static ILogger CreateLogger()
    {
        return new LoggerConfiguration()
            .MinimumLevel.Debug()
            .MinimumLevel.Override("Microsoft", LogEventLevel.Information)
            .MinimumLevel.Override("System", LogEventLevel.Warning)
            .Enrich.FromLogContext()
            .WriteTo.Console(outputTemplate: OutputTemplate)
            .WriteTo.Debug(outputTemplate: OutputTemplate)
            .WriteTo.File(
                path: Path.Combine(AppDataPaths.LogsDirectory, "app-.log"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 14,
                shared: true,
                outputTemplate: OutputTemplate)
            .CreateLogger();
    }
}
