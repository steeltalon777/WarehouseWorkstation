using Microsoft.Extensions.DependencyInjection;
using WarehouseAIWorkstation.Application.Services;
using WarehouseAIWorkstation.Domain.Enums;
using WarehouseAIWorkstation.Presentation.ViewModels.Attachments;
using WarehouseAIWorkstation.Presentation.ViewModels.Balances;
using WarehouseAIWorkstation.Presentation.ViewModels.Chat;
using WarehouseAIWorkstation.Presentation.ViewModels.Directory;
using WarehouseAIWorkstation.Presentation.ViewModels.Dashboard;
using WarehouseAIWorkstation.Presentation.ViewModels.Diagnostics;
using WarehouseAIWorkstation.Presentation.ViewModels.Documents;
using WarehouseAIWorkstation.Presentation.ViewModels.Evidence;
using WarehouseAIWorkstation.Presentation.ViewModels.Operations;
using WarehouseAIWorkstation.Presentation.ViewModels.Recommendations;
using WarehouseAIWorkstation.Presentation.ViewModels.Settings;
using WarehouseAIWorkstation.Presentation.ViewModels.ToolLog;

namespace WarehouseAIWorkstation.App.Bootstrap;

public static class NavigationExtensions
{
    public static IServiceCollection AddNavigation(this IServiceCollection services)
    {
        services.AddSingleton<IReadOnlyDictionary<AppPageKey, object>>(provider =>
        {
            return new Dictionary<AppPageKey, object>
            {
                [AppPageKey.Dashboard] = provider.GetRequiredService<DashboardViewModel>(),
                [AppPageKey.Chat] = provider.GetRequiredService<ChatWorkspaceViewModel>(),
                [AppPageKey.DirectoryWorkspace] = provider.GetRequiredService<DirectoryWorkspaceViewModel>(),
                [AppPageKey.Attachments] = provider.GetRequiredService<AttachmentPageViewModel>(),
                [AppPageKey.Evidence] = provider.GetRequiredService<EvidencePageViewModel>(),
                [AppPageKey.Recommendations] = provider.GetRequiredService<RecommendationsPageViewModel>(),
                [AppPageKey.ToolLog] = provider.GetRequiredService<ToolLogPageViewModel>(),
                [AppPageKey.Diagnostics] = provider.GetRequiredService<DiagnosticsPageViewModel>(),
                [AppPageKey.Settings] = provider.GetRequiredService<SettingsPageViewModel>(),

                // Stage 4: Root Administration
                [AppPageKey.RootSync] = provider.GetRequiredService<SyncSettingsViewModel>(),
                [AppPageKey.RootAi] = provider.GetRequiredService<AiSettingsViewModel>(),
                [AppPageKey.RootLocalUsers] = provider.GetRequiredService<LocalUserManagementViewModel>(),
                [AppPageKey.RootLogsDiagnostics] = provider.GetRequiredService<LogsDiagnosticsViewModel>(),

                // Stage 7: Workspace Modules
                [AppPageKey.Balances] = provider.GetRequiredService<BalancesPageViewModel>(),
                [AppPageKey.Operations] = provider.GetRequiredService<OperationsPageViewModel>(),
                [AppPageKey.DocumentsPrint] = provider.GetRequiredService<DocumentsPrintPageViewModel>()
            };
        });

        services.AddSingleton<INavigationService, NavigationService>();

        return services;
    }
}

