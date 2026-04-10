using WarehouseAIWorkstation.Domain.Attachments;

namespace WarehouseAIWorkstation.Application.Contracts;

public interface IAttachmentSummaryService
{
    AttachmentSummary BuildSummary(ChatAttachment attachment);

    IReadOnlyList<AttachmentSummary> BuildSummaries(IReadOnlyList<ChatAttachment> attachments);
}
