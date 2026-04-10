using WarehouseAIWorkstation.Domain.Attachments;

namespace WarehouseAIWorkstation.Application.Contracts;

public interface IAttachmentIntakeRouter
{
    AttachmentIntakeMode Classify(string fileName, string? mimeType = null);

    ChatAttachment BuildAttachment(Guid sessionId, string localPath, string? mimeType = null);
}
