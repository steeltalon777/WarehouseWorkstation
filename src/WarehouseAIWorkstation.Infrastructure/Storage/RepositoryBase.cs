namespace WarehouseAIWorkstation.Infrastructure.Storage;

/// <summary>
/// Base class for all repository implementations providing common SQLite operations.
/// </summary>
public abstract class RepositoryBase
{
    protected readonly ISqliteDatabaseFactory DbFactory;

    protected RepositoryBase(ISqliteDatabaseFactory dbFactory)
    {
        DbFactory = dbFactory;
    }

    protected T ExecuteScalar<T>(string sql, Func<Microsoft.Data.Sqlite.SqliteCommand, T> map)
    {
        using var connection = DbFactory.CreateConnection();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        return map(command);
    }

    protected async Task<T> ExecuteScalarAsync<T>(
        string sql,
        Func<Microsoft.Data.Sqlite.SqliteDataReader, T> map,
        CancellationToken ct = default)
    {
        await using var connection = DbFactory.CreateConnection();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await using var reader = await command.ExecuteReaderAsync(ct);
        if (await reader.ReadAsync(ct))
            return map(reader);
        return default!;
    }

    protected async Task<IReadOnlyList<T>> QueryAsync<T>(
        string sql,
        Func<Microsoft.Data.Sqlite.SqliteDataReader, T> map,
        CancellationToken ct = default,
        params (string Name, object? Value)[] parameters)
    {
        var results = new List<T>();
        await using var connection = DbFactory.CreateConnection();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        foreach (var (name, value) in parameters)
            command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            results.Add(map(reader));
        }
        return results;
    }

    protected async Task<T?> QueryFirstOrDefaultAsync<T>(
        string sql,
        Func<Microsoft.Data.Sqlite.SqliteDataReader, T> map,
        CancellationToken ct = default,
        params (string Name, object? Value)[] parameters)
    {
        await using var connection = DbFactory.CreateConnection();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        foreach (var (name, value) in parameters)
            command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        await using var reader = await command.ExecuteReaderAsync(ct);
        if (await reader.ReadAsync(ct))
            return map(reader);
        return default;
    }

    protected async Task<int> ExecuteAsync(string sql, CancellationToken ct = default)
    {
        await using var connection = DbFactory.CreateConnection();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        return await command.ExecuteNonQueryAsync(ct);
    }

    protected async Task<int> ExecuteWithParamsAsync(
        string sql,
        Action<Microsoft.Data.Sqlite.SqliteCommand> configureCommand,
        CancellationToken ct = default)
    {
        await using var connection = DbFactory.CreateConnection();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        configureCommand(command);
        return await command.ExecuteNonQueryAsync(ct);
    }

    protected async Task<T> ExecuteInTransactionAsync<T>(
        Func<Microsoft.Data.Sqlite.SqliteConnection, Microsoft.Data.Sqlite.SqliteTransaction, Task<T>> operation,
        CancellationToken ct = default)
    {
        await using var connection = DbFactory.CreateConnection();
        await using var transaction = connection.BeginTransaction();
        try
        {
            var result = await operation(connection, transaction);
            await transaction.CommitAsync(ct);
            return result;
        }
        catch
        {
            await transaction.RollbackAsync(ct);
            throw;
        }
    }
}
