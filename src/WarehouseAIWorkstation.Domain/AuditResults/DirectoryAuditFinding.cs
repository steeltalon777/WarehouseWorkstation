using WarehouseAIWorkstation.Domain.Audit;

namespace WarehouseAIWorkstation.Domain.AuditResults;

public sealed class DirectoryAuditFinding
{
    public string Id { get; set; } = string.Empty;

    public DirectoryAuditFindingType Type { get; set; }

    public DirectoryAuditSeverity Severity { get; set; }

    public DirectoryAuditConfidence Confidence { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public IReadOnlyList<string> EvidenceLines { get; set; } = Array.Empty<string>();

    public IReadOnlyList<string> RelatedEntityIds { get; set; } = Array.Empty<string>();

    public IReadOnlyList<string> Recommendations { get; set; } = Array.Empty<string>();
}
