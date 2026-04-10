using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Serilog;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Application.Services;
using WarehouseAIWorkstation.Domain.Settings;
using WarehouseAIWorkstation.Infrastructure.Secrets;
using WarehouseAIWorkstation.Infrastructure.Settings;
using WarehouseAIWorkstation.Integrations.AI.Clients;
using WarehouseAIWorkstation.Integrations.Sync.Clients;
using WarehouseAIWorkstation.Presentation.ViewModels.Attachments;
using WarehouseAIWorkstation.Presentation.ViewModels.Chat;
using WarehouseAIWorkstation.Presentation.ViewModels.Dashboard;
using WarehouseAIWorkstation.Presentation.ViewModels.Diagnostics;
using WarehouseAIWorkstation.Presentation.ViewModels.Evidence;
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
        services.AddSingleton<IChatSessionStore, InMemoryChatSessionStore>();
        services.AddSingleton<IToolExecutionHistoryService, InMemoryToolExecutionHistoryService>();

        services.AddHttpClient<ISyncDiagnosticsClient, SyncDiagnosticsClient>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(20);
        });

        services.AddHttpClient<IAuthContextClient, AuthContextClient>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(20);
        });

        services.AddHttpClient<ICatalogReadClient, CatalogReadClient>(client =>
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
        services.AddSingleton<AttachmentPageViewModel>();
        services.AddSingleton<EvidencePageViewModel>();
        services.AddSingleton<RecommendationsPageViewModel>();
        services.AddSingleton<ToolLogPageViewModel>();
        services.AddSingleton<DiagnosticsPageViewModel>();
        services.AddSingleton<SettingsPageViewModel>();

        services.AddNavigation();
        services.AddSingleton<ShellViewModel>();

        Log.Information("Service registration completed");
        return services;
    }
}
