using System.IO;
using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.UIA3;

namespace WarehouseAIWorkstation.UiTests;

public class UiTestBase : IDisposable
{
    private readonly string _appPath;

    protected Application? App { get; private set; }
    protected UIA3Automation? Automation { get; private set; }
    protected Window? MainWindow { get; private set; }

    protected UiTestBase()
    {
        var baseDir = AppContext.BaseDirectory;
        _appPath = Path.GetFullPath(
            Path.Combine(baseDir, "..", "..", "..", "..", "..", "src",
                         "WarehouseAIWorkstation.App", "bin", "Debug", "net8.0-windows",
                         "WarehouseAIWorkstation.App.exe"));

        if (!File.Exists(_appPath))
            throw new FileNotFoundException($"App executable not found: {_appPath}");
    }

    protected async Task LaunchAppAsync()
    {
        App = Application.Launch(_appPath);
        Automation = new UIA3Automation();

        var timeout = TimeSpan.FromSeconds(15);
        var deadline = DateTime.UtcNow + timeout;

        while (DateTime.UtcNow < deadline)
        {
            try
            {
                var windows = App.GetAllTopLevelWindows(Automation);
                var loginWindow = windows.FirstOrDefault(w =>
                    w.Title.Contains("Login", StringComparison.OrdinalIgnoreCase) ||
                    w.Title.Contains("WarehouseAI", StringComparison.OrdinalIgnoreCase));

                if (loginWindow is not null)
                {
                    MainWindow = loginWindow;
                    return;
                }
            }
            catch
            {
            }

            await Task.Delay(400);
        }

        throw new TimeoutException($"App window did not appear within {timeout.TotalSeconds}s");
    }

    protected void CloseApp()
    {
        try { MainWindow?.Close(); }
        catch { }

        try { App?.Close(); }
        catch { }

        App?.Dispose();
        Automation?.Dispose();
    }

    public void Dispose()
    {
        CloseApp();
    }
}
