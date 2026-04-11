namespace WarehouseAIWorkstation.Domain.Storage;

/// <summary>
/// Contract for diagnosing the state of local storage.
/// </summary>
public interface IStorageDiagnostics
{
    /// <summary>
    /// Determines the current state of the storage.
    /// </summary>
    Task<StorageState> GetStorageStateAsync(CancellationToken ct = default);

    /// <summary>
    /// Gets the current schema version (if any).
    /// </summary>
    Task<SchemaVersion?> GetCurrentSchemaAsync(CancellationToken ct = default);

    /// <summary>
    /// Gets the list of applied migrations.
    /// </summary>
    Task<IReadOnlyList<MigrationInfo>> GetMigrationHistoryAsync(CancellationToken ct = default);
}
