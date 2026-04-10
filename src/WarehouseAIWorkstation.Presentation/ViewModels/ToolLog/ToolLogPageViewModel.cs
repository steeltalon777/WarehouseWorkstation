using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Application.Services;
using WarehouseAIWorkstation.Domain.Enums;
using WarehouseAIWorkstation.Domain.Models;
using WarehouseAIWorkstation.Domain.Tools;

namespace WarehouseAIWorkstation.Presentation.ViewModels.ToolLog;

public sealed partial class ToolLogPageViewModel : PageViewModelBase
{
    private readonly IToolExecutionHistoryService _toolExecutionHistoryService;
    private readonly IToolRegistry _toolRegistry;

    public ToolLogPageViewModel(
        IToolExecutionHistoryService toolExecutionHistoryService,
        IToolRegistry toolRegistry) : base("Журнал tools")
    {
        _toolExecutionHistoryService = toolExecutionHistoryService;
        _toolRegistry = toolRegistry;

        AvailableTools = new ObservableCollection<ToolDefinition>(_toolRegistry.GetAvailableTools());
        ToolRuns = new ObservableCollection<ToolLogEntry>();
        State = PageState.Data;
        _ = ReloadAsync();
    }

    public ObservableCollection<ToolDefinition> AvailableTools { get; }

    public ObservableCollection<ToolLogEntry> ToolRuns { get; }

    private ToolLogEntry? _selectedToolRun;
    public ToolLogEntry? SelectedToolRun
    {
        get => _selectedToolRun;
        set => SetProperty(ref _selectedToolRun, value);
    }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        await ReloadAsync();
    }

    private async Task ReloadAsync()
    {
        State = PageState.Loading;
        ErrorText = string.Empty;

        try
        {
            var runs = await _toolExecutionHistoryService.GetToolRunsAsync();
            ToolRuns.Clear();
            foreach (var run in runs)
            {
                ToolRuns.Add(run);
            }

            SelectedToolRun = ToolRuns.FirstOrDefault();
            State = PageState.Data;
        }
        catch (Exception exception)
        {
            State = PageState.Error;
            ErrorText = exception.Message;
        }
    }
}
