using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Domain.Attachments;
using WarehouseAIWorkstation.Domain.Chat;

namespace WarehouseAIWorkstation.Application.Services;

public sealed class InMemoryChatSessionStore : IChatSessionStore
{
    private readonly List<ChatSession> _sessions = [];
    private readonly List<ChatMessage> _messages = [];
    private readonly List<ChatAttachment> _attachments = [];
    private readonly SemaphoreSlim _sync = new(1, 1);

    public async Task<ChatSession> CreateSessionAsync(ChatSession session, CancellationToken cancellationToken = default)
    {
        await _sync.WaitAsync(cancellationToken);
        try
        {
            _sessions.Add(session);
            return session;
        }
        finally
        {
            _sync.Release();
        }
    }

    public async Task<IReadOnlyList<ChatSession>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await _sync.WaitAsync(cancellationToken);
        try
        {
            return _sessions.OrderByDescending(session => session.LastActivityAt).ToList();
        }
        finally
        {
            _sync.Release();
        }
    }

    public async Task<ChatSession?> GetByIdAsync(Guid sessionId, CancellationToken cancellationToken = default)
    {
        await _sync.WaitAsync(cancellationToken);
        try
        {
            return _sessions.FirstOrDefault(session => session.Id == sessionId);
        }
        finally
        {
            _sync.Release();
        }
    }

    public async Task AddMessageAsync(ChatMessage message, CancellationToken cancellationToken = default)
    {
        await _sync.WaitAsync(cancellationToken);
        try
        {
            _messages.Add(message);
            var session = _sessions.FirstOrDefault(item => item.Id == message.SessionId);
            if (session is not null)
            {
                session.LastActivityAt = message.CreatedAt;
            }
        }
        finally
        {
            _sync.Release();
        }
    }

    public async Task AddAttachmentAsync(ChatAttachment attachment, CancellationToken cancellationToken = default)
    {
        await _sync.WaitAsync(cancellationToken);
        try
        {
            _attachments.Add(attachment);
            var session = _sessions.FirstOrDefault(item => item.Id == attachment.SessionId);
            if (session is not null)
            {
                session.LastActivityAt = attachment.CreatedAt;
            }
        }
        finally
        {
            _sync.Release();
        }
    }

    public async Task RemoveAttachmentAsync(Guid attachmentId, CancellationToken cancellationToken = default)
    {
        await _sync.WaitAsync(cancellationToken);
        try
        {
            _attachments.RemoveAll(attachment => attachment.Id == attachmentId);
        }
        finally
        {
            _sync.Release();
        }
    }

    public async Task<IReadOnlyList<ChatMessage>> GetMessagesAsync(Guid sessionId, CancellationToken cancellationToken = default)
    {
        await _sync.WaitAsync(cancellationToken);
        try
        {
            return _messages.Where(message => message.SessionId == sessionId).OrderBy(message => message.CreatedAt).ToList();
        }
        finally
        {
            _sync.Release();
        }
    }

    public async Task<IReadOnlyList<ChatAttachment>> GetAttachmentsAsync(Guid sessionId, CancellationToken cancellationToken = default)
    {
        await _sync.WaitAsync(cancellationToken);
        try
        {
            return _attachments.Where(attachment => attachment.SessionId == sessionId).OrderByDescending(attachment => attachment.CreatedAt).ToList();
        }
        finally
        {
            _sync.Release();
        }
    }
}
