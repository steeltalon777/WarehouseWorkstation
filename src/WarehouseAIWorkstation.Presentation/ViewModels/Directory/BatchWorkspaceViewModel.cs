using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Domain.Directory;
using WarehouseAIWorkstation.Domain.Enums;

namespace WarehouseAIWorkstation.Presentation.ViewModels.Directory;

public sealed partial class BatchWorkspaceViewModel : PageViewModelBase
{
    private readonly IBatchDirectoryService _service;

    public BatchWorkspaceViewModel(IBatchDirectoryService service) : base("Batch Workspace")
    {
        _service = service;
        SelectedEntries = [];
        PreviewRows = [];
        Warnings = [];
        ValidationIssues = [];
        AvailableActions =
        [
            BatchActionType.Create,
            BatchActionType.Update,
            BatchActionType.Deactivate,
            BatchActionType.DeleteInactive,
            BatchActionType.Reparent,
            BatchActionType.Normalize
        ];
        AvailableEntityTypes =
        [
            DirectoryEntityType.Item,
            DirectoryEntityType.Category,
            DirectoryEntityType.Unit
        ];
        SelectedAction = BatchActionType.Update;
        SelectedEntityType = DirectoryEntityType.Item;
        StatusMessage = "Batch preview not built.";
        SelectedEntries.CollectionChanged += (_, _) => NotifySelectionChanged();
        State = PageState.Data;
    }

    public ObservableCollection<DirectorySelectionEntryViewModel> SelectedEntries { get; }
    public ObservableCollection<BatchPreviewRow> PreviewRows { get; }
    public ObservableCollection<string> Warnings { get; }
    public ObservableCollection<string> ValidationIssues { get; }
    public IReadOnlyList<BatchActionType> AvailableActions { get; }
    public IReadOnlyList<DirectoryEntityType> AvailableEntityTypes { get; }

    public Func<Task>? AfterApplyAsync { get; set; }

    [ObservableProperty]
    private DirectoryEntityType _selectedEntityType;

    [ObservableProperty]
    private BatchActionType _selectedAction;

    [ObservableProperty]
    private string _fieldValue = string.Empty;

    [ObservableProperty]
    private string _fieldName = string.Empty;

    [ObservableProperty]
    private string _draftRowsText = string.Empty;

    [ObservableProperty]
    private string _statusMessage;

    public string DraftRowsHint => SelectedEntityType switch
    {
        DirectoryEntityType.Item => "Create item rows: name | sku | category | unit | description",
        DirectoryEntityType.Category => "Create category rows: name | parent | code",
        DirectoryEntityType.Unit => "Create unit rows: name | symbol | sort_order",
        _ => "Create rows: one entity per line"
    };

    public int ActiveSelectionCount => SelectedEntries.Count(entry => entry.EntityType == SelectedEntityType);

    public string SelectionSummary => $"Selected for {SelectedEntityType}: {ActiveSelectionCount}. Total staged: {SelectedEntries.Count}.";

    partial void OnSelectedEntityTypeChanged(DirectoryEntityType value)
    {
        OnPropertyChanged(nameof(DraftRowsHint));
        OnPropertyChanged(nameof(SelectionSummary));
    }

    public void ReplaceSelection(IEnumerable<DirectorySelectionEntryViewModel> entries)
    {
        SelectedEntries.Clear();
        foreach (var entry in entries)
        {
            SelectedEntries.Add(entry);
        }

        var majority = SelectedEntries
            .GroupBy(static entry => entry.EntityType)
            .OrderByDescending(static group => group.Count())
            .Select(static group => group.Key)
            .FirstOrDefault();

        if (SelectedEntries.Count > 0)
        {
            SelectedEntityType = majority;
        }

        StatusMessage = SelectionSummary;
    }

    [RelayCommand]
    private async Task BuildPreviewAsync()
    {
        State = PageState.Loading;
        ErrorText = string.Empty;
        var result = await _service.BuildPreviewAsync(BuildProposal());
        if (!result.IsSuccess || result.Value is null)
        {
            State = PageState.Error;
            ErrorText = result.Error ?? "Failed to build batch preview.";
            return;
        }

        ApplyProposal(result.Value);
        StatusMessage = $"Preview rows: {PreviewRows.Count}. Warnings: {Warnings.Count}. Issues: {ValidationIssues.Count}.";
        State = PageState.Data;
    }

    [RelayCommand]
    private async Task ApplyAsync()
    {
        State = PageState.Loading;
        ErrorText = string.Empty;
        var result = await _service.ApplyAsync(BuildProposal());
        if (!result.IsSuccess || result.Value is null)
        {
            State = PageState.Error;
            ErrorText = result.Error ?? "Failed to apply batch.";
            return;
        }

        ApplyProposal(result.Value);

        if (AfterApplyAsync is not null)
        {
            await AfterApplyAsync();
        }

        if (SelectedAction == BatchActionType.Create)
        {
            DraftRowsText = string.Empty;
        }

        SelectedEntries.Clear();
        StatusMessage = "Batch applied.";
        State = PageState.Data;
    }

    [RelayCommand]
    private void ClearSelection()
    {
        SelectedEntries.Clear();
        PreviewRows.Clear();
        Warnings.Clear();
        ValidationIssues.Clear();
        DraftRowsText = string.Empty;
        StatusMessage = "Selection cleared.";
        State = PageState.Data;
        ErrorText = string.Empty;
        NotifySelectionChanged();
    }

    private void ApplyProposal(BatchProposal proposal)
    {
        PreviewRows.Clear();
        foreach (var row in proposal.PreviewRows)
        {
            PreviewRows.Add(row);
        }

        Warnings.Clear();
        foreach (var warning in proposal.Warnings)
        {
            Warnings.Add(warning);
        }

        ValidationIssues.Clear();
        foreach (var issue in proposal.ValidationIssues)
        {
            ValidationIssues.Add(issue);
        }
    }

    private BatchProposal BuildProposal()
    {
        var fieldUpdates = new Dictionary<string, string?>();
        if (!string.IsNullOrWhiteSpace(FieldName))
        {
            fieldUpdates[FieldName.Trim()] = string.IsNullOrWhiteSpace(FieldValue) ? null : FieldValue.Trim();
        }

        return new BatchProposal
        {
            EntityType = SelectedEntityType,
            PlannedAction = SelectedAction,
            SelectedEntityIds = SelectedEntries
                .Where(entry => entry.EntityType == SelectedEntityType)
                .Select(entry => entry.EntityId)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray(),
            FieldUpdates = fieldUpdates,
            DraftRows = ParseDraftRows(),
            Source = "desktop-workspace"
        };
    }

    private IReadOnlyList<string> ParseDraftRows()
    {
        if (string.IsNullOrWhiteSpace(DraftRowsText))
        {
            return Array.Empty<string>();
        }

        return DraftRowsText
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    private void NotifySelectionChanged()
    {
        OnPropertyChanged(nameof(ActiveSelectionCount));
        OnPropertyChanged(nameof(SelectionSummary));
    }
}
