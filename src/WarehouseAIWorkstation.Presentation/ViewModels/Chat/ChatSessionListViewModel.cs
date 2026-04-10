namespace WarehouseAIWorkstation.Presentation.ViewModels.Chat;

public sealed class ChatSessionListViewModel : ViewModelBase
{
    public IReadOnlyList<string> Sessions { get; } =
    [
        "Разбор расхождений по остаткам",
        "Проверка дублей в номенклатуре",
        "Сводка недостающих категорий"
    ];
}
