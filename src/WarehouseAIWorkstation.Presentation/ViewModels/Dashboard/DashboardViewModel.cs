using WarehouseAIWorkstation.Domain.Enums;

namespace WarehouseAIWorkstation.Presentation.ViewModels.Dashboard;

public sealed class DashboardViewModel : PageViewModelBase
{
    public DashboardViewModel() : base("Главная")
    {
        State = PageState.Data;
    }
}
