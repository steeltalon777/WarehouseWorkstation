using Microsoft.Data.Sqlite;
using WarehouseAIWorkstation.Domain.Contracts;
using WarehouseAIWorkstation.Domain.Sync;
using WarehouseAIWorkstation.Infrastructure.Storage;

namespace WarehouseAIWorkstation.Infrastructure.Storage.Repositories;

/// <summary>
/// SQLite implementation of IAttachmentMetadataRepository.
/// </summary>
public sealed class SqliteAttachmentMetadataRepository : RepositoryBase, IAttachmentMetadataRepository
{
    public SqliteAttachmentMetadataRepository(ISqliteDatabaseFactory dbFactory) : base(dbFactory) { }

    public async Task<bool> SaveAsync(AttachmentMetadata metadata, CancellationToken ct = default)
    {
        await ExecuteWithParamsAsync(
            @"INSERT OR REPLACE INTO ChatAttachments 
              (Id, SessionId, LogicalId, LocalPath, StorageKey, MimeType, Size, CreatedAt, UpdatedAt)
              VALUES (@id, @sessionId, @logicalId, @localPath, @storageKey, @mime, @size, @createdAt, @updatedAt);",
            cmd =>
            {
                cmd.Parameters.AddWithValue("@id", metadata.Id);
                cmd.Parameters.AddWithValue("@sessionId", metadata.SessionId);
                cmd.Parameters.AddWithValue("@logicalId", metadata.LogicalId);
                cmd.Parameters.AddWithValue("@localPath", (object?)metadata.LocalPath ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@storageKey", (object?)metadata.StorageKey ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@mime", (object?)metadata.MimeType ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@size", (object?)metadata.Size ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@createdAt", metadata.CreatedAt.ToString("O"));
                cmd.Parameters.AddWithValue("@updatedAt", (object?)metadata.UpdatedAt?.ToString("O") ?? DBNull.Value);
            },
            ct);
        return true;
    }

    public async Task<AttachmentMetadata?> GetByIdAsync(string id, CancellationToken ct = default)
    {
        return await QueryFirstOrDefaultAsync(
            "SELECT Id, SessionId, LogicalId, LocalPath, StorageKey, MimeType, Size, CreatedAt, UpdatedAt FROM ChatAttachments WHERE Id = @id;",
            MapAttachment,
            ct,
            ("@id", id));
    }

    public async Task<IReadOnlyList<AttachmentMetadata>> GetBySessionIdAsync(string sessionId, CancellationToken ct = default)
    {
        return await QueryAsync(
            "SELECT Id, SessionId, LogicalId, LocalPath, StorageKey, MimeType, Size, CreatedAt, UpdatedAt FROM ChatAttachments WHERE SessionId = @sessionId;",
            MapAttachment,
            ct,
            ("@sessionId", sessionId));
    }

    public async Task<bool> DeleteAsync(string id, CancellationToken ct = default)
    {
        var affected = await ExecuteWithParamsAsync(
            "DELETE FROM ChatAttachments WHERE Id = @id;",
            cmd => cmd.Parameters.AddWithValue("@id", id),
            ct);
        return affected > 0;
    }

    public async Task<int> DeleteBySessionIdAsync(string sessionId, CancellationToken ct = default)
    {
        return await ExecuteWithParamsAsync(
            "DELETE FROM ChatAttachments WHERE SessionId = @sessionId;",
            cmd => cmd.Parameters.AddWithValue("@sessionId", sessionId),
            ct);
    }

    private static AttachmentMetadata MapAttachment(SqliteDataReader reader)
    {
        return new AttachmentMetadata
        {
            Id = reader.GetString(0),
            SessionId = reader.GetString(1),
            LogicalId = reader.GetString(2),
            LocalPath = reader.IsDBNull(3) ? null : reader.GetString(3),
            StorageKey = reader.IsDBNull(4) ? null : reader.GetString(4),
            MimeType = reader.IsDBNull(5) ? null : reader.GetString(5),
            Size = reader.IsDBNull(6) ? null : reader.GetInt64(6),
            CreatedAt = DateTime.Parse(reader.GetString(7)),
            UpdatedAt = reader.IsDBNull(8) ? null : DateTime.Parse(reader.GetString(8))
        };
    }
}
