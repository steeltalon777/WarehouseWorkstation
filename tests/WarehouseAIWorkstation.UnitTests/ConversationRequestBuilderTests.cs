using Microsoft.Extensions.Logging.Abstractions;
using WarehouseAIWorkstation.Application.Services;
using WarehouseAIWorkstation.Domain.AI;
using WarehouseAIWorkstation.Domain.Attachments;
using WarehouseAIWorkstation.Domain.Chat;
using WarehouseAIWorkstation.Domain.Time;
using Xunit;

namespace WarehouseAIWorkstation.UnitTests;

public sealed class ConversationRequestBuilderTests
{
    [Fact]
    public async Task BuildAsync_IncludesAttachmentContextBlock_FromSummaries()
    {
        var store = new InMemoryChatSessionStore();
        var session = await store.CreateSessionAsync(
            new ChatSession
            {
                Id = Guid.NewGuid(),
                Title = "Session",
                CreatedAt = DateTime.UtcNow,
                LastActivityAt = DateTime.UtcNow,
                Mode = ChatMode.DocumentCheck,
                ResponseStyle = ChatResponseStyle.Standard,
                ContextWindowTokens = 128000
            });

        await store.AddMessageAsync(
            new ChatMessage
            {
                Id = Guid.NewGuid(),
                SessionId = session.Id,
                Role = ChatMessageRole.User,
                Text = "Check document",
                CreatedAt = DateTime.UtcNow
            });

        await store.AddAttachmentAsync(
            new ChatAttachment
            {
                Id = Guid.NewGuid(),
                SessionId = session.Id,
                FileName = "invoice_april.pdf",
                FileExtension = ".pdf",
                MimeType = "application/pdf",
                LocalPath = "invoice_april.pdf",
                FileSizeBytes = 1024,
                IntakeMode = AttachmentIntakeMode.PdfText,
                ProcessingStatus = AttachmentProcessingStatus.Classified,
                CreatedAt = DateTime.UtcNow
            });

        var builder = new ConversationRequestBuilder(
            store,
            new PromptContextBuilder(),
            new AttachmentSummaryService(),
            new AttachmentContextBuilder(),
            NullLogger<ConversationRequestBuilder>.Instance);

        var result = await builder.BuildAsync(
            session,
            "Что не хватает в документе?",
            ChatMode.DocumentCheck,
            ChatResponseStyle.Standard,
            new ModelProfile
            {
                ProfileName = "API DeepSeek Chat",
                ProviderType = "OpenAI-Compatible",
                ModelName = "deepseek-chat",
                MaxContextTokens = 128000
            },
            new TimeContext
            {
                FormattedTimestamp = "2026-04-10 12:00",
                PromptBlock = "Current time context"
            },
            new TokenEstimate
            {
                EstimatedUsedTokens = 200,
                ContextWindowTokens = 128000,
                LoadPercent = 1
            });

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Contains("invoice_april.pdf", result.Value!.AttachmentContextBlock);
        Assert.Contains("PDF", result.Value.AttachmentContextBlock, StringComparison.OrdinalIgnoreCase);
    }
}
