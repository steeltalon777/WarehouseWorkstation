using Microsoft.Data.Sqlite;
using WarehouseAIWorkstation.Shared.IO;

namespace WarehouseAIWorkstation.Infrastructure.Storage;

/// <summary>
/// Factory for creating SQLite database connections.
/// </summary>
public interface ISqliteDatabaseFactory
{
    SqliteConnection CreateConnection();
    string DatabasePath { get; }
}

/// <summary>
/// Default implementation that creates connections to the main application database.
/// </summary>
public sealed class SqliteDatabaseFactory : ISqliteDatabaseFactory
{
    public string DatabasePath { get; }

    public SqliteDatabaseFactory()
        : this(DefaultDatabasePath)
    {
    }

    public SqliteDatabaseFactory(string databasePath)
    {
        DatabasePath = databasePath;
        EnsureDirectoryExists();
    }

    public SqliteConnection CreateConnection()
    {
        var connectionString = $"Data Source={DatabasePath};Pooling=true;Default Timeout=30;";

        var connection = new SqliteConnection(connectionString);
        connection.Open();

        // Enable WAL mode for better concurrent read performance
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "PRAGMA journal_mode=WAL;";
        cmd.ExecuteNonQuery();

        // Enable foreign keys
        using var cmd2 = connection.CreateCommand();
        cmd2.CommandText = "PRAGMA foreign_keys=ON;";
        cmd2.ExecuteNonQuery();

        return connection;
    }

    private void EnsureDirectoryExists()
    {
        var directory = Path.GetDirectoryName(DatabasePath);
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }
    }

    private static string DefaultDatabasePath =>
        Path.Combine(AppDataPaths.RootDirectory, "warehouse.db");
}
