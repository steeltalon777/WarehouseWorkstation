using System.Globalization;
using System.Windows.Data;
using WarehouseAIWorkstation.Domain.Chat;
using WarehouseAIWorkstation.Presentation.ViewModels.Chat;

namespace WarehouseAIWorkstation.Presentation.Converters;

public sealed class ChatResponseStyleDisplayConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is ChatResponseStyle responseStyle
            ? ChatWorkspaceViewModel.ToResponseStyleDisplay(responseStyle)
            : string.Empty;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
