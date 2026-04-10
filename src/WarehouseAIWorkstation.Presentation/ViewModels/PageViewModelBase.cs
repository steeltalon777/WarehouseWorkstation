using WarehouseAIWorkstation.Domain.Enums;

namespace WarehouseAIWorkstation.Presentation.ViewModels;

public abstract partial class PageViewModelBase(string title) : ViewModelBase
{
    public string Title { get; } = title;

    private PageState _state = PageState.Data;
    public PageState State
    {
        get => _state;
        set => SetProperty(ref _state, value);
    }

    private string _errorText = "";
    public string ErrorText
    {
        get => _errorText;
        set => SetProperty(ref _errorText, value);
    }
}
