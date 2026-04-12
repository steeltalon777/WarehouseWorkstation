using Microsoft.Data.Sqlite;
using WarehouseAIWorkstation.Domain.Contracts;
using WarehouseAIWorkstation.Domain.Sync;
using WarehouseAIWorkstation.Infrastructure.Storage;

namespace WarehouseAIWorkstation.Infrastructure.Storage.Repositories;

/// <summary>
/// SQLite implementation of IRequestDraftRepository.
/// </summary>
public sealed class SqliteRequestDraftRepository : RepositoryBase, IRequestDraftRepository
{
    public SqliteRequestDraftRepository(ISqliteDatabaseFactory dbFactory) : base(dbFactory) { }

    public async Task<bool> SaveAsync(RequestDraft draft, CancellationToken ct = default)
    {
        await ExecuteWithParamsAsync(
            @"INSERT OR REPLACE INTO RequestDrafts 
              (Id, Scope, Owner, PageContext, TextPayload, CreatedAt, UpdatedAt, AttachmentReferences, SessionReferences)
              VALUES (@id, @scope, @owner, @pageCtx, @payload, @createdAt, @updatedAt, @attachments, @sessions);",
            cmd =>
            {
                cmd.Parameters.AddWithValue("@id", draft.Id);
                cmd.Parameters.AddWithValue("@scope", (object?)draft.Scope ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@owner", (object?)draft.Owner ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@pageCtx", (object?)draft.PageContext ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@payload", draft.TextPayload);
                cmd.Parameters.AddWithValue("@createdAt", draft.CreatedAt.ToString("O"));
                cmd.Parameters.AddWithValue("@updatedAt", draft.UpdatedAt.ToString("O"));
                cmd.Parameters.AddWithValue("@attachments", (object?)draft.AttachmentReferences ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@sessions", (object?)draft.SessionReferences ?? DBNull.Value);
            },
            ct);
        return true;
    }

    public async Task<RequestDraft?> GetByIdAsync(string id, CancellationToken ct = default)
    {
        return await QueryFirstOrDefaultAsync(
            "SELECT Id, Scope, Owner, PageContext, TextPayload, CreatedAt, UpdatedAt, AttachmentReferences, SessionReferences FROM RequestDrafts WHERE Id = @id;",
            MapDraft,
            ct,
            ("@id", id));
    }

    public async Task<IReadOnlyList<RequestDraft>> GetAllAsync(CancellationToken ct = default)
    {
        return await QueryAsync(
            "SELECT Id, Scope, Owner, PageContext, TextPayload, CreatedAt, UpdatedAt, AttachmentReferences, SessionReferences FROM RequestDrafts ORDER BY UpdatedAt DESC;",
            MapDraft,
            ct);
    }

    public async Task<IReadOnlyList<RequestDraft>> GetByOwnerAsync(string owner, CancellationToken ct = default)
    {
        return await QueryAsync(
            "SELECT Id, Scope, Owner, PageContext, TextPayload, CreatedAt, UpdatedAt, AttachmentReferences, SessionReferences FROM RequestDrafts WHERE Owner = @owner ORDER BY UpdatedAt DESC;",
            MapDraft,
            ct,
            ("@owner", owner));
    }

    public async Task<bool> DeleteAsync(string id, CancellationToken ct = default)
    {
        var affected = await ExecuteWithParamsAsync(
            "DELETE FROM RequestDrafts WHERE Id = @id;",
            cmd => cmd.Parameters.AddWithValue("@id", id),
            ct);
        return affected > 0;
    }

    private static RequestDraft MapDraft(SqliteDataReader reader)
    {
        return new RequestDraft
        {
            Id = reader.GetString(0),
            Scope = reader.IsDBNull(1) ? null : reader.GetString(1),
            Owner = reader.IsDBNull(2) ? null : reader.GetString(2),
            PageContext = reader.IsDBNull(3) ? null : reader.GetString(3),
            TextPayload = reader.GetString(4),
            CreatedAt = DateTime.Parse(reader.GetString(5)),
            UpdatedAt = DateTime.Parse(reader.GetString(6)),
            AttachmentReferences = reader.IsDBNull(7) ? null : reader.GetString(7),
            SessionReferences = reader.IsDBNull(8) ? null : reader.GetString(8)
        };
    }
}
