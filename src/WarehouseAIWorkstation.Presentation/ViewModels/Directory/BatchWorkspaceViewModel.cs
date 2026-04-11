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
            BatchActionType.Update,
            BatchActionType.Deactivate,
            BatchActionType.DeleteInactive,
            BatchActionType.Reparent,
            BatchActionType.Normalize
        ];
        SelectedAction = BatchActionType.Deactivate;
        State = PageState.Data;
    }

    public ObservableCollection<DirectorySelectionEntryViewModel> SelectedEntries { get; }
    public ObservableCollection<BatchPreviewRow> PreviewRows { get; }
    public ObservableCollection<string> Warnings { get; }
    public ObservableCollection<string> ValidationIssues { get; }
    public IReadOnlyList<BatchActionType> AvailableActions { get; }

    [ObservableProperty]
    private BatchActionType _selectedAction;

    [ObservableProperty]
    private string _fieldValue = string.Empty;

    [ObservableProperty]
    private string _fieldName = string.Empty;

    [ObservableProperty]
    private string _statusMessage = "Batch preview not built.";

    public void ReplaceSelection(IEnumerable<DirectorySelectionEntryViewModel> entries)
    {
        SelectedEntries.Clear();
        foreach (var entry in entries)
        {
            SelectedEntries.Add(entry);
        }
    }

    [RelayCommand]
    private async Task BuildPreviewAsync()
    {
        var proposal = BuildProposal();
        var result = await _service.BuildPreviewAsync(proposal);
        if (!result.IsSuccess || result.Value is null)
        {
            State = PageState.Error;
            ErrorText = result.Error ?? "Не удалось построить batch preview.";
            return;
        }

        PreviewRows.Clear();
        foreach (var row in result.Value.PreviewRows)
        {
            PreviewRows.Add(row);
        }

        Warnings.Clear();
        foreach (var warning in result.Value.Warnings)
        {
            Warnings.Add(warning);
        }

        ValidationIssues.Clear();
        foreach (var issue in result.Value.ValidationIssues)
        {
            ValidationIssues.Add(issue);
        }

        StatusMessage = $"Preview rows: {PreviewRows.Count}";
        State = PageState.Data;
        ErrorText = string.Empty;
    }

    [RelayCommand]
    private async Task ApplyAsync()
    {
        var proposal = BuildProposal();
        var result = await _service.ApplyAsync(proposal);
        if (!result.IsSuccess)
        {
            State = PageState.Error;
            ErrorText = result.Error ?? "Не удалось применить batch.";
            return;
        }

        await BuildPreviewAsync();
        StatusMessage = "Batch applied.";
    }

    [RelayCommand]
    private void ClearSelection()
    {
        SelectedEntries.Clear();
        PreviewRows.Clear();
        Warnings.Clear();
        ValidationIssues.Clear();
        StatusMessage = "Selection cleared.";
    }

    private BatchProposal BuildProposal()
    {
        var entityType = SelectedEntries.Count == 0 ? DirectoryEntityType.Item : SelectedEntries.GroupBy(x => x.EntityType).OrderByDescending(x => x.Count()).First().Key;
        var fieldUpdates = new Dictionary<string, string?>();
        if (!string.IsNullOrWhiteSpace(FieldName))
        {
            fieldUpdates[FieldName.Trim()] = string.IsNullOrWhiteSpace(FieldValue) ? null : FieldValue.Trim();
        }

        return new BatchProposal
        {
            EntityType = entityType,
            PlannedAction = SelectedAction,
            SelectedEntityIds = SelectedEntries.Select(x => x.EntityId).ToArray(),
            FieldUpdates = fieldUpdates
        };
    }
}
