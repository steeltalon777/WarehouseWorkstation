using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Domain.Users;
using WarehouseAIWorkstation.Presentation.Resources;

namespace WarehouseAIWorkstation.Presentation.ViewModels.Login;

public sealed partial class LoginViewModel : ObservableObject
{
    private readonly ILoginService _loginService;
    private readonly ILocalUserStore _localUserStore;
    private readonly ILogger<LoginViewModel> _logger;

    [ObservableProperty]
    private ObservableCollection<LocalUserListItem> _availableUsers = new();

    [ObservableProperty]
    private LocalUserListItem? _selectedUser;

    [ObservableProperty]
    private string _password = string.Empty;

    [ObservableProperty]
    private bool _showPasswordHint;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    [ObservableProperty]
    private bool _isLoggingIn;

    [ObservableProperty]
    private string _windowTitle = UiStrings.Login_Title;

    public Action<bool>? CloseRequested;

    public LoginViewModel(
        ILoginService loginService,
        ILocalUserStore localUserStore,
        ILogger<LoginViewModel> logger)
    {
        _loginService = loginService;
        _localUserStore = localUserStore;
        _logger = logger;
    }

    public async Task InitializeAsync(CancellationToken ct = default)
    {
        try
        {
            var usersResult = await _localUserStore.GetAllAsync(ct);
            AvailableUsers.Clear();

            if (usersResult.IsSuccess && usersResult.Value is not null)
            {
                foreach (var user in usersResult.Value.Where(u => u.IsActive))
                {
                    AvailableUsers.Add(new LocalUserListItem
                    {
                        UserId = user.LocalUserId,
                        DisplayName = user.DisplayName,
                        Username = user.Username,
                        HasPassword = user.HasLocalPassword,
                        LastLoginAt = user.LastLoginAt
                    });
                }
            }

            _logger.LogInformation("Login view initialized. AvailableUsers={Count}", AvailableUsers.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to initialize login view.");
            ErrorMessage = $"Ошибка загрузки пользователей: {ex.Message}";
        }
    }

    partial void OnSelectedUserChanged(LocalUserListItem? value)
    {
        ShowPasswordHint = value?.HasPassword == true;
        Password = string.Empty;
        ErrorMessage = string.Empty;
    }

    [RelayCommand(CanExecute = nameof(CanLogin))]
    private async Task LoginAsync()
    {
        if (SelectedUser is null)
        {
            return;
        }

        IsLoggingIn = true;
        ErrorMessage = string.Empty;

        try
        {
            var password = ShowPasswordHint ? Password : null;
            var result = await _loginService.LoginAsync(SelectedUser.UserId, password);

            if (result.IsSuccess)
            {
                _logger.LogInformation("Login successful for user {UserId}", SelectedUser.UserId);
                CloseRequested?.Invoke(true);
            }
            else
            {
                ErrorMessage = result.Error ?? "Ошибка входа.";
                _logger.LogWarning("Login failed for user {UserId}: {Error}", SelectedUser.UserId, result.Error);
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

    private bool CanLogin() => SelectedUser is not null && !IsLoggingIn;

    [RelayCommand]
    private void Cancel()
    {
        _logger.LogInformation("Login cancelled by user.");
        CloseRequested?.Invoke(false);
    }
}

public sealed class LocalUserListItem
{
    public Guid UserId { get; init; }
    public string DisplayName { get; init; } = string.Empty;
    public string Username { get; init; } = string.Empty;
    public bool HasPassword { get; init; }
    public DateTimeOffset? LastLoginAt { get; init; }
}
