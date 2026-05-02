using Microsoft.Data.Sqlite;
using Serilog;
using WarehouseAIWorkstation.Domain.Models;
using WarehouseAIWorkstation.Domain.Contracts;
using WarehouseAIWorkstation.Domain.Storage;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Infrastructure.Storage.Repositories;

public sealed class SqlitePrintSnapshotRepository : IPrintSnapshotRepository
{
    private readonly ISqliteDatabaseFactory _dbFactory;
    private readonly ILogger _logger;

    public SqlitePrintSnapshotRepository(ISqliteDatabaseFactory dbFactory, ILogger logger)
    {
        _dbFactory = dbFactory;
        _logger = logger.ForContext<SqlitePrintSnapshotRepository>();
    }

    public async Task<Result<bool>> InsertAsync(PrintSnapshotMetadata snapshot, string documentId, CancellationToken ct = default)
    {
        try
        {
            await using var connection = _dbFactory.CreateConnection();
            await using var command = connection.CreateCommand();
            command.CommandText = @"
                INSERT INTO PrintSnapshots (Id, DocumentId, PrintedAt, PrinterName, PageCount, SnapshotMetadata)
                VALUES (@Id, @DocumentId, @PrintedAt, @PrinterName, @PageCount, @SnapshotMetadata)";

            var id = Guid.NewGuid().ToString("N");
            command.Parameters.AddWithValue("@Id", id);
            command.Parameters.AddWithValue("@DocumentId", documentId);
            command.Parameters.AddWithValue("@PrintedAt", snapshot.PrintedAt.ToString("O"));
            command.Parameters.AddWithValue("@PrinterName", (object?)snapshot.PrinterName ?? DBNull.Value);
            command.Parameters.AddWithValue("@PageCount", snapshot.PageCount);
            command.Parameters.AddWithValue("@SnapshotMetadata", (object?)snapshot.AdditionalInfo ?? DBNull.Value);

            await connection.OpenAsync(ct);
            var rows = await command.ExecuteNonQueryAsync(ct);
            return Result<bool>.Success(rows > 0);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to insert print snapshot for document {DocumentId}", documentId);
            return Result<bool>.Failure($"Ошибка сохранения снимка печати: {ex.Message}");
        }
    }

    public async Task<Result<IReadOnlyList<PrintSnapshotMetadata>>> GetByDocumentIdAsync(string documentId, CancellationToken ct = default)
    {
        try
        {
            var list = new List<PrintSnapshotMetadata>();
            await using var connection = _dbFactory.CreateConnection();
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT * FROM PrintSnapshots WHERE DocumentId = @DocumentId ORDER BY PrintedAt DESC";
            command.Parameters.AddWithValue("@DocumentId", documentId);

            await connection.OpenAsync(ct);
            await using var reader = await command.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                list.Add(MapToSnapshot(reader));
            }
            return Result<IReadOnlyList<PrintSnapshotMetadata>>.Success(list);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to get print snapshots by document id {DocumentId}", documentId);
            return Result<IReadOnlyList<PrintSnapshotMetadata>>.Failure($"Ошибка чтения снимков: {ex.Message}");
        }
    }

    public async Task<Result<IReadOnlyList<PrintSnapshotMetadata>>> GetByDateRangeAsync(DateTime from, DateTime to, CancellationToken ct = default)
    {
        try
        {
            var list = new List<PrintSnapshotMetadata>();
            await using var connection = _dbFactory.CreateConnection();
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT * FROM PrintSnapshots WHERE PrintedAt >= @From AND PrintedAt <= @To ORDER BY PrintedAt DESC";
            command.Parameters.AddWithValue("@From", from.ToString("O"));
            command.Parameters.AddWithValue("@To", to.ToString("O"));

            await connection.OpenAsync(ct);
            await using var reader = await command.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                list.Add(MapToSnapshot(reader));
            }
            return Result<IReadOnlyList<PrintSnapshotMetadata>>.Success(list);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to get print snapshots by date range");
            return Result<IReadOnlyList<PrintSnapshotMetadata>>.Failure($"Ошибка чтения снимков: {ex.Message}");
        }
    }

    public async Task<Result<IReadOnlyList<PrintSnapshotMetadata>>> GetAllAsync(CancellationToken ct = default)
    {
        try
        {
            var list = new List<PrintSnapshotMetadata>();
            await using var connection = _dbFactory.CreateConnection();
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT * FROM PrintSnapshots ORDER BY PrintedAt DESC";

            await connection.OpenAsync(ct);
            await using var reader = await command.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                list.Add(MapToSnapshot(reader));
            }
            return Result<IReadOnlyList<PrintSnapshotMetadata>>.Success(list);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to get all print snapshots");
            return Result<IReadOnlyList<PrintSnapshotMetadata>>.Failure($"Ошибка чтения снимков: {ex.Message}");
        }
    }

    public async Task<Result<bool>> DeleteAsync(string id, CancellationToken ct = default)
    {
        try
        {
            await using var connection = _dbFactory.CreateConnection();
            await using var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM PrintSnapshots WHERE Id = @Id";
            command.Parameters.AddWithValue("@Id", id);

            await connection.OpenAsync(ct);
            var rows = await command.ExecuteNonQueryAsync(ct);
            return Result<bool>.Success(rows > 0);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to delete print snapshot {Id}", id);
            return Result<bool>.Failure($"Ошибка удаления снимка: {ex.Message}");
        }
    }

    private static PrintSnapshotMetadata MapToSnapshot(SqliteDataReader reader)
    {
        return new PrintSnapshotMetadata
        {
            PrinterName = reader.IsDBNull(reader.GetOrdinal("PrinterName")) ? string.Empty : reader.GetString(reader.GetOrdinal("PrinterName")),
            PageCount = reader.GetInt32(reader.GetOrdinal("PageCount")),
            PrintedAt = DateTime.Parse(reader.GetString(reader.GetOrdinal("PrintedAt"))),
            AdditionalInfo = reader.IsDBNull(reader.GetOrdinal("SnapshotMetadata")) ? null : reader.GetString(reader.GetOrdinal("SnapshotMetadata"))
        };
    }
}
