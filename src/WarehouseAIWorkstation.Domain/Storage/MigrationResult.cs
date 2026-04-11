namespace WarehouseAIWorkstation.Domain.Storage;

/// <summary>
/// Result of a migration run.
/// </summary>
public sealed class MigrationResult
{
    public bool Success { get; init; }
    public int AppliedVersion { get; init; }
    public IReadOnlyList<string> AppliedMigrations { get; init; } = Array.Empty<string>();
    public string? ErrorMessage { get; init; }

    public static MigrationResult Ok(int version, IReadOnlyList<string> migrations) =>
        new() { Success = true, AppliedVersion = version, AppliedMigrations = migrations };

    public static MigrationResult Fail(string error) =>
        new() { Success = false, ErrorMessage = error };
}
