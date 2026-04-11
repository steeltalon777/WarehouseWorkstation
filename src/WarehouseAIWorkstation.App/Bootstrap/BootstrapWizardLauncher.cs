using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Application.Services;
using WarehouseAIWorkstation.Presentation.Resources;
using WarehouseAIWorkstation.Presentation.ViewModels.Bootstrap;

namespace WarehouseAIWorkstation.App.Bootstrap;

public sealed class BootstrapWizardLauncher : IBootstrapWizardLauncher
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ISettingsService _settingsService;
    private readonly ILogger<BootstrapWizardLauncher> _logger;

    public BootstrapWizardLauncher(
        IServiceProvider serviceProvider,
        ISettingsService settingsService,
        ILogger<BootstrapWizardLauncher> logger)
    {
        _serviceProvider = serviceProvider;
        _settingsService = settingsService;
        _logger = logger;
    }

    public async Task<bool> LaunchAsync(bool isReBootstrap, CancellationToken ct = default)
    {
        if (isReBootstrap)
        {
            var confirmation = MessageBox.Show(
                UiStrings.Bootstrap_ReBootstrapConfirmMessage,
                UiStrings.Bootstrap_ReBootstrapConfirmTitle,
                MessageBoxButton.OKCancel,
                MessageBoxImage.Warning,
                MessageBoxResult.Cancel);

            if (confirmation != MessageBoxResult.OK)
            {
                _logger.LogInformation("Re-bootstrap launch cancelled by user before window creation");
                return false;
            }
        }

        var settingsResult = await _settingsService.LoadAsync(ct);
        var secretsResult = await _settingsService.LoadSecretsAsync(ct);

        var syncServerUrl = settingsResult.IsSuccess && settingsResult.Value is not null
            ? settingsResult.Value.SyncBaseUrl
            : string.Empty;
        var rootUserToken = secretsResult.IsSuccess && secretsResult.Value is not null
            ? secretsResult.Value.RootUserToken
            : string.Empty;
        var deviceToken = secretsResult.IsSuccess && secretsResult.Value is not null
            ? secretsResult.Value.DeviceToken
            : string.Empty;

        if (!settingsResult.IsSuccess)
        {
            _logger.LogWarning("Bootstrap wizard launched without persisted settings. ErrorCode={ErrorCode}, Error={Error}", settingsResult.ErrorCode, settingsResult.Error);
        }

        if (!secretsResult.IsSuccess)
        {
            _logger.LogWarning("Bootstrap wizard launched without persisted secrets. ErrorCode={ErrorCode}, Error={Error}", secretsResult.ErrorCode, secretsResult.Error);
        }

        var window = WindowFactory.CreateBootstrapWizardWindow(_serviceProvider);
        if (window.DataContext is not BootstrapWizardViewModel viewModel)
        {
            throw new InvalidOperationException("Bootstrap wizard window DataContext is not BootstrapWizardViewModel.");
        }

        viewModel.Initialize(isReBootstrap, syncServerUrl, rootUserToken, deviceToken);
        var owner = System.Windows.Application.Current.Windows.OfType<Window>().FirstOrDefault(current => current.IsActive && current != window);
        if (owner is not null)
        {
            window.Owner = owner;
        }

        void HandleCloseRequested(bool result)
        {
            if (!window.Dispatcher.CheckAccess())
            {
                window.Dispatcher.Invoke(() => HandleCloseRequested(result));
                return;
            }

            window.DialogResult = result;
            window.Close();
        }

        viewModel.CloseRequested += HandleCloseRequested;
        try
        {
            var dialogResult = window.ShowDialog();
            return dialogResult == true;
        }
        finally
        {
            viewModel.CloseRequested -= HandleCloseRequested;
        }
    }
}
