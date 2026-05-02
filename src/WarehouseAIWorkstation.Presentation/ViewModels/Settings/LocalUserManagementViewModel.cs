using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Domain.Users;
using WarehouseAIWorkstation.Presentation.Resources;

namespace WarehouseAIWorkstation.Presentation.ViewModels.Settings;

public sealed partial class LocalUserManagementViewModel : ObservableObject
{
    private readonly ILocalUserService _localUserService;
    private readonly ILogger<LocalUserManagementViewModel> _logger;

    [ObservableProperty]
    private ObservableCollection<LocalUserListItem> _users = new();

    [ObservableProperty]
    private string _newUsername = string.Empty;

    [ObservableProperty]
    private string _newDisplayName = string.Empty;

    [ObservableProperty]
    private string _newSyncToken = string.Empty;

    [ObservableProperty]
    private string _newPassword = string.Empty;

    [ObservableProperty]
    private bool _isSyncTokenVisible;

    [ObservableProperty]
    private bool _isNewPasswordVisible;

    [ObservableProperty]
    private bool _setLocalPassword;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    [ObservableProperty]
    private string _successMessage = string.Empty;

    public LocalUserManagementViewModel(
        ILocalUserService localUserService,
        ILogger<LocalUserManagementViewModel> logger)
    {
        _localUserService = localUserService;
        _logger = logger;
    }

    public async Task InitializeAsync(CancellationToken ct = default)
    {
        await ReloadUsersAsync(ct);
    }

    private async Task ReloadUsersAsync(CancellationToken ct = default)
    {
        Users.Clear();
        var result = await _localUserService.GetAllUsersAsync(ct);
        if (result.IsSuccess && result.Value is not null)
        {
            foreach (var user in result.Value)
            {
                Users.Add(new LocalUserListItem
                {
                    UserId = user.LocalUserId,
                    DisplayName = user.DisplayName,
                    Username = user.Username,
                    HasPassword = user.HasLocalPassword,
                    LastLoginAt = user.LastLoginAt,
                    IsActive = user.IsActive
                });
            }
        }
    }

    [RelayCommand]
    private async Task AddUserAsync()
    {
        ErrorMessage = string.Empty;
        SuccessMessage = string.Empty;

        if (string.IsNullOrWhiteSpace(NewUsername))
        {
            ErrorMessage = "Username обязателен.";
            return;
        }

        if (string.IsNullOrWhiteSpace(NewSyncToken))
        {
            ErrorMessage = "Sync-токен обязателен.";
            return;
        }

        try
        {
            var userResult = await _localUserService.CreateUserAsync(
                NewUsername.Trim(),
                string.IsNullOrWhiteSpace(NewDisplayName) ? NewUsername.Trim() : NewDisplayName.Trim());

            if (!userResult.IsSuccess || userResult.Value is null)
            {
                ErrorMessage = userResult.Error ?? "Ошибка создания пользователя.";
                return;
            }

            var user = userResult.Value;

            // Set sync token
            var tokenResult = await _localUserService.SetSyncTokenAsync(user.LocalUserId, NewSyncToken.Trim());
            if (!tokenResult.IsSuccess)
            {
                ErrorMessage = tokenResult.Error ?? "Ошибка сохранения sync-токена.";
                return;
            }

            // Set local password if requested
            if (SetLocalPassword && !string.IsNullOrWhiteSpace(NewPassword))
            {
                var passwordResult = await _localUserService.SetLocalPasswordAsync(user.LocalUserId, NewPassword);
                if (!passwordResult.IsSuccess)
                {
                    ErrorMessage = passwordResult.Error ?? "Ошибка сохранения пароля.";
                    return;
                }
            }

            _logger.LogInformation("Local user created: {UserId} ({Username})", user.LocalUserId, user.Username);
            SuccessMessage = $"Пользователь '{user.DisplayName}' создан.";

            NewUsername = string.Empty;
            NewDisplayName = string.Empty;
            NewSyncToken = string.Empty;
            NewPassword = string.Empty;
            SetLocalPassword = false;

            await ReloadUsersAsync();
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Ошибка: {ex.Message}";
            _logger.LogError(ex, "Failed to create local user.");
        }
    }

    [RelayCommand]
    private async Task DeleteUserAsync(LocalUserListItem user)
    {
        if (user is null) return;

        try
        {
            var result = await _localUserService.DeleteUserAsync(user.UserId);
            if (result.IsSuccess)
            {
                _logger.LogInformation("Local user deleted: {UserId}", user.UserId);
                SuccessMessage = $"Пользователь '{user.DisplayName}' удалён.";
                await ReloadUsersAsync();
            }
            else
            {
                ErrorMessage = result.Error ?? "Ошибка удаления.";
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Ошибка: {ex.Message}";
            _logger.LogError(ex, "Failed to delete local user.");
        }
    }

    [RelayCommand]
    private async Task ToggleUserActiveAsync(LocalUserListItem user)
    {
        if (user is null) return;

        var result = await _localUserService.ToggleUserActiveAsync(user.UserId);
        if (result.IsSuccess)
        {
            await ReloadUsersAsync();
        }
        else
        {
            ErrorMessage = result.Error ?? "Ошибка изменения статуса.";
        }
    }
}

public sealed class LocalUserListItem
{
    public Guid UserId { get; init; }
    public string DisplayName { get; init; } = string.Empty;
    public string Username { get; init; } = string.Empty;
    public bool HasPassword { get; init; }
    public bool IsActive { get; init; } = true;
    public DateTimeOffset? LastLoginAt { get; init; }
}
