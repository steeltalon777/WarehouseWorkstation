using System.Windows.Threading;
using WarehouseAIWorkstation.Presentation.Views.Balances;
using WarehouseAIWorkstation.Presentation.Views.Operations;
using WarehouseAIWorkstation.Presentation.Views.Documents;
using Xunit;
using WpfApp = System.Windows.Application;
using WpfShutdown = System.Windows.ShutdownMode;
using WpfResDict = System.Windows.ResourceDictionary;

namespace WarehouseAIWorkstation.UnitTests.ViewModels;

public sealed class WpfSmokeGateTests
{
    private static Thread? _staThread;
    private static Dispatcher? _dispatcher;
    static WpfSmokeGateTests()
    {
        var ready = new ManualResetEventSlim();
        _staThread = new Thread(() =>
        {
            var app = new WpfApp { ShutdownMode = WpfShutdown.OnExplicitShutdown };
            app.Resources.MergedDictionaries.Add(
                new WpfResDict
                {
                    Source = new Uri("/WarehouseAIWorkstation.Presentation;component/Styles/Theme.xaml", UriKind.Relative)
                });
            _dispatcher = Dispatcher.CurrentDispatcher;
            ready.Set();
            Dispatcher.Run();
        });
        _staThread.SetApartmentState(ApartmentState.STA);
        _staThread.IsBackground = true;
        _staThread.Start();
        ready.Wait(TimeSpan.FromSeconds(10));
    }

    [Fact]
    public void BalancesPage_Creation_DoesNotThrow()
    {
        Assert.NotNull(_dispatcher);
        var page = (BalancesPage)_dispatcher!.Invoke(() => new BalancesPage());
        Assert.NotNull(page);
    }

    [Fact]
    public void OperationsPage_Creation_DoesNotThrow()
    {
        Assert.NotNull(_dispatcher);
        var page = (OperationsPage)_dispatcher!.Invoke(() => new OperationsPage());
        Assert.NotNull(page);
    }

    [Fact]
    public void DocumentsPrintPage_Creation_DoesNotThrow()
    {
        Assert.NotNull(_dispatcher);
        var page = (DocumentsPrintPage)_dispatcher!.Invoke(() => new DocumentsPrintPage());
        Assert.NotNull(page);
    }
}
