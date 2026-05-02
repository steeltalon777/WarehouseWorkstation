using System.Windows.Controls;

namespace WarehouseAIWorkstation.Presentation.Views.Balances;

public partial class BalancesPage : UserControl
{
    public BalancesPage()
    {
        InitializeComponent();
        Loaded += (s, e) =>
        {
            if (DataContext is ViewModels.Balances.BalancesPageViewModel vm)
            {
                vm.InitializeAutoRefresh();
            }
        };
    }
}
