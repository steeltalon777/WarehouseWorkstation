namespace WarehouseAIWorkstation.Domain.Attachments;

public sealed class AttachmentSummary
{
    public Guid AttachmentId { get; set; }

    public string FileName { get; set; } = string.Empty;

    public string FileType { get; set; } = string.Empty;

    public AttachmentIntakeMode IntakeMode { get; set; }

    public AttachmentSupportLevel SupportLevel { get; set; }

    public string SummaryText { get; set; } = string.Empty;

    public IReadOnlyList<string> Warnings { get; set; } = Array.Empty<string>();
}
