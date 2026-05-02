using WarehouseAIWorkstation.Application.Models;
using WarehouseAIWorkstation.Domain.Enums;
using WarehouseAIWorkstation.Domain.Models;
using WarehouseAIWorkstation.Domain.Settings;
using WarehouseAIWorkstation.Integrations.AI.Models;
using WarehouseAIWorkstation.Integrations.Sync.Models;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Application.Services;

public interface INavigationService
{
    object? CurrentPageViewModel { get; }

    AppPageKey CurrentPageKey { get; }

    event EventHandler? CurrentPageChanged;

    void Navigate(AppPageKey pageKey);
}

public interface INavigationGuardService
{
    bool IsNavigationBlocked { get; }

    string BlockReason { get; }

    void SetBlock(string reason);

    void ClearBlock();
}

public interface IStartupNavigationRequest
{
    void RequestOpenSettings();

    bool ConsumeOpenSettingsRequest();
}

public interface IChatSessionService
{
    Task<IReadOnlyList<ChatSessionSummary>> GetRecentSessionsAsync(CancellationToken cancellationToken = default);
}

public interface IAttachmentWorkflowService
{
    Task<IReadOnlyList<AttachmentInfo>> GetAttachmentsAsync(CancellationToken cancellationToken = default);
}

public interface IEvidenceWorkflowService
{
    Task<Result> RefreshEvidenceAsync(CancellationToken cancellationToken = default);
}

public interface IRecommendationWorkflowService
{
    Task<IReadOnlyList<RecommendationInfo>> GetRecommendationsAsync(CancellationToken cancellationToken = default);
}

public interface IDiagnosticsService
{
    Task<Result<SyncCheckResult>> CheckSyncServerAsync(CancellationToken cancellationToken = default);

    Task<Result<AiProviderCheckResult>> CheckAiProviderAsync(CancellationToken cancellationToken = default);

    Task<Result<SyncAuthIdentityResult>> CheckAiIdentityAsync(CancellationToken cancellationToken = default);

    Task<Result<DiagnosticsSummary>> CheckAllAsync(CancellationToken cancellationToken = default);
}

public interface IAiModelCatalogService
{
    Task<Result<IReadOnlyList<string>>> GetAvailableModelsAsync(
        string providerType,
        string baseUrl,
        string apiKey,
        CancellationToken cancellationToken = default);
}

public interface ISettingsService
{
    Task<Result<AppSettings>> LoadAsync(CancellationToken cancellationToken = default);

    Task<Result> SaveAsync(AppSettings settings, SecretSettings secrets, CancellationToken cancellationToken = default);

    Task<Result<AppSettings>> ResetToDefaultsAsync(CancellationToken cancellationToken = default);

    Task<Result<SecretSettings>> LoadSecretsAsync(CancellationToken cancellationToken = default);
}

public interface IToolExecutionHistoryService
{
    Task<IReadOnlyList<ToolLogEntry>> GetToolRunsAsync(CancellationToken cancellationToken = default);

    Task AddToolRunAsync(ToolLogEntry entry, CancellationToken cancellationToken = default);
}
