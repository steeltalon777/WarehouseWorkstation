namespace WarehouseAIWorkstation.Domain.Models;

/// <summary>
/// Represents a generated document (invoice, act, report).
/// </summary>
public sealed class PrintedDocument
{
    public string Id { get; set; } = string.Empty;
    public string OperationId { get; set; } = string.Empty;
    public string DocumentType { get; set; } = string.Empty; // 'invoice', 'act', 'report'
    public string? TemplateName { get; set; }
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
    public string? FilePath { get; set; }
    public string? Metadata { get; set; }
    public string? HtmlContent { get; set; } // For preview
}