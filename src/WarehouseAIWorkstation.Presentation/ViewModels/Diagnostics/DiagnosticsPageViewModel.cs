using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using WarehouseAIWorkstation.Application.Services;
using WarehouseAIWorkstation.Integrations.AI.Models;
using WarehouseAIWorkstation.Integrations.Sync.Models;
using WarehouseAIWorkstation.Presentation.ViewModels.Shell;

namespace WarehouseAIWorkstation.Presentation.ViewModels.Diagnostics;

public sealed partial class DiagnosticsPageViewModel : PageViewModelBase
{
    private readonly IDiagnosticsService _diagnosticsService;
    private readonly StatusBarViewModel _statusBarViewModel;
    private readonly NotificationCenterViewModel _notificationCenterViewModel;
    private readonly ILogger<DiagnosticsPageViewModel> _logger;

    public DiagnosticsPageViewModel(
        IDiagnosticsService diagnosticsService,
        ILogger<DiagnosticsPageViewModel> logger,
        StatusBarViewModel statusBarViewModel,
        NotificationCenterViewModel notificationCenterViewModel) : base("Диагностика")
    {
        _diagnosticsService = diagnosticsService;
        _logger = logger;
        _statusBarViewModel = statusBarViewModel;
        _notificationCenterViewModel = notificationCenterViewModel;
    }

    public SyncCheckResult SyncHealth { get; private set; } = new();
    public SyncCheckResult SyncReady { get; private set; } = new();
    public AiProviderCheckResult AiProvider { get; private set; } = new();
    public SyncAuthIdentityResult AiIdentity { get; private set; } = new();

    private string _summary = "Ожидание запуска диагностики";
    public string Summary
    {
        get => _summary;
        private set => SetProperty(ref _summary, value);
    }

    private string _allowedTools = "-";
    public string AllowedTools
    {
        get => _allowedTools;
        private set => SetProperty(ref _allowedTools, value);
    }

    [RelayCommand]
    private Task CheckSyncServerAsync() => ExecuteAsync(async () =>
    {
        _logger.LogInformation("Sync diagnostics requested from diagnostics page.");
        var result = await _diagnosticsService.CheckSyncServerAsync();
        if (!result.IsSuccess || result.Value is null)
        {
            _logger.LogWarning("Sync diagnostics failed in diagnostics page. ErrorCode={ErrorCode}, Error={Error}", result.ErrorCode, result.Error);
            SyncHealth = CreateSyncErrorResult(result.Error);
            Summary = "Проверка SyncServer завершилась с ошибкой.";
            State = Domain.Enums.PageState.Error;
            ErrorText = result.Error ?? "Ошибка SyncServer.";
            OnPropertyChanged(nameof(SyncHealth));
            return;
        }

        SyncHealth = result.Value;
        Summary = $"Sync health: {SyncHealth.Message}";
        State = Domain.Enums.PageState.Data;
        ErrorText = string.Empty;
        _statusBarViewModel.ApplySyncStatus(SyncHealth);
        _statusBarViewModel.SetFooter("Sync diagnostics completed");
        _logger.LogInformation("Sync diagnostics completed in diagnostics page. StatusCode={StatusCode}, LatencyMs={LatencyMs}, IsAvailable={IsAvailable}", SyncHealth.StatusCode, SyncHealth.LatencyMs, SyncHealth.IsAvailable);
        OnPropertyChanged(nameof(SyncHealth));
    });

    [RelayCommand]
    private Task CheckAiProviderAsync() => ExecuteAsync(async () =>
    {
        _logger.LogInformation("AI provider diagnostics requested from diagnostics page.");
        var result = await _diagnosticsService.CheckAiProviderAsync();
        if (!result.IsSuccess || result.Value is null)
        {
            _logger.LogWarning("AI provider diagnostics failed in diagnostics page. ErrorCode={ErrorCode}, Error={Error}", result.ErrorCode, result.Error);
            AiProvider = CreateAiErrorResult(result.Error);
            Summary = "Проверка AI provider завершилась с ошибкой.";
            State = Domain.Enums.PageState.Error;
            ErrorText = result.Error ?? "Ошибка AI provider.";
            OnPropertyChanged(nameof(AiProvider));
            return;
        }

        AiProvider = result.Value;
        Summary = $"AI provider: {AiProvider.Message}";
        State = Domain.Enums.PageState.Data;
        ErrorText = string.Empty;
        _statusBarViewModel.ApplyAiStatus(AiProvider);
        _statusBarViewModel.SetFooter("AI diagnostics completed");
        _logger.LogInformation("AI provider diagnostics completed in diagnostics page. StatusCode={StatusCode}, LatencyMs={LatencyMs}, IsAvailable={IsAvailable}", AiProvider.StatusCode, AiProvider.LatencyMs, AiProvider.IsAvailable);
        OnPropertyChanged(nameof(AiProvider));
    });

    [RelayCommand]
    private Task CheckAiIdentityAsync() => ExecuteAsync(async () =>
    {
        _logger.LogInformation("AI identity diagnostics requested from diagnostics page.");
        var result = await _diagnosticsService.CheckAiIdentityAsync();
        if (!result.IsSuccess || result.Value is null)
        {
            _logger.LogWarning("AI identity diagnostics failed in diagnostics page. ErrorCode={ErrorCode}, Error={Error}", result.ErrorCode, result.Error);
            AiIdentity = CreateIdentityErrorResult(result.Error);
            Summary = "Проверка AI identity завершилась с ошибкой.";
            State = Domain.Enums.PageState.Error;
            ErrorText = result.Error ?? "Ошибка AI identity.";
            OnPropertyChanged(nameof(AiIdentity));
            return;
        }

        AiIdentity = result.Value;
        AllowedTools = string.IsNullOrWhiteSpace(AiIdentity.AllowedTools) ? "-" : AiIdentity.AllowedTools;
        Summary = $"AI identity: {AiIdentity.Message}";
        State = Domain.Enums.PageState.Data;
        ErrorText = string.Empty;
        _statusBarViewModel.ApplyIdentityStatus(AiIdentity);
        _statusBarViewModel.SetFooter("Identity diagnostics completed");
        _logger.LogInformation("AI identity diagnostics completed in diagnostics page. StatusCode={StatusCode}, LatencyMs={LatencyMs}, IsAuthorized={IsAuthorized}, Username={Username}, Role={Role}, IsRoot={IsRoot}", AiIdentity.StatusCode, AiIdentity.LatencyMs, AiIdentity.IsAuthorized, AiIdentity.Username, AiIdentity.Role, AiIdentity.IsRoot);
        OnPropertyChanged(nameof(AiIdentity));
    });

    [RelayCommand]
    private Task CheckAllAsync() => ExecuteAsync(async () =>
    {
        _logger.LogInformation("Full diagnostics requested from diagnostics page.");
        var result = await _diagnosticsService.CheckAllAsync();
        if (!result.IsSuccess || result.Value is null)
        {
            _logger.LogWarning("Full diagnostics failed in diagnostics page. ErrorCode={ErrorCode}, Error={Error}", result.ErrorCode, result.Error);
            Summary = "Полная диагностика завершилась с ошибкой.";
            State = Domain.Enums.PageState.Error;
            ErrorText = result.Error ?? "Ошибка полной диагностики.";
            _statusBarViewModel.SetFooter("Diagnostics failed");
            return;
        }

        SyncHealth = result.Value.SyncHealth ?? new SyncCheckResult();
        SyncReady = result.Value.SyncReady ?? new SyncCheckResult();
        AiProvider = result.Value.AiProvider ?? new AiProviderCheckResult();
        AiIdentity = result.Value.AiIdentity ?? new SyncAuthIdentityResult();
        AllowedTools = string.IsNullOrWhiteSpace(AiIdentity.AllowedTools) ? "-" : AiIdentity.AllowedTools;
        Summary = "Полная диагностика завершена.";
        State = Domain.Enums.PageState.Data;
        ErrorText = string.Empty;
        _statusBarViewModel.ApplyDiagnostics(result.Value);
        _logger.LogInformation("Full diagnostics completed in diagnostics page. SyncHealthStatusCode={SyncHealthStatusCode}, SyncReadyStatusCode={SyncReadyStatusCode}, AiProviderStatusCode={AiProviderStatusCode}, AiIdentityStatusCode={AiIdentityStatusCode}", SyncHealth.StatusCode, SyncReady.StatusCode, AiProvider.StatusCode, AiIdentity.StatusCode);
        _notificationCenterViewModel.Push("Диагностика обновлена");
        OnPropertyChanged(nameof(SyncHealth));
        OnPropertyChanged(nameof(SyncReady));
        OnPropertyChanged(nameof(AiProvider));
        OnPropertyChanged(nameof(AiIdentity));
    });

    private async Task ExecuteAsync(Func<Task> action)
    {
        try
        {
            State = Domain.Enums.PageState.Loading;
            await action();
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Diagnostics page action failed.");
            State = Domain.Enums.PageState.Error;
            ErrorText = exception.Message;
            Summary = "Диагностика завершилась исключением.";
            _statusBarViewModel.SetFooter("Diagnostics exception");
        }
    }

    private static SyncCheckResult CreateSyncErrorResult(string? message) =>
        new()
        {
            IsAvailable = false,
            Message = message ?? "Ошибка проверки SyncServer."
        };

    private static AiProviderCheckResult CreateAiErrorResult(string? message) =>
        new()
        {
            IsAvailable = false,
            Message = message ?? "Ошибка проверки AI provider."
        };

    private static SyncAuthIdentityResult CreateIdentityErrorResult(string? message) =>
        new()
        {
            IsAuthorized = false,
            Message = message ?? "Ошибка проверки AI identity."
        };
}
