using CommunityToolkit.Mvvm.ComponentModel;
using WarehouseAIWorkstation.Presentation.Resources;

namespace WarehouseAIWorkstation.Presentation.ViewModels.Bootstrap;

public sealed partial class BootstrapStepStatusViewModel : ObservableObject
{
    public BootstrapStepStatusViewModel(string stepName, string displayName)
    {
        StepName = stepName;
        DisplayName = displayName;
        _statusText = UiStrings.Bootstrap_Pending;
    }

    public string StepName { get; }

    public string DisplayName { get; }

    [ObservableProperty]
    private string _statusText;

    [ObservableProperty]
    private bool _isSuccessful;

    [ObservableProperty]
    private bool _hasResult;

    public void Reset()
    {
        StatusText = UiStrings.Bootstrap_Pending;
        IsSuccessful = false;
        HasResult = false;
    }

    public void ApplySuccess()
    {
        StatusText = UiStrings.Yes;
        IsSuccessful = true;
        HasResult = true;
    }

    public void ApplyFailure(string? errorMessage)
    {
        StatusText = string.IsNullOrWhiteSpace(errorMessage) ? UiStrings.No : errorMessage;
        IsSuccessful = false;
        HasResult = true;
    }
}
