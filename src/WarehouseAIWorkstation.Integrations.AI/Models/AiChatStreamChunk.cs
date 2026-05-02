namespace WarehouseAIWorkstation.Integrations.AI.Models;

/// <summary>
/// Represents a single chunk of a streaming AI response.
/// </summary>
public sealed class AiChatStreamChunk
{
    /// <summary>
    /// The index of the choice (usually 0).
    /// </summary>
    public int Index { get; set; }

    /// <summary>
    /// The delta content of the message (partial text).
    /// </summary>
    public string? Delta { get; set; }

    /// <summary>
    /// The finish reason, if the chunk indicates the end of the stream.
    /// </summary>
    public string? FinishReason { get; set; }

    /// <summary>
    /// The provider's message ID (if provided in the chunk).
    /// </summary>
    public string? Id { get; set; }

    /// <summary>
    /// Whether this chunk indicates the end of the stream.
    /// </summary>
    public bool IsFinished => !string.IsNullOrEmpty(FinishReason);
}
