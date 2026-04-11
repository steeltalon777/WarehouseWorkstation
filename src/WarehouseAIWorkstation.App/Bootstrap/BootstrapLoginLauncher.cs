using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Presentation.ViewModels.Login;
using WarehouseAIWorkstation.Presentation.Views.Login;

namespace WarehouseAIWorkstation.App.Bootstrap;

public sealed class BootstrapLoginLauncher : ILoginLauncher
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<BootstrapLoginLauncher> _logger;

    public BootstrapLoginLauncher(
        IServiceProvider serviceProvider,
        ILogger<BootstrapLoginLauncher> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public async Task<bool> LaunchAsync(CancellationToken ct = default)
    {
        var window = new LoginWindow();
        var viewModel = _serviceProvider.GetRequiredService<LoginViewModel>();

        window.LoginContent = new LoginView { DataContext = viewModel };

        void HandleClose(bool result)
        {
            if (!window.Dispatcher.CheckAccess())
            {
                window.Dispatcher.Invoke(() => HandleClose(result));
                return;
            }

            window.DialogResult = result;
            window.Close();
        }

        viewModel.CloseRequested += HandleClose;

        try
        {
            await viewModel.InitializeAsync(ct);

            var owner = System.Windows.Application.Current.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive && w != window);
            if (owner is not null)
            {
                window.Owner = owner;
            }

            var dialogResult = window.ShowDialog();
            return dialogResult == true;
        }
        finally
        {
            viewModel.CloseRequested -= HandleClose;
        }
    }
}
