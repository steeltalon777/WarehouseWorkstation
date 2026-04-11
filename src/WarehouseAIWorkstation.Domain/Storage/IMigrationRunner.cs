namespace WarehouseAIWorkstation.Domain.Storage;

/// <summary>
/// Runs migrations to bring storage to the target schema version.
/// </summary>
public interface IMigrationRunner
{
    /// <summary>
    /// The target schema version the client expects.
    /// </summary>
    int TargetVersion { get; }

    /// <summary>
    /// Runs all pending migrations up to TargetVersion.
    /// Returns the result of the migration operation.
    /// </summary>
    Task<MigrationResult> RunMigrationsAsync(CancellationToken ct = default);
}
