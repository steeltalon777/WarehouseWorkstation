namespace WarehouseAIWorkstation.Domain.Storage;

/// <summary>
/// Represents a single storage migration that can be applied.
/// </summary>
public interface IMigration
{
    /// <summary>Target schema version after this migration.</summary>
    int TargetVersion { get; }

    /// <summary>Human-readable name of the migration.</summary>
    string Name { get; }

    /// <summary>
    /// Applies the migration. Must be transactional.
    /// </summary>
    Task ApplyAsync(CancellationToken ct = default);

    /// <summary>
    /// Rolls back the migration. Optional — may throw NotSupportedException.
    /// </summary>
    Task RollbackAsync(CancellationToken ct = default);
}
