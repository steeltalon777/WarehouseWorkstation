namespace WarehouseAIWorkstation.Domain.Sync;

/// <summary>
/// Global sync state of the application.
/// </summary>
public enum GlobalSyncState
{
    NotBootstrapped,
    Syncing,
    Ready,
    Partial,
    Error
}

/// <summary>
/// Per-dataset sync state.
/// </summary>
public enum DatasetSyncState
{
    NotSynced,
    Syncing,
    Current,
    Stale,
    Error
}

/// <summary>
/// Metadata for a single sync dataset.
/// </summary>
public sealed class DatasetSyncMetadata
{
    public string DatasetKey { get; set; } = string.Empty;
    public DatasetSyncState State { get; set; } = DatasetSyncState.NotSynced;
    public DateTimeOffset? LastAttemptAt { get; set; }
    public DateTimeOffset? LastSuccessAt { get; set; }
    public DateTimeOffset? LastErrorAt { get; set; }
    public string? LastErrorMessage { get; set; }
    public string? ServerCursor { get; set; }
    public string? ServerWatermark { get; set; }
    public string? ServerLastSyncTime { get; set; }
}

/// <summary>
/// Well-known dataset keys used throughout the application.
/// </summary>
public static class DatasetKeys
{
    public const string Directories = "directories";
    public const string Sites = "sites";
    public const string Balances = "balances";
    public const string OperationsHistory = "operations_history";
    public const string AISessions = "ai_sessions";
    public const string Recommendations = "recommendations";
    public const string Attachments = "attachments";
    public const string RequestDrafts = "request_drafts";
    public const string ToolLog = "tool_log";
    public const string LocalUsers = "local_users";
}
