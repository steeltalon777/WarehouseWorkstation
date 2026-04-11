namespace WarehouseAIWorkstation.Domain.Storage;

/// <summary>
/// Represents the current state of the local storage.
/// </summary>
public enum StorageState
{
    /// <summary>Storage has not been initialized (no schema).</summary>
    NotInitialized,
    /// <summary>Storage is initialized and schema version matches expected.</summary>
    Ready,
    /// <summary>Storage exists but schema version is outdated, migration required.</summary>
    MigrationRequired,
    /// <summary>A previous migration attempt failed.</summary>
    MigrationFailed,
    /// <summary>Storage schema version is newer than client supports (incompatible).</summary>
    Incompatible
}
