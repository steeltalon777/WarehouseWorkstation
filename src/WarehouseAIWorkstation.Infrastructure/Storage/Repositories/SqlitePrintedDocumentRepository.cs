using System.Text.Json;
using Microsoft.Data.Sqlite;
using Serilog;
using WarehouseAIWorkstation.Domain.Models;
using WarehouseAIWorkstation.Domain.Contracts;
using WarehouseAIWorkstation.Domain.Storage;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Infrastructure.Storage.Repositories;

public sealed class SqlitePrintedDocumentRepository : IPrintedDocumentRepository
{
    private readonly ISqliteDatabaseFactory _dbFactory;
    private readonly ILogger _logger;

    public SqlitePrintedDocumentRepository(ISqliteDatabaseFactory dbFactory, ILogger logger)
    {
        _dbFactory = dbFactory;
        _logger = logger.ForContext<SqlitePrintedDocumentRepository>();
    }

    public async Task<Result<bool>> UpsertAsync(PrintedDocument document, CancellationToken ct = default)
    {
        try
        {
            await using var connection = _dbFactory.CreateConnection();
            await using var command = connection.CreateCommand();
            command.CommandText = @"
                INSERT INTO PrintedDocuments (Id, OperationId, DocumentType, TemplateName, GeneratedAt, FilePath, Metadata, HtmlContent)
                VALUES (@Id, @OperationId, @DocumentType, @TemplateName, @GeneratedAt, @FilePath, @Metadata, @HtmlContent)
                ON CONFLICT(Id) DO UPDATE SET
                    OperationId = @OperationId,
                    DocumentType = @DocumentType,
                    TemplateName = @TemplateName,
                    GeneratedAt = @GeneratedAt,
                    FilePath = @FilePath,
                    Metadata = @Metadata,
                    HtmlContent = @HtmlContent";

            command.Parameters.AddWithValue("@Id", document.Id);
            command.Parameters.AddWithValue("@OperationId", document.OperationId);
            command.Parameters.AddWithValue("@DocumentType", document.DocumentType);
            command.Parameters.AddWithValue("@TemplateName", (object?)document.TemplateName ?? DBNull.Value);
            command.Parameters.AddWithValue("@GeneratedAt", document.GeneratedAt.ToString("O"));
            command.Parameters.AddWithValue("@FilePath", (object?)document.FilePath ?? DBNull.Value);
            command.Parameters.AddWithValue("@Metadata", (object?)document.Metadata ?? DBNull.Value);
            command.Parameters.AddWithValue("@HtmlContent", (object?)document.HtmlContent ?? DBNull.Value);

            await connection.OpenAsync(ct);
            var rows = await command.ExecuteNonQueryAsync(ct);
            return Result<bool>.Success(rows > 0);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to upsert printed document {Id}", document.Id);
            return Result<bool>.Failure($"Ошибка сохранения документа: {ex.Message}");
        }
    }

    public async Task<Result<PrintedDocument?>> GetByIdAsync(string id, CancellationToken ct = default)
    {
        try
        {
            await using var connection = _dbFactory.CreateConnection();
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT * FROM PrintedDocuments WHERE Id = @Id";
            command.Parameters.AddWithValue("@Id", id);

            await connection.OpenAsync(ct);
            await using var reader = await command.ExecuteReaderAsync(ct);
            if (await reader.ReadAsync(ct))
            {
                return Result<PrintedDocument?>.Success(MapToDocument(reader));
            }
            return Result<PrintedDocument?>.Success(null);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to get printed document by id {Id}", id);
            return Result<PrintedDocument?>.Failure($"Ошибка чтения документа: {ex.Message}");
        }
    }

    public async Task<Result<IReadOnlyList<PrintedDocument>>> GetAllAsync(CancellationToken ct = default)
    {
        try
        {
            var list = new List<PrintedDocument>();
            await using var connection = _dbFactory.CreateConnection();
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT * FROM PrintedDocuments ORDER BY GeneratedAt DESC";

            await connection.OpenAsync(ct);
            await using var reader = await command.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                list.Add(MapToDocument(reader));
            }
            return Result<IReadOnlyList<PrintedDocument>>.Success(list);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to get all printed documents");
            return Result<IReadOnlyList<PrintedDocument>>.Failure($"Ошибка чтения документов: {ex.Message}");
        }
    }

    public async Task<Result<IReadOnlyList<PrintedDocument>>> GetByOperationIdAsync(string operationId, CancellationToken ct = default)
    {
        try
        {
            var list = new List<PrintedDocument>();
            await using var connection = _dbFactory.CreateConnection();
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT * FROM PrintedDocuments WHERE OperationId = @OperationId ORDER BY GeneratedAt DESC";
            command.Parameters.AddWithValue("@OperationId", operationId);

            await connection.OpenAsync(ct);
            await using var reader = await command.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                list.Add(MapToDocument(reader));
            }
            return Result<IReadOnlyList<PrintedDocument>>.Success(list);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to get printed documents by operation id {OperationId}", operationId);
            return Result<IReadOnlyList<PrintedDocument>>.Failure($"Ошибка чтения документов: {ex.Message}");
        }
    }

    public async Task<Result<IReadOnlyList<PrintedDocument>>> GetByDateRangeAsync(DateTime from, DateTime to, CancellationToken ct = default)
    {
        try
        {
            var list = new List<PrintedDocument>();
            await using var connection = _dbFactory.CreateConnection();
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT * FROM PrintedDocuments WHERE GeneratedAt >= @From AND GeneratedAt <= @To ORDER BY GeneratedAt DESC";
            command.Parameters.AddWithValue("@From", from.ToString("O"));
            command.Parameters.AddWithValue("@To", to.ToString("O"));

            await connection.OpenAsync(ct);
            await using var reader = await command.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                list.Add(MapToDocument(reader));
            }
            return Result<IReadOnlyList<PrintedDocument>>.Success(list);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to get printed documents by date range");
            return Result<IReadOnlyList<PrintedDocument>>.Failure($"Ошибка чтения документов: {ex.Message}");
        }
    }

    public async Task<Result<bool>> DeleteAsync(string id, CancellationToken ct = default)
    {
        try
        {
            await using var connection = _dbFactory.CreateConnection();
            await using var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM PrintedDocuments WHERE Id = @Id";
            command.Parameters.AddWithValue("@Id", id);

            await connection.OpenAsync(ct);
            var rows = await command.ExecuteNonQueryAsync(ct);
            return Result<bool>.Success(rows > 0);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to delete printed document {Id}", id);
            return Result<bool>.Failure($"Ошибка удаления документа: {ex.Message}");
        }
    }

    public async Task<Result<int>> PurgeOlderThanAsync(DateTime cutoff, CancellationToken ct = default)
    {
        try
        {
            await using var connection = _dbFactory.CreateConnection();
            await using var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM PrintedDocuments WHERE GeneratedAt < @Cutoff";
            command.Parameters.AddWithValue("@Cutoff", cutoff.ToString("O"));

            await connection.OpenAsync(ct);
            var rows = await command.ExecuteNonQueryAsync(ct);
            return Result<int>.Success(rows);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to purge old printed documents");
            return Result<int>.Failure($"Ошибка очистки документов: {ex.Message}");
        }
    }

    private static PrintedDocument MapToDocument(SqliteDataReader reader)
    {
        return new PrintedDocument
        {
            Id = reader.GetString(reader.GetOrdinal("Id")),
            OperationId = reader.GetString(reader.GetOrdinal("OperationId")),
            DocumentType = reader.GetString(reader.GetOrdinal("DocumentType")),
            TemplateName = reader.IsDBNull(reader.GetOrdinal("TemplateName")) ? null : reader.GetString(reader.GetOrdinal("TemplateName")),
            GeneratedAt = DateTime.Parse(reader.GetString(reader.GetOrdinal("GeneratedAt"))),
            FilePath = reader.IsDBNull(reader.GetOrdinal("FilePath")) ? null : reader.GetString(reader.GetOrdinal("FilePath")),
            Metadata = reader.IsDBNull(reader.GetOrdinal("Metadata")) ? null : reader.GetString(reader.GetOrdinal("Metadata")),
            HtmlContent = reader.IsDBNull(reader.GetOrdinal("HtmlContent")) ? null : reader.GetString(reader.GetOrdinal("HtmlContent"))
        };
    }
}
