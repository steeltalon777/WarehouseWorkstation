using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using WarehouseAIWorkstation.Presentation.ViewModels.Bootstrap;
using WarehouseAIWorkstation.Presentation.ViewModels.Shell;

namespace WarehouseAIWorkstation.App.Bootstrap;

public static class WindowFactory
{
    public static ShellWindow CreateShellWindow(IServiceProvider serviceProvider)
    {
        var logger = serviceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(WindowFactory));
        logger.LogDebug("Resolving ShellViewModel and constructing ShellWindow");

        var shellWindow = new ShellWindow(serviceProvider, serviceProvider.GetRequiredService<ILogger<ShellWindow>>())
        {
            DataContext = serviceProvider.GetRequiredService<ShellViewModel>()
        };

        logger.LogInformation("Shell window instance created");
        return shellWindow;
    }

    public static BootstrapWizardWindow CreateBootstrapWizardWindow(IServiceProvider serviceProvider)
    {
        var logger = serviceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(WindowFactory));
        logger.LogDebug("Resolving BootstrapWizardViewModel and constructing BootstrapWizardWindow");

        var bootstrapWindow = new BootstrapWizardWindow
        {
            DataContext = serviceProvider.GetRequiredService<BootstrapWizardViewModel>()
        };

        logger.LogInformation("Bootstrap wizard window instance created");
        return bootstrapWindow;
    }
}
