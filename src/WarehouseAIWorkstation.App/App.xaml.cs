using System.Windows;
using System.Windows.Threading;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Serilog;
using WarehouseAIWorkstation.App.Bootstrap;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Application.Models;
using WarehouseAIWorkstation.Application.Services;
using WarehouseAIWorkstation.Domain.Enums;
using WarehouseAIWorkstation.Domain.Storage;
using WarehouseAIWorkstation.Domain.Users;

namespace WarehouseAIWorkstation.App;

public partial class App : System.Windows.Application
{
    private IHost? _host;
    private ILogger<App>? _logger;

    public App()
    {
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnCurrentDomainUnhandledException;
        TaskScheduler.UnobservedTaskException += OnTaskSchedulerUnobservedTaskException;
    }

    protected override async void OnStartup(StartupEventArgs e)
    {
        try
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            base.OnStartup(e);

            _host = HostingExtensions.CreateWarehouseAiHost();
            _logger = _host.Services.GetRequiredService<ILogger<App>>();

            _logger.LogInformation("Starting application host");
            await _host.StartAsync();

            // Run database migrations before any database access
            _logger.LogInformation("Running database migrations");
            var migrationRunner = _host.Services.GetRequiredService<IMigrationRunner>();
            var migrationResult = await migrationRunner.RunMigrationsAsync();
            if (!migrationResult.Success)
            {
                _logger.LogError("Database migration failed: {Error}. Application cannot continue.", migrationResult.ErrorMessage);
                MessageBox.Show(
                    $"Ошибка инициализации базы данных:\n{migrationResult.ErrorMessage}\n\nПриложение не может продолжить работу.",
                    "Ошибка базы данных",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                Shutdown(1);
                return;
            }

            _logger.LogInformation("Database migrations completed. Schema version: {Version}", migrationResult.AppliedVersion);

            // Bypass login for UI testing (--bypass command line argument)
            if (Environment.GetCommandLineArgs().Any(a =>
                a.Equals("--bypass", StringComparison.OrdinalIgnoreCase)))
            {
                _logger.LogInformation("BYPASS MODE: Skipping bootstrap wizard and login");

                var sessionService = _host.Services.GetRequiredService<ICurrentSessionService>();
                sessionService.SetSession(new LocalSession
                {
                    LocalUserId = Guid.NewGuid(),
                    DisplayName = "Test User",
                    Username = "test_user",
                    Role = "root",
                    IsRoot = true,
                    SiteContextSummary = "Test Warehouse",
                    TokenStatus = TokenStatus.Valid,
                    LoggedInAt = DateTimeOffset.UtcNow
                });

                _logger.LogDebug("BYPASS MODE: Injecting mock root session and initializing status bar");
                await _host.Services.GetRequiredService<StatusBarInitializer>().InitializeAsync();

                _logger.LogDebug("BYPASS MODE: Creating shell window");
                var bypassWindow = WindowFactory.CreateShellWindow(_host.Services);
                MainWindow = bypassWindow;
                ShutdownMode = ShutdownMode.OnMainWindowClose;
                bypassWindow.Show();
                ApplyStartupNavigationRequest();
                _logger.LogInformation("BYPASS MODE: Shell window created");
                return;
            }

            var startupTarget = await _host.Services.GetRequiredService<IStartupFlowResolver>().ResolveAsync();

            if (startupTarget == StartupFlowTarget.BootstrapWizard)
            {
                _logger.LogInformation("Bootstrap is not completed. Launching bootstrap wizard before shell creation");
                var bootstrapCompleted = await _host.Services.GetRequiredService<IBootstrapWizardLauncher>().LaunchAsync(isReBootstrap: false);
                if (!bootstrapCompleted)
                {
                    _logger.LogInformation("Bootstrap wizard closed without completion. Application will exit");
                    Shutdown(0);
                    return;
                }

                // After successful bootstrap, go to login
                _logger.LogInformation("Bootstrap completed. Proceeding to login flow.");
            }

            if (startupTarget == StartupFlowTarget.BootstrapWizard || startupTarget == StartupFlowTarget.Login)
            {
                _logger.LogInformation("Launching login flow");
                var loginSuccess = await _host.Services.GetRequiredService<ILoginLauncher>().LaunchAsync();
                if (!loginSuccess)
                {
                    _logger.LogInformation("Login cancelled or failed. Application will exit");
                    Shutdown(0);
                    return;
                }
            }

            _logger.LogDebug("Initializing status bar");
            await _host.Services.GetRequiredService<StatusBarInitializer>().InitializeAsync();

            _logger.LogDebug("Creating shell window");
            var shellWindow = WindowFactory.CreateShellWindow(_host.Services);
            MainWindow = shellWindow;
            ShutdownMode = ShutdownMode.OnMainWindowClose;
            shellWindow.Show();
            ApplyStartupNavigationRequest();

            _logger.LogInformation("Shell window created");
        }
        catch (Exception exception)
        {
            Log.Fatal(exception, "Critical startup failure");
            Log.CloseAndFlush();
            Shutdown(-1);
        }
    }

    private void ApplyStartupNavigationRequest()
    {
        if (_host is null)
        {
            return;
        }

        var startupNavigation = _host.Services.GetService<IStartupNavigationRequest>();
        if (startupNavigation is null || !startupNavigation.ConsumeOpenSettingsRequest())
        {
            return;
        }

        var navigationService = _host.Services.GetService<INavigationService>();
        navigationService?.Navigate(AppPageKey.Settings);
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        try
        {
            _logger?.LogInformation("Application exiting with code {ExitCode}", e.ApplicationExitCode);

            if (_host is not null)
            {
                await _host.StopAsync();
                _host.Dispose();
            }
        }
        catch (Exception exception)
        {
            Log.Error(exception, "Error during application shutdown");
        }
        finally
        {
            Log.CloseAndFlush();
            base.OnExit(e);
        }
    }

    private static void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Log.Fatal(e.Exception, "Unhandled dispatcher exception");
        Log.CloseAndFlush();
        e.Handled = false;
    }

    private static void OnCurrentDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception exception)
        {
            Log.Fatal(exception, "Unhandled AppDomain exception. IsTerminating={IsTerminating}", e.IsTerminating);
        }
        else
        {
            Log.Fatal("Unhandled AppDomain exception object: {ExceptionObject}. IsTerminating={IsTerminating}", e.ExceptionObject, e.IsTerminating);
        }

        Log.CloseAndFlush();
    }

    private static void OnTaskSchedulerUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        Log.Error(e.Exception, "Unobserved task exception");
        e.SetObserved();
        Log.CloseAndFlush();
    }
}
