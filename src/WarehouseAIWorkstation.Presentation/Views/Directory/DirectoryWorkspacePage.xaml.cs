using System.Windows;
using System.Windows.Controls;
using WarehouseAIWorkstation.Domain.Enums;
using WarehouseAIWorkstation.Presentation.ViewModels.Directory;

namespace WarehouseAIWorkstation.Presentation.Views.Directory;

public partial class DirectoryWorkspacePage : UserControl
{
    public DirectoryWorkspacePage()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is DirectoryWorkspaceViewModel vm)
        {
            try
            {
                await vm.InitializeAsync();
            }
            catch (Exception ex)
            {
                vm.ErrorText = $"Initialization failed: {ex.Message}";
                vm.StatusMessage = "Initialization failed";
                vm.State = PageState.Error;
            }
        }
    }
}
