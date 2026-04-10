using WarehouseAIWorkstation.Domain.Attachments;

namespace WarehouseAIWorkstation.Application.Contracts;

public interface IAttachmentContextBuilder
{
    string BuildContextBlock(IReadOnlyList<AttachmentSummary> attachments);
}
