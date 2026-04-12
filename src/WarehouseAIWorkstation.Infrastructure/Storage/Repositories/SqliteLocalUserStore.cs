using Microsoft.Data.Sqlite;
using WarehouseAIWorkstation.Domain.Users;
using WarehouseAIWorkstation.Infrastructure.Secrets;
using WarehouseAIWorkstation.Infrastructure.Storage;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Infrastructure.Storage.Repositories;

/// <summary>
/// SQLite implementation of ILocalUserStore.
/// Replaces JsonLocalUserStore for Stage 4 persistent storage.
/// </summary>
public sealed class SqliteLocalUserStore : RepositoryBase, ILocalUserStore
{
    private readonly ISecretStore _secretStore;
    private const string SyncTokenKeyPrefix = "local_user_sync_token_";

    public SqliteLocalUserStore(ISqliteDatabaseFactory dbFactory, ISecretStore secretStore) : base(dbFactory)
    {
        _secretStore = secretStore;
    }

    public async Task<Result<IReadOnlyList<LocalUser>>> GetAllAsync(CancellationToken ct = default)
    {
        try
        {
            var users = await QueryAsync(
                "SELECT LocalUserId, Username, DisplayName, IsActive, HasLocalPassword, LastLoginAt, CreatedAt, UpdatedAt FROM LocalUsers;",
                MapUser,
                ct);
            return Result<IReadOnlyList<LocalUser>>.Success(users);
        }
        catch (Exception ex)
        {
            return Result<IReadOnlyList<LocalUser>>.Failure($"Failed to load users: {ex.Message}");
        }
    }

    public async Task<Result<LocalUser?>> GetByIdAsync(Guid userId, CancellationToken ct = default)
    {
        try
        {
            var user = await QueryFirstOrDefaultAsync(
                "SELECT LocalUserId, Username, DisplayName, IsActive, HasLocalPassword, LastLoginAt, CreatedAt, UpdatedAt FROM LocalUsers WHERE LocalUserId = @id;",
                MapUser,
                ct,
                ("@id", userId.ToString("N")));
            return Result<LocalUser?>.Success(user);
        }
        catch (Exception ex)
        {
            return Result<LocalUser?>.Failure($"Failed to load user: {ex.Message}");
        }
    }

    public async Task<Result<LocalUser?>> GetByUsernameAsync(string username, CancellationToken ct = default)
    {
        try
        {
            var user = await QueryFirstOrDefaultAsync(
                "SELECT LocalUserId, Username, DisplayName, IsActive, HasLocalPassword, LastLoginAt, CreatedAt, UpdatedAt FROM LocalUsers WHERE Username = @username LIMIT 1;",
                MapUser,
                ct,
                ("@username", username));
            return Result<LocalUser?>.Success(user);
        }
        catch (Exception ex)
        {
            return Result<LocalUser?>.Failure($"Failed to load user: {ex.Message}");
        }
    }

    public async Task<Result> SaveAsync(LocalUser user, CancellationToken ct = default)
    {
        try
        {
            await ExecuteWithParamsAsync(
                @"INSERT OR REPLACE INTO LocalUsers 
                  (LocalUserId, Username, DisplayName, IsActive, HasLocalPassword, LastLoginAt, CreatedAt, UpdatedAt)
                  VALUES (@id, @username, @displayName, @isActive, @hasPassword, @lastLogin, @createdAt, @updatedAt);",
                cmd =>
                {
                    cmd.Parameters.AddWithValue("@id", user.LocalUserId.ToString("N"));
                    cmd.Parameters.AddWithValue("@username", user.Username);
                    cmd.Parameters.AddWithValue("@displayName", user.DisplayName);
                    cmd.Parameters.AddWithValue("@isActive", user.IsActive ? 1 : 0);
                    cmd.Parameters.AddWithValue("@hasPassword", user.HasLocalPassword ? 1 : 0);
                    cmd.Parameters.AddWithValue("@lastLogin", (object?)user.LastLoginAt?.ToString("O") ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@createdAt", user.CreatedAt.ToString("O"));
                    cmd.Parameters.AddWithValue("@updatedAt", user.UpdatedAt.ToString("O"));
                },
                ct);
            return Result.Success();
        }
        catch (Exception ex)
        {
            return Result.Failure($"Failed to save user: {ex.Message}");
        }
    }

    public async Task<Result> DeleteAsync(Guid userId, CancellationToken ct = default)
    {
        try
        {
            await ExecuteWithParamsAsync(
                "DELETE FROM LocalUsers WHERE LocalUserId = @id;",
                cmd => cmd.Parameters.AddWithValue("@id", userId.ToString("N")),
                ct);

            // Also delete binding
            await ExecuteWithParamsAsync(
                "DELETE FROM LocalUserBindings WHERE LocalUserId = @id;",
                cmd => cmd.Parameters.AddWithValue("@id", userId.ToString("N")),
                ct);

            await _secretStore.RemoveAsync(GetSyncTokenSecretKey(userId), ct);
            return Result.Success();
        }
        catch (Exception ex)
        {
            return Result.Failure($"Failed to delete user: {ex.Message}");
        }
    }

    public async Task<Result<LocalUserBinding?>> GetBindingAsync(Guid userId, CancellationToken ct = default)
    {
        try
        {
            var binding = await QueryFirstOrDefaultAsync(
                "SELECT LocalUserId, TokenStatus, CachedRole, CachedIsRoot, CachedDefaultSite, CachedAvailableSitesSummary, LastAuthContextAt FROM LocalUserBindings WHERE LocalUserId = @id;",
                MapBinding,
                ct,
                ("@id", userId.ToString("N")));

            if (binding is not null)
            {
                var tokenResult = await _secretStore.GetAsync(GetSyncTokenSecretKey(userId), ct);
                if (!tokenResult.IsSuccess)
                {
                    return Result<LocalUserBinding?>.Failure(tokenResult.Error ?? "Failed to load sync token.", tokenResult.ErrorCode);
                }

                binding.EncryptedSyncToken = tokenResult.Value ?? string.Empty;
            }

            return Result<LocalUserBinding?>.Success(binding);
        }
        catch (Exception ex)
        {
            return Result<LocalUserBinding?>.Failure($"Failed to load binding: {ex.Message}");
        }
    }

    public async Task<Result> SaveBindingAsync(LocalUserBinding binding, CancellationToken ct = default)
    {
        try
        {
            await ExecuteWithParamsAsync(
                @"INSERT OR REPLACE INTO LocalUserBindings 
                  (LocalUserId, TokenStatus, CachedRole, CachedIsRoot, CachedDefaultSite, CachedAvailableSitesSummary, LastAuthContextAt)
                  VALUES (@id, @tokenStatus, @role, @isRoot, @defaultSite, @sites, @lastAuth);",
                cmd =>
                {
                    cmd.Parameters.AddWithValue("@id", binding.LocalUserId.ToString("N"));
                    cmd.Parameters.AddWithValue("@tokenStatus", (int)binding.TokenStatus);
                    cmd.Parameters.AddWithValue("@role", (object?)binding.CachedRole ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@isRoot", binding.CachedIsRoot ? 1 : 0);
                    cmd.Parameters.AddWithValue("@defaultSite", (object?)binding.CachedDefaultSite ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@sites", (object?)binding.CachedAvailableSitesSummary ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@lastAuth", (object?)binding.LastAuthContextAt?.ToString("O") ?? DBNull.Value);
                },
                ct);

            if (!string.IsNullOrWhiteSpace(binding.EncryptedSyncToken))
            {
                var tokenResult = await _secretStore.SetAsync(GetSyncTokenSecretKey(binding.LocalUserId), binding.EncryptedSyncToken, ct);
                if (!tokenResult.IsSuccess)
                {
                    return tokenResult;
                }
            }

            return Result.Success();
        }
        catch (Exception ex)
        {
            return Result.Failure($"Failed to save binding: {ex.Message}");
        }
    }

    public async Task<Result> DeleteBindingAsync(Guid userId, CancellationToken ct = default)
    {
        try
        {
            await ExecuteWithParamsAsync(
                "DELETE FROM LocalUserBindings WHERE LocalUserId = @id;",
                cmd => cmd.Parameters.AddWithValue("@id", userId.ToString("N")),
                ct);
            await _secretStore.RemoveAsync(GetSyncTokenSecretKey(userId), ct);
            return Result.Success();
        }
        catch (Exception ex)
        {
            return Result.Failure($"Failed to delete binding: {ex.Message}");
        }
    }

    public async Task<Result<int>> MigrateFromJsonAsync(
        IReadOnlyList<LocalUser> jsonUsers,
        IReadOnlyList<LocalUserBinding> jsonBindings,
        CancellationToken ct = default)
    {
        try
        {
            var migrated = 0;

            foreach (var user in jsonUsers)
            {
                await SaveAsync(user, ct);
                migrated++;
            }

            foreach (var binding in jsonBindings)
            {
                await SaveBindingAsync(binding, ct);
            }

            return Result<int>.Success(migrated);
        }
        catch (Exception ex)
        {
            return Result<int>.Failure($"Migration failed: {ex.Message}");
        }
    }

    private static LocalUser MapUser(SqliteDataReader reader)
    {
        return new LocalUser
        {
            LocalUserId = Guid.Parse(reader.GetString(0)),
            Username = reader.GetString(1),
            DisplayName = reader.GetString(2),
            IsActive = reader.GetInt32(3) != 0,
            HasLocalPassword = reader.GetInt32(4) != 0,
            LastLoginAt = reader.IsDBNull(5) ? null : DateTimeOffset.Parse(reader.GetString(5)),
            CreatedAt = DateTime.Parse(reader.GetString(6)),
            UpdatedAt = DateTime.Parse(reader.GetString(7))
        };
    }

    private static LocalUserBinding MapBinding(SqliteDataReader reader)
    {
        return new LocalUserBinding
        {
            LocalUserId = Guid.Parse(reader.GetString(0)),
            TokenStatus = (TokenStatus)reader.GetInt32(1),
            CachedRole = reader.IsDBNull(2) ? null : reader.GetString(2),
            CachedIsRoot = reader.GetInt32(3) != 0,
            CachedDefaultSite = reader.IsDBNull(4) ? null : reader.GetString(4),
            CachedAvailableSitesSummary = reader.IsDBNull(5) ? null : reader.GetString(5),
            LastAuthContextAt = reader.IsDBNull(6) ? null : DateTimeOffset.Parse(reader.GetString(6))
        };
    }

    private static string GetSyncTokenSecretKey(Guid userId)
    {
        return $"{SyncTokenKeyPrefix}{userId:N}";
    }
}
