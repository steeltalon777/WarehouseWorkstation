using Microsoft.Data.Sqlite;
using WarehouseAIWorkstation.Domain.Storage;

namespace WarehouseAIWorkstation.Infrastructure.Storage.Migrations;

/// <summary>
/// Adds tables for document printing and snapshots.
/// Target version: 3
/// </summary>
public sealed class DocumentPrintSchemaMigration : IMigration
{
    private readonly ISqliteDatabaseFactory _dbFactory;

    public int TargetVersion => 3;
    public string Name => "Document Print Schema (Stage 7)";

    public DocumentPrintSchemaMigration(ISqliteDatabaseFactory dbFactory)
    {
        _dbFactory = dbFactory;
    }

    public async Task ApplyAsync(CancellationToken ct = default)
    {
        await using var connection = _dbFactory.CreateConnection();
        await using var transaction = connection.BeginTransaction();

        try
        {
            // Printed Documents
            await ExecuteAsync(connection, @"
                CREATE TABLE IF NOT EXISTS PrintedDocuments (
                    Id TEXT PRIMARY KEY,
                    OperationId TEXT NOT NULL,
                    DocumentType TEXT NOT NULL,
                    TemplateName TEXT,
                    GeneratedAt TEXT NOT NULL,
                    FilePath TEXT,
                    Metadata TEXT,
                    HtmlContent TEXT
                );
            ");

            await ExecuteAsync(connection, @"
                CREATE INDEX IF NOT EXISTS IX_PrintedDocuments_OperationId ON PrintedDocuments(OperationId);
            ");

            await ExecuteAsync(connection, @"
                CREATE INDEX IF NOT EXISTS IX_PrintedDocuments_GeneratedAt ON PrintedDocuments(GeneratedAt);
            ");

            // Print Snapshots
            await ExecuteAsync(connection, @"
                CREATE TABLE IF NOT EXISTS PrintSnapshots (
                    Id TEXT PRIMARY KEY,
                    DocumentId TEXT NOT NULL,
                    PrintedAt TEXT NOT NULL,
                    PrinterName TEXT,
                    PageCount INTEGER,
                    SnapshotMetadata TEXT,
                    FOREIGN KEY (DocumentId) REFERENCES PrintedDocuments(Id) ON DELETE CASCADE
                );
            ");

            await ExecuteAsync(connection, @"
                CREATE INDEX IF NOT EXISTS IX_PrintSnapshots_DocumentId ON PrintSnapshots(DocumentId);
            ");

            await ExecuteAsync(connection, @"
                CREATE INDEX IF NOT EXISTS IX_PrintSnapshots_PrintedAt ON PrintSnapshots(PrintedAt);
            ");

            // Performance indexes for Stage 7
            await ExecuteAsync(connection, @"
                CREATE INDEX IF NOT EXISTS IX_PrintedDocuments_DocumentType ON PrintedDocuments(DocumentType);
            ");

            await ExecuteAsync(connection, @"
                CREATE INDEX IF NOT EXISTS IX_PrintSnapshots_PrinterName ON PrintSnapshots(PrinterName);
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
        throw new NotSupportedException("Rollback of Document Print schema is not supported. Drop tables manually instead.");
    }

    private static async Task<int> ExecuteAsync(SqliteConnection connection, string sql)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        return await command.ExecuteNonQueryAsync();
    }
}
