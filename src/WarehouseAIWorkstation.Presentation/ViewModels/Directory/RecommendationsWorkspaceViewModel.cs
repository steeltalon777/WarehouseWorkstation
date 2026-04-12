using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Domain.Directory;
using WarehouseAIWorkstation.Domain.Enums;

namespace WarehouseAIWorkstation.Presentation.ViewModels.Directory;

public sealed partial class RecommendationsWorkspaceViewModel : PageViewModelBase
{
    private readonly IRecommendationService _service;

    public RecommendationsWorkspaceViewModel(IRecommendationService service) : base("AI Recommendations")
    {
        _service = service;
        Items = [];
        Summary = "Recommendations not loaded.";
        StatusMessage = "Recommendations cache is empty.";
        State = PageState.Data;
    }

    public ObservableCollection<RecommendationItem> Items { get; }

    [ObservableProperty]
    private RecommendationItem? _selectedItem;

    [ObservableProperty]
    private string _summary;

    [ObservableProperty]
    private string _searchHint = string.Empty;

    [ObservableProperty]
    private string _statusMessage;

    public async Task LoadAsync(CancellationToken ct = default)
    {
        State = PageState.Loading;
        ErrorText = string.Empty;
        var result = await _service.GetCurrentAsync(ct);
        if (!result.IsSuccess || result.Value is null)
        {
            State = PageState.Error;
            ErrorText = result.Error ?? "Failed to load recommendations.";
            return;
        }

        ApplyItems(result.Value);
        Summary = Items.Count == 0 ? "Recommendations not loaded." : $"Loaded recommendations: {Items.Count}.";
        StatusMessage = Items.Count == 0 ? "Recommendations cache is empty." : $"Cache entries: {Items.Count}.";
        State = PageState.Data;
    }

    [RelayCommand]
    private async Task AnalyzeAsync()
    {
        State = PageState.Loading;
        ErrorText = string.Empty;
        var result = await _service.AnalyzeAsync(new DirectoryRecommendationQuery
        {
            UserGoal = string.IsNullOrWhiteSpace(SearchHint) ? "Проведи аудит справочника" : $"Проведи аудит справочника по {SearchHint}",
            SearchHint = string.IsNullOrWhiteSpace(SearchHint) ? null : SearchHint.Trim()
        });

        if (!result.IsSuccess || result.Value is null)
        {
            State = PageState.Error;
            ErrorText = result.Error ?? "Failed to analyze directories.";
            return;
        }

        ApplyItems(result.Value.Items);
        Summary = result.Value.Summary;
        StatusMessage = $"Recommendations generated: {Items.Count}.";
        State = PageState.Data;
    }

    [RelayCommand]
    private Task LoadCurrentAsync() => LoadAsync();

    [RelayCommand]
    private async Task AcceptAsync(RecommendationItem? item)
    {
        if (item is null)
        {
            return;
        }

        var result = await _service.SetStatusAsync(item.Id, RecommendationStatus.Accepted);
        if (!result.IsSuccess || result.Value is null)
        {
            ErrorText = result.Error ?? "Failed to update recommendation.";
            return;
        }

        item.Status = result.Value.Status;
        StatusMessage = $"Accepted: {item.Title}";
    }

    [RelayCommand]
    private async Task RejectAsync(RecommendationItem? item)
    {
        if (item is null)
        {
            return;
        }

        var result = await _service.SetStatusAsync(item.Id, RecommendationStatus.Rejected);
        if (!result.IsSuccess || result.Value is null)
        {
            ErrorText = result.Error ?? "Failed to update recommendation.";
            return;
        }

        item.Status = result.Value.Status;
        StatusMessage = $"Rejected: {item.Title}";
    }

    public IReadOnlyList<DirectorySelectionEntryViewModel> GetSelectedEntriesForBatch()
    {
        return Items.Where(item => item.Status is RecommendationStatus.Accepted or RecommendationStatus.Batched)
            .SelectMany(item => item.CandidateEntityIds.Select(id => new DirectorySelectionEntryViewModel(item.EntityType, id, item.Title, item.RecommendedAction, [])))
            .ToArray();
    }

    private void ApplyItems(IEnumerable<RecommendationItem> items)
    {
        Items.Clear();
        foreach (var item in items.OrderBy(static item => item.Status).ThenBy(static item => item.ProblemType).ThenBy(static item => item.Title, StringComparer.CurrentCultureIgnoreCase))
        {
            Items.Add(item);
        }

        SelectedItem = Items.FirstOrDefault();
    }
}
