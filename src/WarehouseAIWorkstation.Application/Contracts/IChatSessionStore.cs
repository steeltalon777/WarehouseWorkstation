using WarehouseAIWorkstation.Domain.Attachments;
using WarehouseAIWorkstation.Domain.Chat;

namespace WarehouseAIWorkstation.Application.Contracts;

public interface IChatSessionStore
{
    Task<ChatSession> CreateSessionAsync(ChatSession session, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ChatSession>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<ChatSession?> GetByIdAsync(Guid sessionId, CancellationToken cancellationToken = default);

    Task AddMessageAsync(ChatMessage message, CancellationToken cancellationToken = default);

    Task AddAttachmentAsync(ChatAttachment attachment, CancellationToken cancellationToken = default);

    Task RemoveAttachmentAsync(Guid attachmentId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ChatMessage>> GetMessagesAsync(Guid sessionId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ChatAttachment>> GetAttachmentsAsync(Guid sessionId, CancellationToken cancellationToken = default);
}
