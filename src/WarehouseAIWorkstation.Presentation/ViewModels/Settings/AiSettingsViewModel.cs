using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Serilog;
using System.Collections.ObjectModel;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Domain.Contracts;
using WarehouseAIWorkstation.Domain.Enums;
using WarehouseAIWorkstation.Presentation.ViewModels;

namespace WarehouseAIWorkstation.Presentation.ViewModels.Settings;

/// <summary>
/// ViewModel for the Root Settings > AI section.
/// Displays AI config summary, sessions, and recommendations cache.
/// </summary>
public sealed partial class AiSettingsViewModel : PageViewModelBase
{
    private readonly IChatSessionStore _chatStore;
    private readonly IRecommendationRepository _recommendationRepo;
    private readonly ILogger _logger;

    [ObservableProperty]
    private string _aiConfigSummary = "";

    [ObservableProperty]
    private ObservableCollection<AiSessionItem> _sessions = new();

    [ObservableProperty]
    private int _totalRecommendations;

    [ObservableProperty]
    private string _recommendationsCacheStatus = "";

    [ObservableProperty]
    private string _availableModelsText = "Models loaded from AI provider configuration.";

    public AiSettingsViewModel(
        IChatSessionStore chatStore,
        IRecommendationRepository recommendationRepo,
        ILogger logger) : base("AI")
    {
        _chatStore = chatStore;
        _recommendationRepo = recommendationRepo;
        _logger = logger.ForContext<AiSettingsViewModel>();
    }

    public async Task InitializeAsync(CancellationToken ct = default)
    {
        await ExecuteSafeAsync(async () =>
        {
            await LoadAiConfigSummaryAsync(ct);
            await LoadSessionsAsync(ct);
            await LoadRecommendationsSummaryAsync(ct);
        });
    }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        await ExecuteSafeAsync(async () =>
        {
            await LoadAiConfigSummaryAsync(CancellationToken.None);
            await LoadSessionsAsync(CancellationToken.None);
            await LoadRecommendationsSummaryAsync(CancellationToken.None);
        });
    }

    private async Task ExecuteSafeAsync(Func<Task> action)
    {
        State = PageState.Loading;
        ErrorText = "";
        try
        {
            await action();
            State = PageState.Data;
        }
        catch (Exception ex)
        {
            State = PageState.Error;
            ErrorText = ex.Message;
            _logger.Error(ex, "Error in AiSettingsViewModel");
        }
    }

    private Task LoadAiConfigSummaryAsync(CancellationToken ct)
    {
        // Build summary from available info — will be enhanced when settings service is available
        AiConfigSummary = "AI Provider: configured\n" +
                          "Sessions: loading...\n" +
                          "Recommendations cache: active";
        return Task.CompletedTask;
    }

    private async Task LoadSessionsAsync(CancellationToken ct)
    {
        var sessions = await _chatStore.GetAllAsync(ct);
        Sessions.Clear();
        foreach (var s in sessions.OrderByDescending(x => x.LastActivityAt).Take(50))
        {
            Sessions.Add(new AiSessionItem
            {
                Id = s.Id.ToString("N")[..8],
                Title = s.Title,
                Mode = s.Mode.ToString(),
                LastActivity = s.LastActivityAt.ToString("yyyy-MM-dd HH:mm:ss"),
                MessageCount = 0 // Would need message count query
            });
        }
    }

    private async Task LoadRecommendationsSummaryAsync(CancellationToken ct)
    {
        var recs = await _recommendationRepo.GetAllAsync(ct);
        TotalRecommendations = recs.Count;
        RecommendationsCacheStatus = recs.Count > 0
            ? $"{recs.Count} recommendations cached"
            : "No recommendations cached";
    }
}

public partial class AiSessionItem : ObservableObject
{
    [ObservableProperty] private string _id = string.Empty;
    [ObservableProperty] private string _title = string.Empty;
    [ObservableProperty] private string _mode = string.Empty;
    [ObservableProperty] private string _lastActivity = string.Empty;
    [ObservableProperty] private int _messageCount;
}
