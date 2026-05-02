using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Application.Services;
using WarehouseAIWorkstation.Domain.Users;
using WarehouseAIWorkstation.Presentation.Resources;

namespace WarehouseAIWorkstation.Presentation.ViewModels.Login;

public sealed partial class LoginViewModel : ObservableObject
{
    private readonly ILoginService _loginService;
    private readonly IBootstrapWizardLauncher _bootstrapWizardLauncher;
    private readonly ICurrentSessionService _currentSessionService;
    private readonly IStartupNavigationRequest _startupNavigationRequest;
    private readonly ILogger<LoginViewModel> _logger;

    [ObservableProperty]
    private string _username = string.Empty;

    [ObservableProperty]
    private string _password = string.Empty;

    [ObservableProperty]
    private bool _isPasswordVisible;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    [ObservableProperty]
    private bool _isLoggingIn;

    [ObservableProperty]
    private string _windowTitle = UiStrings.Login_Title;

    public Action<bool>? CloseRequested;

    public LoginViewModel(
        ILoginService loginService,
        IBootstrapWizardLauncher bootstrapWizardLauncher,
        ICurrentSessionService currentSessionService,
        IStartupNavigationRequest startupNavigationRequest,
        ILogger<LoginViewModel> logger)
    {
        _loginService = loginService;
        _bootstrapWizardLauncher = bootstrapWizardLauncher;
        _currentSessionService = currentSessionService;
        _startupNavigationRequest = startupNavigationRequest;
        _logger = logger;
    }

    [RelayCommand(CanExecute = nameof(CanLogin))]
    private async Task LoginAsync()
    {
        if (string.IsNullOrWhiteSpace(Username) || string.IsNullOrWhiteSpace(Password))
        {
            ErrorMessage = UiStrings.Login_Error_EmptyFields;
            return;
        }

        IsLoggingIn = true;
        ErrorMessage = string.Empty;

        try
        {
            var result = await _loginService.LoginByUsernameAsync(Username, Password);

            if (result.IsSuccess)
            {
                _logger.LogInformation("Login successful for username {Username}", Username);
                CloseRequested?.Invoke(true);
            }
            else
            {
                ErrorMessage = result.Error ?? "Ошибка входа.";
                _logger.LogWarning("Login failed for username {Username}: {Error}", Username, result.Error);
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Ошибка входа: {ex.Message}";
            _logger.LogError(ex, "Login threw an exception.");
        }
        finally
        {
            IsLoggingIn = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanUseBootstrap))]
    private async Task OpenBootstrapAsync()
    {
        IsLoggingIn = true;
        ErrorMessage = string.Empty;
        try
        {
            _logger.LogInformation("Opening bootstrap wizard from login screen");
            var bootstrapCompleted = await _bootstrapWizardLauncher.LaunchAsync(isReBootstrap: true);
            if (!bootstrapCompleted)
            {
                return;
            }

            _currentSessionService.SetSession(new LocalSession
            {
                LocalUserId = Guid.NewGuid(),
                DisplayName = "Root User",
                Username = "root",
                Role = "root",
                IsRoot = true,
                SiteContextSummary = "Bootstrap",
                TokenStatus = TokenStatus.Valid,
                LoggedInAt = DateTimeOffset.UtcNow,
                AuthContextRefreshedAt = DateTimeOffset.UtcNow
            });

            _startupNavigationRequest.RequestOpenSettings();
            CloseRequested?.Invoke(true);
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Ошибка запуска Bootstrap: {ex.Message}";
            _logger.LogError(ex, "Failed to open bootstrap wizard from login.");
        }
        finally
        {
            IsLoggingIn = false;
        }
    }

    private bool CanLogin() =>
        !IsLoggingIn &&
        !string.IsNullOrWhiteSpace(Username) &&
        !string.IsNullOrWhiteSpace(Password);

    private bool CanUseBootstrap() => !IsLoggingIn;

    partial void OnUsernameChanged(string value)
    {
        ErrorMessage = string.Empty;
        LoginCommand.NotifyCanExecuteChanged();
    }

    partial void OnPasswordChanged(string value)
    {
        ErrorMessage = string.Empty;
        LoginCommand.NotifyCanExecuteChanged();
    }

    partial void OnIsLoggingInChanged(bool value)
    {
        LoginCommand.NotifyCanExecuteChanged();
        OpenBootstrapCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand]
    private void Cancel()
    {
        _logger.LogInformation("Login cancelled by user.");
        CloseRequested?.Invoke(false);
    }
}
