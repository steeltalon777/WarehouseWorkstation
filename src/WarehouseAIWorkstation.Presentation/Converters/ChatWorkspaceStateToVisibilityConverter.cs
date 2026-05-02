using System.Globalization;
using System.Windows.Data;
using WarehouseAIWorkstation.Domain.Chat;

namespace WarehouseAIWorkstation.Presentation.Converters;

public sealed class ChatWorkspaceStateToVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not ChatWorkspaceState state || parameter is not string expected)
        {
            return System.Windows.Visibility.Collapsed;
        }

        return string.Equals(state.ToString(), expected, StringComparison.OrdinalIgnoreCase)
            ? System.Windows.Visibility.Visible
            : System.Windows.Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
}