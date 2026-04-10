namespace WarehouseAIWorkstation.Domain.Models;

public sealed record ChatSessionSummary(string SessionId, string Title, DateTimeOffset LastActivityAt);
public sealed record AttachmentInfo(string Id, string FileName, string FileType, long SizeBytes, DateTimeOffset UploadedAt, string ProcessingStatus);
public sealed record RecommendationInfo(string Id, string Title, string Severity, double Confidence, string Reason);
public sealed record ToolLogEntry(DateTimeOffset Timestamp, string SessionId, string ToolName, string ProviderModel, string Endpoint, string Status, int DurationMs, string ShortResult);
