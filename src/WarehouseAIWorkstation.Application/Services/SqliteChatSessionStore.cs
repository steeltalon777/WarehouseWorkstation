using Microsoft.Data.Sqlite;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Domain.Attachments;
using WarehouseAIWorkstation.Domain.Chat;
using WarehouseAIWorkstation.Domain.Sync;
using WarehouseAIWorkstation.Infrastructure.Storage;

namespace WarehouseAIWorkstation.Application.Services;

/// <summary>
/// SQLite implementation of IChatSessionStore.
/// </summary>
public sealed class SqliteChatSessionStore : RepositoryBase, IChatSessionStore
{
    public SqliteChatSessionStore(ISqliteDatabaseFactory dbFactory) : base(dbFactory) { }

    public async Task<ChatSession> CreateSessionAsync(ChatSession session, CancellationToken cancellationToken = default)
    {
        await ExecuteWithParamsAsync(
            @"INSERT INTO ChatSessions 
              (Id, Title, CreatedAt, LastActivityAt, ModelProfileName, Mode, ResponseStyle, EstimatedTokens, ContextWindowTokens, ContextLoadPercent)
              VALUES (@id, @title, @createdAt, @lastActivity, @model, @mode, @style, @estTokens, @ctxTokens, @ctxLoad);",
            cmd =>
            {
                cmd.Parameters.AddWithValue("@id", session.Id.ToString("N"));
                cmd.Parameters.AddWithValue("@title", session.Title);
                cmd.Parameters.AddWithValue("@createdAt", session.CreatedAt.ToString("O"));
                cmd.Parameters.AddWithValue("@lastActivity", session.LastActivityAt.ToString("O"));
                cmd.Parameters.AddWithValue("@model", (object?)session.ModelProfileName ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@mode", (int)session.Mode);
                cmd.Parameters.AddWithValue("@style", (int)session.ResponseStyle);
                cmd.Parameters.AddWithValue("@estTokens", session.EstimatedTokens);
                cmd.Parameters.AddWithValue("@ctxTokens", session.ContextWindowTokens);
                cmd.Parameters.AddWithValue("@ctxLoad", session.ContextLoadPercent);
            },
            cancellationToken);
        return session;
    }

    public async Task<IReadOnlyList<ChatSession>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await QueryAsync(
            "SELECT Id, Title, CreatedAt, LastActivityAt, ModelProfileName, Mode, ResponseStyle, EstimatedTokens, ContextWindowTokens, ContextLoadPercent FROM ChatSessions ORDER BY LastActivityAt DESC;",
            MapSession,
            cancellationToken);
    }

    public async Task<ChatSession?> GetByIdAsync(Guid sessionId, CancellationToken cancellationToken = default)
    {
        return await QueryFirstOrDefaultAsync(
            "SELECT Id, Title, CreatedAt, LastActivityAt, ModelProfileName, Mode, ResponseStyle, EstimatedTokens, ContextWindowTokens, ContextLoadPercent FROM ChatSessions WHERE Id = @id;",
            MapSession,
            cancellationToken,
            ("@id", sessionId.ToString("N")));
    }

    public async Task<bool> UpdateAsync(ChatSession session, CancellationToken cancellationToken = default)
    {
        var affected = await ExecuteWithParamsAsync(
            @"UPDATE ChatSessions 
              SET Title = @title, LastActivityAt = @lastActivity, ModelProfileName = @model, 
                  Mode = @mode, ResponseStyle = @style, EstimatedTokens = @estTokens, 
                  ContextWindowTokens = @ctxTokens, ContextLoadPercent = @ctxLoad
              WHERE Id = @id;",
            cmd =>
            {
                cmd.Parameters.AddWithValue("@id", session.Id.ToString("N"));
                cmd.Parameters.AddWithValue("@title", session.Title);
                cmd.Parameters.AddWithValue("@lastActivity", session.LastActivityAt.ToString("O"));
                cmd.Parameters.AddWithValue("@model", (object?)session.ModelProfileName ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@mode", (int)session.Mode);
                cmd.Parameters.AddWithValue("@style", (int)session.ResponseStyle);
                cmd.Parameters.AddWithValue("@estTokens", session.EstimatedTokens);
                cmd.Parameters.AddWithValue("@ctxTokens", session.ContextWindowTokens);
                cmd.Parameters.AddWithValue("@ctxLoad", session.ContextLoadPercent);
            },
            cancellationToken);
        return affected > 0;
    }

    public async Task<bool> DeleteAsync(Guid sessionId, CancellationToken cancellationToken = default)
    {
        var affected = await ExecuteWithParamsAsync(
            "DELETE FROM ChatSessions WHERE Id = @id;",
            cmd => cmd.Parameters.AddWithValue("@id", sessionId.ToString("N")),
            cancellationToken);
        return affected > 0;
    }

    public async Task AddMessageAsync(ChatMessage message, CancellationToken cancellationToken = default)
    {
        await ExecuteWithParamsAsync(
            @"INSERT INTO ChatMessages 
              (Id, SessionId, Role, Text, CreatedAt, EstimatedTokens, HasAttachments)
              VALUES (@id, @sessionId, @role, @text, @createdAt, @tokens, @hasAttachments);",
            cmd =>
            {
                cmd.Parameters.AddWithValue("@id", message.Id.ToString("N"));
                cmd.Parameters.AddWithValue("@sessionId", message.SessionId.ToString("N"));
                cmd.Parameters.AddWithValue("@role", (int)message.Role);
                cmd.Parameters.AddWithValue("@text", message.Text);
                cmd.Parameters.AddWithValue("@createdAt", message.CreatedAt.ToString("O"));
                cmd.Parameters.AddWithValue("@tokens", message.EstimatedTokens);
                cmd.Parameters.AddWithValue("@hasAttachments", message.HasAttachments ? 1 : 0);
            },
            cancellationToken);

        // Update session last activity
        await ExecuteWithParamsAsync(
            "UPDATE ChatSessions SET LastActivityAt = @lastActivity WHERE Id = @sessionId;",
            cmd =>
            {
                cmd.Parameters.AddWithValue("@lastActivity", message.CreatedAt.ToString("O"));
                cmd.Parameters.AddWithValue("@sessionId", message.SessionId.ToString("N"));
            },
            cancellationToken);
    }

    public async Task<IReadOnlyList<ChatMessage>> GetMessagesAsync(Guid sessionId, CancellationToken cancellationToken = default)
    {
        return await QueryAsync(
            "SELECT Id, SessionId, Role, Text, CreatedAt, EstimatedTokens, HasAttachments FROM ChatMessages WHERE SessionId = @sessionId ORDER BY CreatedAt ASC;",
            MapMessage,
            cancellationToken,
            ("@sessionId", sessionId.ToString("N")));
    }

    public async Task AddAttachmentAsync(ChatAttachment attachment, CancellationToken cancellationToken = default)
    {
        await ExecuteWithParamsAsync(
            @"INSERT INTO ChatAttachments 
              (Id, SessionId, LogicalId, LocalPath, StorageKey, MimeType, Size, CreatedAt, UpdatedAt)
              VALUES (@id, @sessionId, @logicalId, @localPath, @storageKey, @mime, @size, @createdAt, @updatedAt);",
            cmd =>
            {
                cmd.Parameters.AddWithValue("@id", attachment.Id.ToString("N"));
                cmd.Parameters.AddWithValue("@sessionId", attachment.SessionId.ToString("N"));
                cmd.Parameters.AddWithValue("@logicalId", attachment.Id.ToString("N")); // LogicalId = Id for now
                cmd.Parameters.AddWithValue("@localPath", attachment.LocalPath);
                cmd.Parameters.AddWithValue("@storageKey", (object?)null ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@mime", attachment.MimeType);
                cmd.Parameters.AddWithValue("@size", attachment.FileSizeBytes);
                cmd.Parameters.AddWithValue("@createdAt", attachment.CreatedAt.ToString("O"));
                cmd.Parameters.AddWithValue("@updatedAt", (object?)null ?? DBNull.Value);
            },
            cancellationToken);
    }

    public async Task RemoveAttachmentAsync(Guid attachmentId, CancellationToken cancellationToken = default)
    {
        await ExecuteWithParamsAsync(
            "DELETE FROM ChatAttachments WHERE Id = @id;",
            cmd => cmd.Parameters.AddWithValue("@id", attachmentId.ToString("N")),
            cancellationToken);
    }

    public async Task<IReadOnlyList<ChatAttachment>> GetAttachmentsAsync(Guid sessionId, CancellationToken cancellationToken = default)
    {
        var metadataList = await QueryAsync(
            "SELECT Id, SessionId, LogicalId, LocalPath, StorageKey, MimeType, Size, CreatedAt, UpdatedAt FROM ChatAttachments WHERE SessionId = @sessionId ORDER BY CreatedAt DESC;",
            MapAttachmentMetadata,
            cancellationToken,
            ("@sessionId", sessionId.ToString("N")));

        // Map back to ChatAttachment domain model
        return metadataList.Select(m => new ChatAttachment
        {
            Id = Guid.Parse(m.Id),
            SessionId = Guid.Parse(m.SessionId),
            FileName = Path.GetFileName(m.LocalPath ?? ""),
            FileExtension = Path.GetExtension(m.LocalPath ?? ""),
            MimeType = m.MimeType ?? "application/octet-stream",
            LocalPath = m.LocalPath ?? "",
            FileSizeBytes = m.Size ?? 0,
            IntakeMode = Domain.Attachments.AttachmentIntakeMode.DirectText,
            ProcessingStatus = Domain.Attachments.AttachmentProcessingStatus.Pending,
            CreatedAt = m.CreatedAt,
            ExtractedSummary = null
        }).ToList();
    }

    public async Task<bool> UpdateMessageAsync(ChatMessage message, CancellationToken cancellationToken = default)
    {
        var affected = await ExecuteWithParamsAsync(
            @"UPDATE ChatMessages
              SET Text = @text, EstimatedTokens = @tokens, HasAttachments = @hasAttachments
              WHERE Id = @id;",
            cmd =>
            {
                cmd.Parameters.AddWithValue("@id", message.Id.ToString("N"));
                cmd.Parameters.AddWithValue("@text", message.Text);
                cmd.Parameters.AddWithValue("@tokens", message.EstimatedTokens);
                cmd.Parameters.AddWithValue("@hasAttachments", message.HasAttachments ? 1 : 0);
            },
            cancellationToken);
        return affected > 0;
    }

    public async Task<bool> HasDataAsync(CancellationToken cancellationToken = default)
    {
        var count = await QueryFirstOrDefaultAsync(
            "SELECT COUNT(*) FROM ChatSessions;",
            reader => reader.GetInt32(0),
            cancellationToken);
        return count > 0;
    }

    private static ChatSession MapSession(SqliteDataReader reader)
    {
        return new ChatSession
        {
            Id = Guid.Parse(reader.GetString(0)),
            Title = reader.GetString(1),
            CreatedAt = DateTime.Parse(reader.GetString(2)),
            LastActivityAt = DateTime.Parse(reader.GetString(3)),
            ModelProfileName = reader.IsDBNull(4) ? null : reader.GetString(4),
            Mode = (ChatMode)reader.GetInt32(5),
            ResponseStyle = (ChatResponseStyle)reader.GetInt32(6),
            EstimatedTokens = reader.GetInt32(7),
            ContextWindowTokens = reader.GetInt32(8),
            ContextLoadPercent = reader.GetDouble(9)
        };
    }

    private static ChatMessage MapMessage(SqliteDataReader reader)
    {
        return new ChatMessage
        {
            Id = Guid.Parse(reader.GetString(0)),
            SessionId = Guid.Parse(reader.GetString(1)),
            Role = (ChatMessageRole)reader.GetInt32(2),
            Text = reader.GetString(3),
            CreatedAt = DateTime.Parse(reader.GetString(4)),
            EstimatedTokens = reader.GetInt32(5),
            HasAttachments = reader.GetInt32(6) != 0
        };
    }

    private static AttachmentMetadata MapAttachmentMetadata(SqliteDataReader reader)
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
