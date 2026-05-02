namespace WarehouseAIWorkstation.Application.Models;

/// <summary>
/// Represents a chunk of a streaming conversation response.
/// </summary>
public sealed class ConversationStreamChunk
{
    /// <summary>
    /// The partial text content of this chunk.
    /// </summary>
    public string? Delta { get; set; }

    /// <summary>
    /// Whether this chunk indicates the end of the stream.
    /// </summary>
    public bool IsFinished { get; set; }

    /// <summary>
    /// The finish reason, if the stream has ended.
    /// </summary>
    public string? FinishReason { get; set; }

    /// <summary>
    /// The provider's message ID (if available).
    /// </summary>
    public string? ProviderMessageId { get; set; }

    /// <summary>
    /// Estimated token usage for this chunk (cumulative).
    /// </summary>
    public int? EstimatedTokens { get; set; }
}
