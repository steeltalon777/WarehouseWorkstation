namespace WarehouseAIWorkstation.Domain.Bootstrap;

/// <summary>
/// Состояние bootstrap процесса.
/// </summary>
public enum BootstrapState
{
    /// <summary>
    /// Bootstrap не завершён (первый запуск или сброс).
    /// </summary>
    NotCompleted = 0,

    /// <summary>
    /// Bootstrap успешно завершён, клиент готов к работе.
    /// </summary>
    Completed = 1
}
