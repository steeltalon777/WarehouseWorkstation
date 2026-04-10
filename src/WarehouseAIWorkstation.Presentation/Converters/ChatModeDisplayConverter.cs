using System.Globalization;
using System.Windows.Data;
using WarehouseAIWorkstation.Domain.Chat;
using WarehouseAIWorkstation.Presentation.ViewModels.Chat;

namespace WarehouseAIWorkstation.Presentation.Converters;

public sealed class ChatModeDisplayConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is ChatMode mode
            ? ChatWorkspaceViewModel.ToModeDisplay(mode)
            : string.Empty;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
