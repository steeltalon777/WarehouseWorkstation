using Serilog;
using WarehouseAIWorkstation.Domain.Contracts;
using WarehouseAIWorkstation.Domain.Enums;
using WarehouseAIWorkstation.Domain.Sync;
using WarehouseAIWorkstation.Domain.Tools;
using WarehouseAIWorkstation.Application.Contracts;

namespace WarehouseAIWorkstation.Application.Services;

/// <summary>
/// Сервис проверки прав доступа и аудита действий пользователя.
/// </summary>
public sealed class RoleAwareActionValidator
{
    private readonly ICurrentSessionService _sessionService;
    private readonly IToolLogRepository _toolLogRepository;
    private readonly ILogger _logger;

    public RoleAwareActionValidator(
        ICurrentSessionService sessionService,
        IToolLogRepository toolLogRepository,
        ILogger logger)
    {
        _sessionService = sessionService;
        _toolLogRepository = toolLogRepository;
        _logger = logger.ForContext<RoleAwareActionValidator>();
    }

    /// <summary>
    /// Проверка прав на создание операции.
    /// </summary>
    public bool CanCreateOperation(out string reason)
    {
        var session = _sessionService.CurrentSession;
        if (session is null)
        {
            reason = "Нет активной сессии";
            return false;
        }

        var role = session.Role?.ToLowerInvariant() ?? string.Empty;
        if (role is "warehouseman")
        {
            reason = "Роль 'warehouseman' не может создавать операции";
            _logger.Warning("User {User} denied operation creation: {Reason}", session.Username, reason);
            return false;
        }

        reason = string.Empty;
        return true;
    }

    /// <summary>
    /// Проверка прав на создание/сохранение документов.
    /// </summary>
    public bool CanCreateDocument(out string reason)
    {
        var session = _sessionService.CurrentSession;
        if (session is null)
        {
            reason = "Нет активной сессии";
            return false;
        }

        var role = session.Role?.ToLowerInvariant() ?? string.Empty;
        if (role is "warehouseman")
        {
            reason = "Роль 'warehouseman' не может создавать документы";
            _logger.Warning("User {User} denied document creation: {Reason}", session.Username, reason);
            return false;
        }

        reason = string.Empty;
        return true;
    }

    /// <summary>
    /// Проверка прав на просмотр балансов.
    /// </summary>
    public bool CanViewBalances(out string reason)
    {
        var session = _sessionService.CurrentSession;
        if (session is null)
        {
            reason = "Нет активной сессии";
            return false;
        }

        var role = session.Role?.ToLowerInvariant() ?? string.Empty;
        if (role is not ("chief_storekeeper" or "storekeeper" or "warehouseman" or "accountant") && !session.IsRoot)
        {
            reason = $"Роль '{role}' не имеет доступа к балансам";
            return false;
        }

        reason = string.Empty;
        return true;
    }

    /// <summary>
    /// Проверка прав на просмотр операций.
    /// </summary>
    public bool CanViewOperations(out string reason)
    {
        var session = _sessionService.CurrentSession;
        if (session is null)
        {
            reason = "Нет активной сессии";
            return false;
        }

        var role = session.Role?.ToLowerInvariant() ?? string.Empty;
        if (role is not ("chief_storekeeper" or "storekeeper" or "accountant") && !session.IsRoot)
        {
            reason = $"Роль '{role}' не имеет доступа к операциям";
            return false;
        }

        reason = string.Empty;
        return true;
    }

    /// <summary>
    /// Проверка прав на просмотр документов/печати.
    /// </summary>
    public bool CanViewDocuments(out string reason)
    {
        var session = _sessionService.CurrentSession;
        if (session is null)
        {
            reason = "Нет активной сессии";
            return false;
        }

        var role = session.Role?.ToLowerInvariant() ?? string.Empty;
        if (role is not ("chief_storekeeper" or "storekeeper" or "accountant") && !session.IsRoot)
        {
            reason = $"Роль '{role}' не имеет доступа к документам";
            return false;
        }

        reason = string.Empty;
        return true;
    }

    /// <summary>
    /// Запись аудита действия в ToolLog.
    /// </summary>
    public async Task AuditActionAsync(string action, string details, CancellationToken ct = default)
    {
        var session = _sessionService.CurrentSession;
        if (session is null) return;

        try
        {
            var entry = new ToolLogEntry
            {
                InvocationId = Guid.NewGuid().ToString("N"),
                ToolName = $"audit:{action}",
                Status = ToolInvocationStatus.Success,
                Summary = $"User: {session.Username}, Role: {session.Role}",
                Data = details,
                ExecutedAt = DateTime.UtcNow
            };

            await _toolLogRepository.AddEntryAsync(entry, ct);

            _logger.Information("Audit: User {User} ({Role}) performed {Action}: {Details}",
                session.Username, session.Role, action, details);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to write audit entry for {User}: {Action}", session.Username, action);
        }
    }
}
