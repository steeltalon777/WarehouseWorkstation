using Microsoft.Extensions.DependencyInjection;
using WarehouseAIWorkstation.Application.Services;
using WarehouseAIWorkstation.Domain.Enums;
using WarehouseAIWorkstation.Presentation.ViewModels.Attachments;
using WarehouseAIWorkstation.Presentation.ViewModels.Chat;
using WarehouseAIWorkstation.Presentation.ViewModels.Dashboard;
using WarehouseAIWorkstation.Presentation.ViewModels.Diagnostics;
using WarehouseAIWorkstation.Presentation.ViewModels.Evidence;
using WarehouseAIWorkstation.Presentation.ViewModels.Recommendations;
using WarehouseAIWorkstation.Presentation.ViewModels.Settings;
using WarehouseAIWorkstation.Presentation.ViewModels.Todo;
using WarehouseAIWorkstation.Presentation.ViewModels.ToolLog;

namespace WarehouseAIWorkstation.App.Bootstrap;

public static class NavigationExtensions
{
    public static IServiceCollection AddNavigation(this IServiceCollection services)
    {
        services.AddSingleton<IReadOnlyDictionary<AppPageKey, object>>(provider =>
        {
            var operationsTodo = new TodoPageViewModel("Операции");
            var directoriesTodo = new TodoPageViewModel("Справочники");
            var monitoringTodo = new TodoPageViewModel("Мониторинг");

            return new Dictionary<AppPageKey, object>
            {
                [AppPageKey.Dashboard] = provider.GetRequiredService<DashboardViewModel>(),
                [AppPageKey.Chat] = provider.GetRequiredService<ChatWorkspaceViewModel>(),
                [AppPageKey.Attachments] = provider.GetRequiredService<AttachmentPageViewModel>(),
                [AppPageKey.Evidence] = provider.GetRequiredService<EvidencePageViewModel>(),
                [AppPageKey.Recommendations] = provider.GetRequiredService<RecommendationsPageViewModel>(),
                [AppPageKey.ToolLog] = provider.GetRequiredService<ToolLogPageViewModel>(),
                [AppPageKey.Diagnostics] = provider.GetRequiredService<DiagnosticsPageViewModel>(),
                [AppPageKey.Settings] = provider.GetRequiredService<SettingsPageViewModel>(),
                [AppPageKey.OperationsTodo] = operationsTodo,
                [AppPageKey.DirectoriesTodo] = directoriesTodo,
                [AppPageKey.MonitoringTodo] = monitoringTodo
            };
        });

        services.AddSingleton<INavigationService, NavigationService>();

        return services;
    }
}

