using System.Collections.Generic;
using WarehouseAIWorkstation.Domain.Directory;

namespace WarehouseAIWorkstation.Integrations.Sync.Models;

public sealed class BatchItemCreateRequest
{
    public IReadOnlyList<CatalogItemUpsertRequest> Items { get; set; } = new List<CatalogItemUpsertRequest>();
}

public sealed class BatchItemUpdateRequest
{
    public IReadOnlyList<BatchItemUpdateEntry> Entries { get; set; } = new List<BatchItemUpdateEntry>();
}

public sealed class BatchItemUpdateEntry
{
    public string Id { get; set; } = string.Empty;
    public CatalogItemUpsertRequest Data { get; set; } = new();
}

public sealed class BatchItemDeactivateRequest
{
    public IReadOnlyList<string> Ids { get; set; } = new List<string>();
}

public sealed class BatchItemDeleteInactiveRequest
{
    public IReadOnlyList<string> Ids { get; set; } = new List<string>();
}

public sealed class BatchPreviewRequest
{
    public string Operation { get; set; } = string.Empty; // "create", "update", "deactivate", "delete_inactive"
    public IReadOnlyList<CatalogItemUpsertRequest>? CreateItems { get; set; }
    public IReadOnlyList<BatchItemUpdateEntry>? UpdateEntries { get; set; }
    public IReadOnlyList<string>? DeactivateIds { get; set; }
    public IReadOnlyList<string>? DeleteIds { get; set; }
}

public sealed class BatchPreviewResult
{
    public bool Valid { get; set; }
    public IReadOnlyList<BatchPreviewRow> PreviewRows { get; set; } = new List<BatchPreviewRow>();
    public IReadOnlyList<string> Warnings { get; set; } = new List<string>();
    public IReadOnlyList<string> ValidationIssues { get; set; } = new List<string>();
    public int EstimatedAffected { get; set; }
}

public sealed class BatchOperationResult
{
    public int SuccessCount { get; set; }
    public int FailedCount { get; set; }
    public IReadOnlyList<BatchOperationError> Errors { get; set; } = new List<BatchOperationError>();
}

public sealed class BatchOperationError
{
    public string Id { get; set; } = string.Empty;
    public string Error { get; set; } = string.Empty;
    public string? ErrorCode { get; set; }
}

public sealed class SyncDeltaRequest
{
    public string Since { get; set; } = string.Empty; // ISO 8601
    public string Dataset { get; set; } = string.Empty; // "items", "categories", "units"
}

public sealed class SyncDeltaResponse
{
    public IReadOnlyList<CatalogItemResponse> NewItems { get; set; } = new List<CatalogItemResponse>();
    public IReadOnlyList<CatalogItemResponse> UpdatedItems { get; set; } = new List<CatalogItemResponse>();
    public IReadOnlyList<SyncDeletedRecord> DeletedItems { get; set; } = new List<SyncDeletedRecord>();
    public string Watermark { get; set; } = string.Empty;
}

public sealed class SyncDeletedRecord
{
    public string Id { get; set; } = string.Empty;
    public string DeletedAt { get; set; } = string.Empty;
}