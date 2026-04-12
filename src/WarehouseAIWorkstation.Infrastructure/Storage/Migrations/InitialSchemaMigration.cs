using Microsoft.Data.Sqlite;
using WarehouseAIWorkstation.Domain.Storage;

namespace WarehouseAIWorkstation.Infrastructure.Storage.Migrations;

/// <summary>
/// Initial schema migration — creates all tables required for Stage 4.
/// Target version: 1
/// </summary>
public sealed class InitialSchemaMigration : IMigration
{
    private readonly ISqliteDatabaseFactory _dbFactory;

    public int TargetVersion => 1;
    public string Name => "Initial Schema (Stage 4)";

    public InitialSchemaMigration(ISqliteDatabaseFactory dbFactory)
    {
        _dbFactory = dbFactory;
    }

    public async Task ApplyAsync(CancellationToken ct = default)
    {
        await using var connection = _dbFactory.CreateConnection();
        await using var transaction = connection.BeginTransaction();

        try
        {
            // Core system tables
            await ExecuteAsync(connection, @"
                CREATE TABLE IF NOT EXISTS _SchemaVersion (
                    Version INTEGER PRIMARY KEY,
                    AppliedAt TEXT NOT NULL,
                    Description TEXT NOT NULL
                );
            ");

            await ExecuteAsync(connection, @"
                CREATE TABLE IF NOT EXISTS _MigrationHistory (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Version INTEGER NOT NULL,
                    Name TEXT NOT NULL,
                    AppliedAt TEXT NOT NULL,
                    ErrorMessage TEXT
                );
            ");

            // Local Users
            await ExecuteAsync(connection, @"
                CREATE TABLE IF NOT EXISTS LocalUsers (
                    LocalUserId TEXT PRIMARY KEY,
                    Username TEXT NOT NULL,
                    DisplayName TEXT NOT NULL,
                    IsActive INTEGER NOT NULL DEFAULT 1,
                    HasLocalPassword INTEGER NOT NULL DEFAULT 0,
                    LastLoginAt TEXT,
                    CreatedAt TEXT NOT NULL,
                    UpdatedAt TEXT NOT NULL
                );
            ");

            await ExecuteAsync(connection, @"
                CREATE TABLE IF NOT EXISTS LocalUserBindings (
                    LocalUserId TEXT PRIMARY KEY,
                    TokenStatus INTEGER NOT NULL DEFAULT 0,
                    CachedRole TEXT,
                    CachedIsRoot INTEGER NOT NULL DEFAULT 0,
                    CachedDefaultSite TEXT,
                    CachedAvailableSitesSummary TEXT,
                    LastAuthContextAt TEXT,
                    FOREIGN KEY (LocalUserId) REFERENCES LocalUsers(LocalUserId) ON DELETE CASCADE
                );
            ");

            // Sync Metadata
            await ExecuteAsync(connection, @"
                CREATE TABLE IF NOT EXISTS SyncMetadata (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    GlobalState TEXT NOT NULL DEFAULT 'not_bootstrapped',
                    DatasetKey TEXT NOT NULL,
                    DatasetState TEXT NOT NULL DEFAULT 'not_synced',
                    LastAttemptAt TEXT,
                    LastSuccessAt TEXT,
                    LastErrorAt TEXT,
                    LastErrorMessage TEXT,
                    ServerCursor TEXT,
                    ServerWatermark TEXT,
                    ServerLastSyncTime TEXT
                );
            ");

            await ExecuteAsync(connection, @"
                CREATE UNIQUE INDEX IF NOT EXISTS IX_SyncMetadata_DatasetKey ON SyncMetadata(DatasetKey);
            ");

            // Bootstrap Sync Snapshot
            await ExecuteAsync(connection, @"
                CREATE TABLE IF NOT EXISTS BootstrapSyncSnapshot (
                    Id INTEGER PRIMARY KEY CHECK (Id = 1),
                    ServerTime TEXT NOT NULL,
                    ProtocolVersion TEXT NOT NULL,
                    DeviceContext TEXT NOT NULL,
                    RootIdentitySummary TEXT,
                    RawPayload TEXT,
                    LastSyncTimestamp TEXT,
                    LastSyncStatus TEXT NOT NULL DEFAULT 'never'
                );
            ");

            // Chat Sessions
            await ExecuteAsync(connection, @"
                CREATE TABLE IF NOT EXISTS ChatSessions (
                    Id TEXT PRIMARY KEY,
                    Title TEXT NOT NULL,
                    CreatedAt TEXT NOT NULL,
                    LastActivityAt TEXT NOT NULL,
                    ModelProfileName TEXT,
                    Mode INTEGER NOT NULL DEFAULT 0,
                    ResponseStyle INTEGER NOT NULL DEFAULT 0,
                    EstimatedTokens INTEGER NOT NULL DEFAULT 0,
                    ContextWindowTokens INTEGER NOT NULL DEFAULT 0,
                    ContextLoadPercent REAL NOT NULL DEFAULT 0
                );
            ");

            await ExecuteAsync(connection, @"
                CREATE TABLE IF NOT EXISTS ChatMessages (
                    Id TEXT PRIMARY KEY,
                    SessionId TEXT NOT NULL,
                    Role INTEGER NOT NULL,
                    Text TEXT NOT NULL,
                    CreatedAt TEXT NOT NULL,
                    EstimatedTokens INTEGER NOT NULL DEFAULT 0,
                    HasAttachments INTEGER NOT NULL DEFAULT 0,
                    FOREIGN KEY (SessionId) REFERENCES ChatSessions(Id) ON DELETE CASCADE
                );
            ");

            await ExecuteAsync(connection, @"
                CREATE INDEX IF NOT EXISTS IX_ChatMessages_SessionId ON ChatMessages(SessionId);
            ");

            // Chat Attachments
            await ExecuteAsync(connection, @"
                CREATE TABLE IF NOT EXISTS ChatAttachments (
                    Id TEXT PRIMARY KEY,
                    SessionId TEXT NOT NULL,
                    LogicalId TEXT NOT NULL,
                    LocalPath TEXT,
                    StorageKey TEXT,
                    MimeType TEXT,
                    Size INTEGER,
                    CreatedAt TEXT NOT NULL,
                    UpdatedAt TEXT,
                    FOREIGN KEY (SessionId) REFERENCES ChatSessions(Id) ON DELETE CASCADE
                );
            ");

            await ExecuteAsync(connection, @"
                CREATE INDEX IF NOT EXISTS IX_ChatAttachments_SessionId ON ChatAttachments(SessionId);
            ");

            // Recommendations
            await ExecuteAsync(connection, @"
                CREATE TABLE IF NOT EXISTS Recommendations (
                    Id TEXT PRIMARY KEY,
                    Content TEXT NOT NULL,
                    Status TEXT,
                    Source TEXT,
                    CreatedAt TEXT NOT NULL,
                    ItemId TEXT,
                    CategoryId TEXT,
                    OperationContext TEXT
                );
            ");

            // Request Drafts
            await ExecuteAsync(connection, @"
                CREATE TABLE IF NOT EXISTS RequestDrafts (
                    Id TEXT PRIMARY KEY,
                    Scope TEXT,
                    Owner TEXT,
                    PageContext TEXT,
                    TextPayload TEXT NOT NULL,
                    CreatedAt TEXT NOT NULL,
                    UpdatedAt TEXT NOT NULL,
                    AttachmentReferences TEXT,
                    SessionReferences TEXT
                );
            ");

            // Tool Log
            await ExecuteAsync(connection, @"
                CREATE TABLE IF NOT EXISTS ToolLog (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    InvocationId TEXT NOT NULL,
                    ToolName TEXT NOT NULL,
                    Status INTEGER NOT NULL,
                    Summary TEXT NOT NULL,
                    Data TEXT,
                    ErrorMessage TEXT,
                    SourceEndpoint TEXT,
                    LatencyMs INTEGER NOT NULL,
                    ExecutedAt TEXT NOT NULL
                );
            ");

            await ExecuteAsync(connection, @"
                CREATE INDEX IF NOT EXISTS IX_ToolLog_ExecutedAt ON ToolLog(ExecutedAt);
            ");

            // Operations / History
            await ExecuteAsync(connection, @"
                CREATE TABLE IF NOT EXISTS OperationsHistory (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    OperationId TEXT NOT NULL,
                    OperationType TEXT NOT NULL,
                    Description TEXT,
                    Payload TEXT,
                    ExecutedAt TEXT NOT NULL,
                    ExecutedBy TEXT
                );
            ");

            await ExecuteAsync(connection, @"
                CREATE INDEX IF NOT EXISTS IX_OperationsHistory_ExecutedAt ON OperationsHistory(ExecutedAt);
            ");

            // Directories (cached items from SyncServer)
            await ExecuteAsync(connection, @"
                CREATE TABLE IF NOT EXISTS DirectoryItems (
                    Id TEXT PRIMARY KEY,
                    ItemType TEXT NOT NULL,
                    ParentId TEXT,
                    Name TEXT NOT NULL,
                    Code TEXT,
                    Description TEXT,
                    Metadata TEXT,
                    LastSyncedAt TEXT NOT NULL,
                    IsDeleted INTEGER NOT NULL DEFAULT 0
                );
            ");

            await ExecuteAsync(connection, @"
                CREATE INDEX IF NOT EXISTS IX_DirectoryItems_ItemType ON DirectoryItems(ItemType);
            ");

            await ExecuteAsync(connection, @"
                CREATE INDEX IF NOT EXISTS IX_DirectoryItems_ParentId ON DirectoryItems(ParentId);
            ");

            // Sites (cached from SyncServer)
            await ExecuteAsync(connection, @"
                CREATE TABLE IF NOT EXISTS Sites (
                    Id TEXT PRIMARY KEY,
                    Name TEXT NOT NULL,
                    Code TEXT,
                    Description TEXT,
                    Metadata TEXT,
                    LastSyncedAt TEXT NOT NULL,
                    IsDeleted INTEGER NOT NULL DEFAULT 0
                );
            ");

            // Balances (cached from SyncServer)
            await ExecuteAsync(connection, @"
                CREATE TABLE IF NOT EXISTS Balances (
                    Id TEXT PRIMARY KEY,
                    ItemId TEXT NOT NULL,
                    SiteId TEXT NOT NULL,
                    Quantity REAL NOT NULL,
                    Unit TEXT,
                    LastSyncedAt TEXT NOT NULL,
                    FOREIGN KEY (ItemId) REFERENCES DirectoryItems(Id)
                );
            ");

            await ExecuteAsync(connection, @"
                CREATE INDEX IF NOT EXISTS IX_Balances_ItemId ON Balances(ItemId);
            ");

            await ExecuteAsync(connection, @"
                CREATE INDEX IF NOT EXISTS IX_Balances_SiteId ON Balances(SiteId);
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
        throw new NotSupportedException("Rollback of initial schema is not supported. Drop the database instead.");
    }

    private static async Task<int> ExecuteAsync(SqliteConnection connection, string sql)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        return await command.ExecuteNonQueryAsync();
    }
}
