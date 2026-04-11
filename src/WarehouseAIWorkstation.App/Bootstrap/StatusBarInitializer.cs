using Microsoft.Extensions.Logging;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Application.Services;
using WarehouseAIWorkstation.Presentation.ViewModels.Shell;

namespace WarehouseAIWorkstation.App.Bootstrap;

public sealed class StatusBarInitializer
{
    private readonly ISettingsService _settingsService;
    private readonly IAiVisibilityResolver _aiVisibilityResolver;
    private readonly StatusBarViewModel _statusBarViewModel;
    private readonly ILogger<StatusBarInitializer> _logger;

    public StatusBarInitializer(
        ISettingsService settingsService,
        IAiVisibilityResolver aiVisibilityResolver,
        StatusBarViewModel statusBarViewModel,
        ILogger<StatusBarInitializer> logger)
    {
        _settingsService = settingsService;
        _aiVisibilityResolver = aiVisibilityResolver;
        _statusBarViewModel = statusBarViewModel;
        _logger = logger;
    }

    public async Task InitializeAsync()
    {
        _logger.LogDebug("Initializing status bar from settings");

        var settingsResult = await _settingsService.LoadAsync();
        if (settingsResult.IsSuccess && settingsResult.Value is not null)
        {
            _aiVisibilityResolver.Refresh(settingsResult.Value);
            _statusBarViewModel.ApplySettings(settingsResult.Value);
            _logger.LogInformation("Status bar initialized from loaded settings");
            return;
        }

        _statusBarViewModel.SetFooter(settingsResult.Error ?? "Settings initialization failed.");
        _logger.LogWarning("Status bar initialization failed: {Error}", settingsResult.Error);
    }
}
