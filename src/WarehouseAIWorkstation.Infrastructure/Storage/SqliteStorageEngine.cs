using Microsoft.Data.Sqlite;
using Serilog;
using WarehouseAIWorkstation.Domain.Storage;

namespace WarehouseAIWorkstation.Infrastructure.Storage;

/// <summary>
/// Default implementation of IMigrationRunner and IStorageDiagnostics.
/// </summary>
public sealed class SqliteStorageEngine : IMigrationRunner, IStorageDiagnostics, IDisposable
{
    public const int TargetSchemaVersion = 2;

    private readonly ISqliteDatabaseFactory _dbFactory;
    private readonly IEnumerable<IMigration> _migrations;
    private readonly ILogger _logger;
    private bool _disposed;

    public int TargetVersion => TargetSchemaVersion;

    public SqliteStorageEngine(
        ISqliteDatabaseFactory dbFactory,
        IEnumerable<IMigration> migrations,
        ILogger logger)
    {
        _dbFactory = dbFactory;
        _migrations = migrations.OrderBy(m => m.TargetVersion).ToList();
        _logger = logger.ForContext<SqliteStorageEngine>();
    }

    public async Task<MigrationResult> RunMigrationsAsync(CancellationToken ct = default)
    {
        try
        {
            var currentState = await GetStorageStateAsync(ct);

            if (currentState == StorageState.Incompatible)
            {
                var current = await GetCurrentSchemaAsync(ct);
                return MigrationResult.Fail(
                    $"Database schema version ({current?.Version}) is newer than client supports ({TargetVersion}).");
            }

            if (currentState == StorageState.Ready)
            {
                _logger.Information("Storage schema is up to date (version {Version}).", TargetVersion);
                return MigrationResult.Ok(TargetVersion, Array.Empty<string>());
            }

            if (currentState == StorageState.MigrationFailed)
            {
                _logger.Warning("Previous migration attempt failed. Attempting to re-run migrations.");
            }

            var applied = new List<string>();
            var currentVersion = currentState == StorageState.NotInitialized ? 0 : (await GetCurrentSchemaAsync(ct))?.Version ?? 0;

            _logger.Information("Running migrations from version {From} to {To}.", currentVersion, TargetVersion);

            foreach (var migration in _migrations.Where(m => m.TargetVersion > currentVersion))
            {
                _logger.Information("Applying migrationion: {Name} (target version {Version}).", migration.Name, migration.TargetVersion);

                try
                {
                    await migration.ApplyAsync(ct);
                    applied.Add(migration.Name);
                    await RecordMigrationSuccessAsync(migration, ct);
                    _logger.Information("Migration {Name} applied successfully.", migration.Name);
                }
                catch (Exception ex)
                {
                    _logger.Error(ex, "Migration {Name} failed.", migration.Name);
                    await RecordMigrationFailureAsync(migration, ex.Message, ct);
                    return MigrationResult.Fail($"Migration '{migration.Name}' failed: {ex.Message}");
                }
            }

            await UpdateSchemaVersionAsync(TargetVersion, ct);

            _logger.Information("All migrations applied. Schema version: {Version}.", TargetVersion);
            return MigrationResult.Ok(TargetVersion, applied);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Unexpected error during migration run.");
            return MigrationResult.Fail($"Unexpected error: {ex.Message}");
        }
    }

    public async Task<StorageState> GetStorageStateAsync(CancellationToken ct = default)
    {
        var schema = await GetCurrentSchemaAsync(ct);

        if (schema == null)
            return StorageState.NotInitialized;

        if (schema.Version > TargetVersion)
            return StorageState.Incompatible;

        if (schema.Version < TargetVersion)
        {
            // Check if previous migration failed
            var history = await GetMigrationHistoryAsync(ct);
            var lastFailed = history.LastOrDefault(m => !m.Success);
            if (lastFailed != null)
                return StorageState.MigrationFailed;

            return StorageState.MigrationRequired;
        }

        return StorageState.Ready;
    }

    public async Task<SchemaVersion?> GetCurrentSchemaAsync(CancellationToken ct = default)
    {
        try
        {
            return await QueryFirstOrDefaultAsync(
                "SELECT Version, AppliedAt, Description FROM _SchemaVersion LIMIT 1;",
                reader => new SchemaVersion
                {
                    Version = reader.GetInt32(0),
                    AppliedAt = reader.GetDateTime(1),
                    Description = reader.GetString(2)
                },
                ct);
        }
        catch
        {
            return null;
        }
    }

    public async Task<IReadOnlyList<MigrationInfo>> GetMigrationHistoryAsync(CancellationToken ct = default)
    {
        var list = new List<MigrationInfo>();
        await using var connection = _dbFactory.CreateConnection();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, Version, Name, AppliedAt, ErrorMessage FROM _MigrationHistory ORDER BY Id;";
        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            list.Add(new MigrationInfo
            {
                Id = reader.GetInt32(0),
                Version = reader.GetInt32(1),
                Name = reader.GetString(2),
                AppliedAt = reader.GetDateTime(3),
                ErrorMessage = reader.IsDBNull(4) ? null : reader.GetString(4)
            });
        }
        return list;
    }

    private async Task UpdateSchemaVersionAsync(int version, CancellationToken ct)
    {
        await ExecuteWithParamsAsync(
            "INSERT OR REPLACE INTO _SchemaVersion (Version, AppliedAt, Description) VALUES (@version, @appliedAt, @description);",
            cmd =>
            {
                cmd.Parameters.AddWithValue("@version", version);
                cmd.Parameters.AddWithValue("@appliedAt", DateTime.UtcNow.ToString("O"));
                cmd.Parameters.AddWithValue("@description", $"Schema version {version}");
            },
            ct);
    }

    private async Task RecordMigrationSuccessAsync(IMigration migration, CancellationToken ct)
    {
        await ExecuteWithParamsAsync(
            "INSERT INTO _MigrationHistory (Version, Name, AppliedAt) VALUES (@version, @name, @appliedAt);",
            cmd =>
            {
                cmd.Parameters.AddWithValue("@version", migration.TargetVersion);
                cmd.Parameters.AddWithValue("@name", migration.Name);
                cmd.Parameters.AddWithValue("@appliedAt", DateTime.UtcNow.ToString("O"));
            },
            ct);
    }

    private async Task RecordMigrationFailureAsync(IMigration migration, string error, CancellationToken ct)
    {
        await ExecuteWithParamsAsync(
            "INSERT INTO _MigrationHistory (Version, Name, AppliedAt, ErrorMessage) VALUES (@version, @name, @appliedAt, @error);",
            cmd =>
            {
                cmd.Parameters.AddWithValue("@version", migration.TargetVersion);
                cmd.Parameters.AddWithValue("@name", migration.Name);
                cmd.Parameters.AddWithValue("@appliedAt", DateTime.UtcNow.ToString("O"));
                cmd.Parameters.AddWithValue("@error", error);
            },
            ct);
    }

    private async Task<T> QueryAsync<T>(string sql, Func<SqliteDataReader, T> map, CancellationToken ct)
    {
        await using var connection = _dbFactory.CreateConnection();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await using var reader = await command.ExecuteReaderAsync(ct);
        var results = new List<T>();
        while (await reader.ReadAsync(ct))
            results.Add(map(reader));
        return (T)(object)results;
    }

    private async Task<T?> QueryFirstOrDefaultAsync<T>(string sql, Func<SqliteDataReader, T> map, CancellationToken ct)
    {
        await using var connection = _dbFactory.CreateConnection();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await using var reader = await command.ExecuteReaderAsync(ct);
        if (await reader.ReadAsync(ct))
            return map(reader);
        return default;
    }

    private async Task<int> ExecuteWithParamsAsync(string sql, Action<SqliteCommand> configureCommand, CancellationToken ct)
    {
        await using var connection = _dbFactory.CreateConnection();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        configureCommand(command);
        return await command.ExecuteNonQueryAsync(ct);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
    }
}
