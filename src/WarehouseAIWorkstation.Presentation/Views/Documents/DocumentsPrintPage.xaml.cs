using System.Windows.Controls;
using WarehouseAIWorkstation.Presentation.ViewModels.Documents;

namespace WarehouseAIWorkstation.Presentation.Views.Documents;

public partial class DocumentsPrintPage : UserControl
{
    public DocumentsPrintPage()
    {
        InitializeComponent();

        Loaded += (s, e) =>
        {
            if (DataContext is DocumentsPrintPageViewModel vm)
            {
                vm.PropertyChanged += (s2, e2) =>
                {
                    if (e2.PropertyName == nameof(DocumentsPrintPageViewModel.PreviewHtml))
                    {
                        PreviewWebBrowser.NavigateToString(vm.PreviewHtml);
                    }
                };
            }
        };
    }
}
