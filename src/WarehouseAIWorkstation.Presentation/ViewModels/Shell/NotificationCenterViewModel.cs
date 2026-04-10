using System.Collections.ObjectModel;

namespace WarehouseAIWorkstation.Presentation.ViewModels.Shell;

public sealed class NotificationCenterViewModel : ViewModelBase
{
    public ObservableCollection<string> Notifications { get; } =
    [
        "Диагностика обновлена 1 мин назад",
        "Найдены рекомендации с приоритетом warning"
    ];

    public void Push(string message)
    {
        Notifications.Insert(0, message);

        while (Notifications.Count > 6)
        {
            Notifications.RemoveAt(Notifications.Count - 1);
        }
    }
}

