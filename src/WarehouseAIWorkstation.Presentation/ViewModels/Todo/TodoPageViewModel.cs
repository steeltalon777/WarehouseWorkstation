using WarehouseAIWorkstation.Domain.Enums;

namespace WarehouseAIWorkstation.Presentation.ViewModels.Todo;

public sealed class TodoPageViewModel : PageViewModelBase
{
    public TodoPageViewModel(string title) : base(title)
    {
        State = PageState.Empty;
    }
}
