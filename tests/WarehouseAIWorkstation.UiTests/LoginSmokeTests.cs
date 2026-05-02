using FlaUI.Core.AutomationElements;
using Xunit;

namespace WarehouseAIWorkstation.UiTests;

public sealed class LoginSmokeTests : IClassFixture<AppFixture>
{
    private readonly AppFixture _fixture;

    public LoginSmokeTests(AppFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public void App_Launches_And_Shows_LoginWindow()
    {
        var window = _fixture.Window;
        Assert.NotNull(window);
        Assert.Contains("Login", window!.Title, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void LoginWindow_Has_TitleBar()
    {
        var titleBar = _fixture.Window?.FindFirstDescendant(cf => cf.ByControlType(FlaUI.Core.Definitions.ControlType.TitleBar));
        Assert.NotNull(titleBar);
    }

    [Fact]
    public void LoginWindow_Has_CloseButton()
    {
        var closeBtn = _fixture.Window?.FindFirstDescendant(cf =>
            cf.ByControlType(FlaUI.Core.Definitions.ControlType.Button)
              .And(cf.ByName("Закрыть")));
        Assert.NotNull(closeBtn);
    }
}
