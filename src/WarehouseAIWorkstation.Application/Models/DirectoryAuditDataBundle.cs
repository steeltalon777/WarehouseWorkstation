using WarehouseAIWorkstation.Domain.ToolResults;

namespace WarehouseAIWorkstation.Application.Models;

public sealed class DirectoryAuditDataBundle
{
    public NormalizedAuthContextResult? AuthContext { get; set; }

    public IReadOnlyList<NormalizedItemResult> Items { get; set; } = Array.Empty<NormalizedItemResult>();

    public IReadOnlyList<NormalizedCategoryResult> Categories { get; set; } = Array.Empty<NormalizedCategoryResult>();

    public IReadOnlyList<NormalizedUnitResult> Units { get; set; } = Array.Empty<NormalizedUnitResult>();

    public Dictionary<string, object?> RawMetadata { get; set; } = [];
}
