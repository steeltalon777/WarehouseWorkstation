using System.IO;
using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.UIA3;
using Xunit;

namespace WarehouseAIWorkstation.UiTests;

public sealed class AppFixture : IAsyncLifetime
{
    private readonly string _appPath;
    private Application? _app;
    private UIA3Automation? _automation;

    public Window? Window { get; private set; }

    public AppFixture()
    {
        var baseDir = AppContext.BaseDirectory;
        _appPath = Path.GetFullPath(
            Path.Combine(baseDir, "..", "..", "..", "..", "..", "src",
                         "WarehouseAIWorkstation.App", "bin", "Debug", "net8.0-windows",
                         "WarehouseAIWorkstation.App.exe"));

        if (!File.Exists(_appPath))
            throw new FileNotFoundException($"App executable not found at: {_appPath}");
    }

    public async Task InitializeAsync()
    {
        _app = Application.Launch(_appPath);
        _automation = new UIA3Automation();

        var timeout = TimeSpan.FromSeconds(15);
        var deadline = DateTime.UtcNow + timeout;

        while (DateTime.UtcNow < deadline)
        {
            try
            {
                var windows = _app.GetAllTopLevelWindows(_automation);
                var loginWindow = windows.FirstOrDefault(w =>
                    w.Title.Contains("Login", StringComparison.OrdinalIgnoreCase) ||
                    w.Title.Contains("WarehouseAI", StringComparison.OrdinalIgnoreCase));

                if (loginWindow is not null)
                {
                    Window = loginWindow;
                    return;
                }
            }
            catch
            {
            }

            await Task.Delay(400);
        }

        throw new TimeoutException(
            $"App window did not appear within {timeout.TotalSeconds}s. " +
            $"Check that the app builds and runs: {_appPath}");
    }

    public Task DisposeAsync()
    {
        try { Window?.Close(); }
        catch { }

        try { _app?.Close(); }
        catch { }

        _app?.Dispose();
        _automation?.Dispose();
        return Task.CompletedTask;
    }
}
