using Microsoft.Data.Sqlite;
using WarehouseAIWorkstation.Domain.Storage;

namespace WarehouseAIWorkstation.Infrastructure.Storage.Migrations;

/// <summary>
/// Stage 5 schema for production directory workspace cache.
/// </summary>
public sealed class DirectoryWorkspaceSchemaMigration : IMigration
{
    private readonly ISqliteDatabaseFactory _dbFactory;

    public DirectoryWorkspaceSchemaMigration(ISqliteDatabaseFactory dbFactory)
    {
        _dbFactory = dbFactory;
    }

    public int TargetVersion => 2;

    public string Name => "Directory Workspace Schema (Stage 5)";

    public async Task ApplyAsync(CancellationToken ct = default)
    {
        await using var connection = _dbFactory.CreateConnection();
        await using var transaction = connection.BeginTransaction();

        try
        {
            await ExecuteAsync(connection, @"
                CREATE TABLE IF NOT EXISTS DirectoryWorkspaceItems (
                    Id TEXT PRIMARY KEY,
                    Name TEXT NOT NULL,
                    Sku TEXT,
                    CategoryId TEXT,
                    CategoryName TEXT,
                    UnitId TEXT,
                    UnitName TEXT,
                    Description TEXT,
                    IsActive INTEGER NOT NULL DEFAULT 1,
                    IsDeleted INTEGER NOT NULL DEFAULT 0,
                    LastSyncedAt TEXT NOT NULL
                );
            ");

            await ExecuteAsync(connection, @"
                CREATE INDEX IF NOT EXISTS IX_DirectoryWorkspaceItems_Name ON DirectoryWorkspaceItems(Name);
            ");

            await ExecuteAsync(connection, @"
                CREATE INDEX IF NOT EXISTS IX_DirectoryWorkspaceItems_Sku ON DirectoryWorkspaceItems(Sku);
            ");

            await ExecuteAsync(connection, @"
                CREATE INDEX IF NOT EXISTS IX_DirectoryWorkspaceItems_CategoryId ON DirectoryWorkspaceItems(CategoryId);
            ");

            await ExecuteAsync(connection, @"
                CREATE TABLE IF NOT EXISTS DirectoryWorkspaceCategories (
                    Id TEXT PRIMARY KEY,
                    Name TEXT NOT NULL,
                    Code TEXT,
                    ParentId TEXT,
                    ParentName TEXT,
                    SortOrder INTEGER NOT NULL DEFAULT 0,
                    IsActive INTEGER NOT NULL DEFAULT 1,
                    IsDeleted INTEGER NOT NULL DEFAULT 0,
                    LastSyncedAt TEXT NOT NULL
                );
            ");

            await ExecuteAsync(connection, @"
                CREATE INDEX IF NOT EXISTS IX_DirectoryWorkspaceCategories_Name ON DirectoryWorkspaceCategories(Name);
            ");

            await ExecuteAsync(connection, @"
                CREATE INDEX IF NOT EXISTS IX_DirectoryWorkspaceCategories_ParentId ON DirectoryWorkspaceCategories(ParentId);
            ");

            await ExecuteAsync(connection, @"
                CREATE TABLE IF NOT EXISTS DirectoryWorkspaceUnits (
                    Id TEXT PRIMARY KEY,
                    Name TEXT NOT NULL,
                    Symbol TEXT,
                    SortOrder INTEGER NOT NULL DEFAULT 0,
                    IsActive INTEGER NOT NULL DEFAULT 1,
                    IsDeleted INTEGER NOT NULL DEFAULT 0,
                    LastSyncedAt TEXT NOT NULL
                );
            ");

            await ExecuteAsync(connection, @"
                CREATE INDEX IF NOT EXISTS IX_DirectoryWorkspaceUnits_Name ON DirectoryWorkspaceUnits(Name);
            ");

            await ExecuteAsync(connection, @"
                CREATE INDEX IF NOT EXISTS IX_DirectoryWorkspaceUnits_Symbol ON DirectoryWorkspaceUnits(Symbol);
            ");

            await transaction.CommitAsync(ct);
        }
        catch
        {
            await transaction.RollbackAsync(ct);
            throw;
        }
    }

    public Task RollbackAsync(CancellationToken ct = default)
    {
        throw new NotSupportedException("Rollback of directory workspace schema is not supported.");
    }

    private static async Task ExecuteAsync(SqliteConnection connection, string sql)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }
}
