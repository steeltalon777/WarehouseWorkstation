namespace WarehouseAIWorkstation.Application.Contracts;

/// <summary>
/// Result of a diagnostics export operation.
/// </summary>
public sealed class DiagnosticsExportResult
{
    public string FilePath { get; init; } = string.Empty;
    public DateTime ExportedAt { get; init; }
    public IReadOnlyList<string> IncludedSections { get; init; } = Array.Empty<string>();
    public string? ErrorMessage { get; init; }
    public bool Success => string.IsNullOrEmpty(ErrorMessage);

    public static DiagnosticsExportResult Ok(string filePath, IReadOnlyList<string> sections) =>
        new() { FilePath = filePath, ExportedAt = DateTime.UtcNow, IncludedSections = sections };

    public static DiagnosticsExportResult Fail(string error) =>
        new() { ErrorMessage = error };
}

/// <summary>
/// Service for exporting diagnostics package for root users.
/// </summary>
public interface IDiagnosticsExportService
{
    Task<DiagnosticsExportResult> ExportAsync(string? outputPath = null, CancellationToken ct = default);
}
