using System.Collections.ObjectModel;
using WarehouseAIWorkstation.Presentation.Navigation;

namespace WarehouseAIWorkstation.Presentation.ViewModels.Shell;

public sealed class NavigationViewModel : ViewModelBase
{
    public NavigationViewModel(ObservableCollection<NavigationItemViewModel> items)
    {
        Items = items;
    }

    public ObservableCollection<NavigationItemViewModel> Items { get; }
}
