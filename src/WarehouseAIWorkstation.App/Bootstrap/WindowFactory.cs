using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using WarehouseAIWorkstation.Presentation.ViewModels.Shell;

namespace WarehouseAIWorkstation.App.Bootstrap;

public static class WindowFactory
{
    public static ShellWindow CreateShellWindow(IServiceProvider serviceProvider)
    {
        var logger = serviceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(WindowFactory));
        logger.LogDebug("Resolving ShellViewModel and constructing ShellWindow");

        var shellWindow = new ShellWindow
        {
            DataContext = serviceProvider.GetRequiredService<ShellViewModel>()
        };

        logger.LogInformation("Shell window instance created");
        return shellWindow;
    }
}
