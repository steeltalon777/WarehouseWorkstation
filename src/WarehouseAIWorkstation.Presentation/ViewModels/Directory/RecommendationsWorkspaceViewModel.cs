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
        State = PageState.Data;
    }

    public ObservableCollection<RecommendationItem> Items { get; }

    [ObservableProperty]
    private RecommendationItem? _selectedItem;

    [ObservableProperty]
    private string _summary;

    [ObservableProperty]
    private string _searchHint = string.Empty;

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
            ErrorText = result.Error ?? "Не удалось получить рекомендации.";
            return;
        }

        Items.Clear();
        foreach (var item in result.Value.Items)
        {
            Items.Add(item);
        }

        SelectedItem = Items.FirstOrDefault();
        Summary = result.Value.Summary;
        State = PageState.Data;
    }

    [RelayCommand]
    private async Task AcceptAsync(RecommendationItem? item)
    {
        if (item is null) return;
        await _service.SetStatusAsync(item.Id, RecommendationStatus.Accepted);
        item.Status = RecommendationStatus.Accepted;
    }

    [RelayCommand]
    private async Task RejectAsync(RecommendationItem? item)
    {
        if (item is null) return;
        await _service.SetStatusAsync(item.Id, RecommendationStatus.Rejected);
        item.Status = RecommendationStatus.Rejected;
    }

    public IReadOnlyList<DirectorySelectionEntryViewModel> GetSelectedEntriesForBatch()
    {
        return Items.Where(x => x.Status is RecommendationStatus.Accepted or RecommendationStatus.Batched)
            .SelectMany(item => item.CandidateEntityIds.Select(id => new DirectorySelectionEntryViewModel(item.EntityType, id, item.Title, item.RecommendedAction, [])))
            .ToArray();
    }
}
