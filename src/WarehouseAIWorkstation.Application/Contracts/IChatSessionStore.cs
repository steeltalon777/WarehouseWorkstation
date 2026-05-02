using WarehouseAIWorkstation.Domain.Attachments;
using WarehouseAIWorkstation.Domain.Chat;

namespace WarehouseAIWorkstation.Application.Contracts;

public interface IChatSessionStore
{
    Task<ChatSession> CreateSessionAsync(ChatSession session, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ChatSession>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<ChatSession?> GetByIdAsync(Guid sessionId, CancellationToken cancellationToken = default);
    Task<bool> UpdateAsync(ChatSession session, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(Guid sessionId, CancellationToken cancellationToken = default);
    Task AddMessageAsync(ChatMessage message, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ChatMessage>> GetMessagesAsync(Guid sessionId, CancellationToken cancellationToken = default);
    Task AddAttachmentAsync(ChatAttachment attachment, CancellationToken cancellationToken = default);
    Task RemoveAttachmentAsync(Guid attachmentId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ChatAttachment>> GetAttachmentsAsync(Guid sessionId, CancellationToken cancellationToken = default);
    Task<bool> UpdateMessageAsync(ChatMessage message, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns true if the store has any data (i.e., has been initialized from persistent storage).
    /// </summary>
    Task<bool> HasDataAsync(CancellationToken cancellationToken = default);
}
