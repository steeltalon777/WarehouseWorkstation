using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using WarehouseAIWorkstation.App.Bootstrap;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Presentation.ViewModels.Shell;

namespace WarehouseAIWorkstation.App;

public partial class ShellWindow : Window
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<ShellWindow> _logger;

    public ShellWindow(IServiceProvider serviceProvider, ILogger<ShellWindow> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
        InitializeComponent();
    }

    protected override void OnContentRendered(System.EventArgs e)
    {
        base.OnContentRendered(e);

        if (DataContext is ShellViewModel shellVm)
        {
            shellVm.LogoutRequested += OnLogoutRequested;
        }
    }

    private async void OnLogoutRequested()
    {
        _logger.LogInformation("Logout requested. Closing shell and returning to login flow.");

        // Close shell window
        Close();

        // Re-launch login flow
        var loginLauncher = _serviceProvider.GetService<ILoginLauncher>();
        if (loginLauncher is not null)
        {
            var loginSuccess = await loginLauncher.LaunchAsync();
            if (loginSuccess)
            {
                // Login succeeded — create a new shell
                _logger.LogInformation("Login after logout succeeded. Creating new shell.");
                var statusBarInit = _serviceProvider.GetService<StatusBarInitializer>();
                if (statusBarInit is not null)
                {
                    await statusBarInit.InitializeAsync();
                }

                var newShell = new ShellWindow(_serviceProvider, _logger);
                System.Windows.Application.Current.MainWindow = newShell;
                newShell.Show();
            }
            else
            {
                _logger.LogInformation("Login after logout cancelled or failed. Exiting.");
                System.Windows.Application.Current.Shutdown(0);
            }
        }
        else
        {
            _logger.LogWarning("ILoginLauncher not available after logout. Exiting.");
            System.Windows.Application.Current.Shutdown(0);
        }
    }
}
