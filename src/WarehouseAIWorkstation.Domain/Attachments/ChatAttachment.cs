namespace WarehouseAIWorkstation.Domain.Attachments;

public sealed class ChatAttachment
{
    public Guid Id { get; set; }

    public Guid SessionId { get; set; }

    public string FileName { get; set; } = string.Empty;

    public string FileExtension { get; set; } = string.Empty;

    public string MimeType { get; set; } = string.Empty;

    public string LocalPath { get; set; } = string.Empty;

    public long FileSizeBytes { get; set; }

    public AttachmentIntakeMode IntakeMode { get; set; }

    public AttachmentProcessingStatus ProcessingStatus { get; set; }

    public DateTime CreatedAt { get; set; }

    public string? ExtractedSummary { get; set; }
}
