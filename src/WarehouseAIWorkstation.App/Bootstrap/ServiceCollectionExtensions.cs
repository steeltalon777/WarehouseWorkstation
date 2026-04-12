using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Serilog;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Application.Services;
using WarehouseAIWorkstation.Domain.Bootstrap;
using WarehouseAIWorkstation.Domain.Contracts;
using WarehouseAIWorkstation.Domain.Settings;
using WarehouseAIWorkstation.Domain.Storage;
using WarehouseAIWorkstation.Domain.Users;
using WarehouseAIWorkstation.Infrastructure.Bootstrap;
using WarehouseAIWorkstation.Infrastructure.Secrets;
using WarehouseAIWorkstation.Infrastructure.Settings;
using WarehouseAIWorkstation.Infrastructure.Storage;
using WarehouseAIWorkstation.Infrastructure.Storage.Repositories;
using WarehouseAIWorkstation.Integrations.AI.Clients;
using WarehouseAIWorkstation.Integrations.Sync.Clients;
using WarehouseAIWorkstation.Infrastructure.Security;
using WarehouseAIWorkstation.Infrastructure.Users;
using WarehouseAIWorkstation.Presentation.ViewModels.Attachments;
using WarehouseAIWorkstation.Presentation.ViewModels.Bootstrap;
using WarehouseAIWorkstation.Presentation.ViewModels.Chat;
using WarehouseAIWorkstation.Presentation.ViewModels.Directory;
using WarehouseAIWorkstation.Presentation.ViewModels.Dashboard;
using WarehouseAIWorkstation.Presentation.ViewModels.Diagnostics;
using WarehouseAIWorkstation.Presentation.ViewModels.Evidence;
using WarehouseAIWorkstation.Presentation.ViewModels.Login;
using WarehouseAIWorkstation.Presentation.ViewModels.Recommendations;
using WarehouseAIWorkstation.Presentation.ViewModels.Settings;
using WarehouseAIWorkstation.Presentation.ViewModels.Shell;
using WarehouseAIWorkstation.Presentation.ViewModels.ToolLog;

namespace WarehouseAIWorkstation.App.Bootstrap;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddWarehouseAiWorkstation(this IServiceCollection services)
    {
        Log.Debug("Configuring validators, stores, services, HTTP clients, and view models");

        services.AddSingleton<IValidator<AppSettings>, AppSettingsValidator>();

        services.AddSingleton<ISettingsStore, JsonSettingsStore>();
        services.AddSingleton<ISecretStore, LocalProtectedSecretStore>();
        services.AddSingleton<IBootstrapStateStore, JsonBootstrapStateStore>();

        services.AddSingleton<IChatSessionService, StubChatSessionService>();
        services.AddSingleton<IAttachmentWorkflowService, StubAttachmentWorkflowService>();
        services.AddSingleton<IEvidenceWorkflowService, StubEvidenceWorkflowService>();
        services.AddSingleton<IRecommendationWorkflowService, StubRecommendationWorkflowService>();
        services.AddSingleton<ISettingsService, SettingsService>();
        services.AddSingleton<IDiagnosticsService, DiagnosticsService>();
        services.AddSingleton<IAiModelCatalogService, AiModelCatalogService>();
        services.AddSingleton<IAiConversationService, AiConversationService>();
        services.AddSingleton<IDirectoryAuditService, DirectoryAuditService>();
        services.AddSingleton<IDirectoryAuditHeuristics, DirectoryAuditHeuristics>();
        services.AddSingleton<DirectoryWorkspaceService>();
        services.AddSingleton<IItemsDirectoryService>(provider => provider.GetRequiredService<DirectoryWorkspaceService>());
        services.AddSingleton<ICategoriesDirectoryService>(provider => provider.GetRequiredService<DirectoryWorkspaceService>());
        services.AddSingleton<IUnitsDirectoryService>(provider => provider.GetRequiredService<DirectoryWorkspaceService>());
        services.AddSingleton<IBatchDirectoryService>(provider => provider.GetRequiredService<DirectoryWorkspaceService>());
        services.AddSingleton<IRecommendationService>(provider => provider.GetRequiredService<DirectoryWorkspaceService>());
        services.AddSingleton<IDirectoryWorkspaceSyncService>(provider => provider.GetRequiredService<DirectoryWorkspaceService>());
        services.AddSingleton<IConversationRequestBuilder, ConversationRequestBuilder>();
        services.AddSingleton<IToolRegistry, ToolRegistry>();
        services.AddSingleton<IToolExecutor, ToolExecutor>();
        services.AddSingleton<IReadOnlyDirectoryToolService, ReadOnlyDirectoryToolService>();
        services.AddSingleton<ITimeContextService, TimeContextService>();
        services.AddSingleton<ITokenEstimatorService, TokenEstimatorService>();
        services.AddSingleton<IAttachmentIntakeRouter, AttachmentIntakeRouter>();
        services.AddSingleton<IAttachmentSummaryService, AttachmentSummaryService>();
        services.AddSingleton<IAttachmentContextBuilder, AttachmentContextBuilder>();
        services.AddSingleton<IModelProfileService, ModelProfileService>();
        services.AddSingleton<IPromptContextBuilder, PromptContextBuilder>();
        services.AddSingleton<IChatSessionStore, SqliteChatSessionStore>();
        services.AddSingleton<IToolExecutionHistoryService, InMemoryToolExecutionHistoryService>();

        // Stage 4: SQLite Persistent Cache + Sync Foundation
        services.AddSingleton<ISqliteDatabaseFactory, SqliteDatabaseFactory>();
        services.AddSingleton<IStorageDiagnostics, SqliteStorageEngine>();
        services.AddSingleton<IMigrationRunner>(sp => sp.GetRequiredService<SqliteStorageEngine>());

        // Migrations
        services.AddSingleton<IMigration, WarehouseAIWorkstation.Infrastructure.Storage.Migrations.InitialSchemaMigration>();
        services.AddSingleton<IMigration, WarehouseAIWorkstation.Infrastructure.Storage.Migrations.DirectoryWorkspaceSchemaMigration>();

        // Repositories
        services.AddSingleton<ISyncMetadataRepository, SqliteSyncMetadataRepository>();
        services.AddSingleton<IBootstrapSnapshotRepository, SqliteBootstrapSnapshotRepository>();
        services.AddSingleton<IToolLogRepository, SqliteToolLogRepository>();
        services.AddSingleton<IRecommendationRepository, SqliteRecommendationRepository>();
        services.AddSingleton<IDirectoryWorkspaceRepository, SqliteDirectoryWorkspaceRepository>();
        services.AddSingleton<IRequestDraftRepository, SqliteRequestDraftRepository>();
        services.AddSingleton<IAttachmentMetadataRepository, SqliteAttachmentMetadataRepository>();
        services.AddSingleton<IOperationHistoryRepository, SqliteOperationHistoryRepository>();
        services.AddSingleton<IDirectoryRepository, SqliteDirectoryRepository>();
        services.AddSingleton<ISiteRepository, SqliteSiteRepository>();
        services.AddSingleton<IBalanceRepository, SqliteBalanceRepository>();
        services.AddSingleton<ILocalUserStore, SqliteLocalUserStore>();

        // Sync & Refresh Services
        services.AddSingleton<ISyncStateService, SyncStateService>();
        services.AddSingleton<IRefreshOrchestrator, RefreshOrchestrator>();
        services.AddSingleton<IBootstrapSnapshotService, BootstrapSnapshotService>();
        services.AddSingleton<IDiagnosticsExportService, DiagnosticsExportService>();

        // BootstrapSyncClient uses IHttpClientFactory (not HttpClient directly)
        services.AddHttpClient("bootstrap", client => { client.Timeout = TimeSpan.FromSeconds(30); });
        services.AddSingleton<IBootstrapSyncClient, BootstrapSyncClient>();
        services.AddSingleton<IRootEligibilityResolver, RootEligibilityResolver>();
        services.AddSingleton<IBootstrapOrchestrationService, BootstrapOrchestrationService>();
        services.AddSingleton<IStartupFlowResolver, StartupFlowResolver>();
        services.AddSingleton<IBootstrapWizardLauncher, BootstrapWizardLauncher>();

        // Stage 3: Local Users + Login + Role-Aware Shell
        // ILocalUserStore registered above as SqliteLocalUserStore (Stage 4)
        services.AddSingleton<Domain.Users.IPasswordHashService, PasswordHashService>();
        services.AddSingleton<ICurrentSessionService, CurrentSessionService>();
        services.AddSingleton<IAiVisibilityResolver, AiVisibilityResolver>();
        services.AddSingleton<IRoleAwareNavigationResolver, RoleAwareNavigationResolver>();
        services.AddSingleton<ILogoutService, LogoutService>();
        services.AddSingleton<ILoginLauncher, BootstrapLoginLauncher>();
        services.AddHttpClient<IAuthContextRefreshService, AuthContextRefreshService>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(20);
        });
        services.AddSingleton<ILoginService, LoginService>();
        services.AddSingleton<ILocalUserService, LocalUserService>();
        services.AddTransient<LoginViewModel>();
        services.AddTransient<LocalUserManagementViewModel>();

        services.AddHttpClient<ISyncDiagnosticsClient, SyncDiagnosticsClient>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(20);
        });

        services.AddHttpClient<IAuthContextClient, AuthContextClient>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(20);
        });

        services.AddHttpClient<IDeviceTokenValidator, DeviceTokenValidator>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(20);
        });

        services.AddHttpClient<ICatalogReadClient, CatalogReadClient>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(30);
        });

        services.AddHttpClient<ICatalogAdminClient, CatalogAdminClient>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(30);
        });

        services.AddHttpClient<IAiProviderDiagnosticsClient, OpenAiCompatibleDiagnosticsClient>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(20);
        });

        services.AddHttpClient<IAiChatClient, OpenAiCompatibleChatClient>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(90);
        });

        services.AddSingleton<StatusBarViewModel>();
        services.AddSingleton<NotificationCenterViewModel>();
        services.AddSingleton<StatusBarInitializer>();

        services.AddSingleton<DashboardViewModel>();
        services.AddSingleton<ChatWorkspaceViewModel>();
        services.AddSingleton<ItemsPageViewModel>();
        services.AddSingleton<CategoriesPageViewModel>();
        services.AddSingleton<UnitsPageViewModel>();
        services.AddSingleton<TreePageViewModel>();
        services.AddSingleton<BatchWorkspaceViewModel>();
        services.AddSingleton<RecommendationsWorkspaceViewModel>();
        services.AddSingleton<DirectoryWorkspaceViewModel>();
        services.AddSingleton<AttachmentPageViewModel>();
        services.AddSingleton<EvidencePageViewModel>();
        services.AddSingleton<RecommendationsPageViewModel>();
        services.AddSingleton<ToolLogPageViewModel>();
        services.AddSingleton<DiagnosticsPageViewModel>();
        services.AddSingleton<SettingsPageViewModel>();

        // Stage 4: Root Administration ViewModels
        services.AddSingleton<SyncSettingsViewModel>();
        services.AddSingleton<AiSettingsViewModel>();
        services.AddSingleton<LogsDiagnosticsViewModel>();

        services.AddTransient<BootstrapWizardViewModel>();

        services.AddNavigation();
        services.AddSingleton<ShellViewModel>();

        Log.Information("Service registration completed");
        return services;
    }
}
