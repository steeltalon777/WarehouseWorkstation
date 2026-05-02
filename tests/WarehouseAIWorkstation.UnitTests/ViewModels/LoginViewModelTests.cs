using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Application.Services;
using WarehouseAIWorkstation.Presentation.Resources;
using WarehouseAIWorkstation.Presentation.ViewModels.Login;
using Xunit;

namespace WarehouseAIWorkstation.UnitTests.ViewModels;

public sealed class LoginViewModelTests
{
    private readonly Mock<ILoginService> _loginService;
    private readonly Mock<IBootstrapWizardLauncher> _bootstrapLauncher;
    private readonly Mock<ICurrentSessionService> _sessionService;
    private readonly IStartupNavigationRequest _startupNavigationRequest;
    private readonly LoginViewModel _vm;

    public LoginViewModelTests()
    {
        _loginService = new Mock<ILoginService>();
        _bootstrapLauncher = new Mock<IBootstrapWizardLauncher>();
        _sessionService = new Mock<ICurrentSessionService>();
        _startupNavigationRequest = new StartupNavigationRequest();
        _bootstrapLauncher
            .Setup(x => x.LaunchAsync(true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _vm = new LoginViewModel(
            _loginService.Object,
            _bootstrapLauncher.Object,
            _sessionService.Object,
            _startupNavigationRequest,
            NullLogger<LoginViewModel>.Instance);
    }

    [Fact]
    public void Constructor_SetsDefaults()
    {
        Assert.Equal(UiStrings.Login_Title, _vm.WindowTitle);
        Assert.Equal(string.Empty, _vm.Username);
        Assert.Equal(string.Empty, _vm.Password);
        Assert.Equal(string.Empty, _vm.ErrorMessage);
        Assert.False(_vm.IsLoggingIn);
    }

    [Fact]
    public async Task LoginCommand_EmptyFields_ShowsValidationMessage()
    {
        _vm.Username = "";
        _vm.Password = "";

        await _vm.LoginCommand.ExecuteAsync(null);

        Assert.Equal(UiStrings.Login_Error_EmptyFields, _vm.ErrorMessage);
    }

    [Fact]
    public async Task LoginCommand_Success_ClosesWindow()
    {
        var closed = false;
        _vm.CloseRequested += ok => closed = ok;
        _vm.Username = "root-admin";
        _vm.Password = "secret";

        _loginService
            .Setup(x => x.LoginByUsernameAsync("root-admin", "secret", It.IsAny<CancellationToken>()))
            .ReturnsAsync(LoginResult.Success(new Domain.Users.LocalSession { Username = "root-admin" }));

        await _vm.LoginCommand.ExecuteAsync(null);

        Assert.True(closed);
        Assert.Equal(string.Empty, _vm.ErrorMessage);
    }

    [Fact]
    public async Task LoginCommand_Failure_ShowsError()
    {
        _vm.Username = "root-admin";
        _vm.Password = "bad";
        _loginService
            .Setup(x => x.LoginByUsernameAsync("root-admin", "bad", It.IsAny<CancellationToken>()))
            .ReturnsAsync(LoginResult.Failure("Неверный пароль.", "login_password_invalid"));

        await _vm.LoginCommand.ExecuteAsync(null);

        Assert.Equal("Неверный пароль.", _vm.ErrorMessage);
    }

    [Fact]
    public async Task OpenBootstrapCommand_LaunchesWizard()
    {
        await _vm.OpenBootstrapCommand.ExecuteAsync(null);

        _bootstrapLauncher.Verify(x => x.LaunchAsync(true, It.IsAny<CancellationToken>()), Times.Once);
        _sessionService.Verify(x => x.SetSession(It.IsAny<WarehouseAIWorkstation.Domain.Users.LocalSession>()), Times.Once);
        Assert.True(_startupNavigationRequest.ConsumeOpenSettingsRequest());
    }
}
