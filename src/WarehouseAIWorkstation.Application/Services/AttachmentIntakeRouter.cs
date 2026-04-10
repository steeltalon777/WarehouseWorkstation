using Microsoft.Extensions.Logging;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Domain.Attachments;
using WarehouseAIWorkstation.Domain.Settings;

namespace WarehouseAIWorkstation.Application.Services;

public sealed class AttachmentIntakeRouter : IAttachmentIntakeRouter
{
    private readonly ISettingsService _settingsService;
    private readonly ILogger<AttachmentIntakeRouter> _logger;

    public AttachmentIntakeRouter(
        ISettingsService settingsService,
        ILogger<AttachmentIntakeRouter> logger)
    {
        _settingsService = settingsService;
        _logger = logger;
    }

    public AttachmentIntakeMode Classify(string fileName, string? mimeType = null)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        var settings = GetSettings();

        var intakeMode = extension switch
        {
            ".txt" or ".docx" => AttachmentIntakeMode.DirectText,
            ".xlsx" or ".csv" => AttachmentIntakeMode.Spreadsheet,
            ".png" or ".jpg" or ".jpeg" or ".webp" => settings.EnableVisionRouting
                ? AttachmentIntakeMode.ImageVision
                : AttachmentIntakeMode.BinaryUnsupported,
            ".pdf" => ClassifyPdf(settings.PreferredPdfHandlingMode),
            _ => mimeType is not null && mimeType.StartsWith("text/", StringComparison.OrdinalIgnoreCase)
                ? AttachmentIntakeMode.DirectText
                : AttachmentIntakeMode.BinaryUnsupported
        };

        _logger.LogDebug(
            "Attachment classified. FileName={FileName}, Extension={Extension}, MimeType={MimeType}, IntakeMode={IntakeMode}, VisionRoutingEnabled={VisionRoutingEnabled}, PreferredPdfHandlingMode={PreferredPdfHandlingMode}",
            fileName,
            extension,
            mimeType,
            intakeMode,
            settings.EnableVisionRouting,
            settings.PreferredPdfHandlingMode);

        return intakeMode;
    }

    public ChatAttachment BuildAttachment(Guid sessionId, string localPath, string? mimeType = null)
    {
        var fileName = Path.GetFileName(localPath);
        var resolvedMimeType = string.IsNullOrWhiteSpace(mimeType)
            ? ResolveMimeType(fileName)
            : mimeType;
        var intakeMode = Classify(fileName, resolvedMimeType);
        var isSupported = intakeMode != AttachmentIntakeMode.BinaryUnsupported;

        var attachment = new ChatAttachment
        {
            Id = Guid.NewGuid(),
            SessionId = sessionId,
            FileName = fileName,
            FileExtension = Path.GetExtension(fileName).ToLowerInvariant(),
            MimeType = resolvedMimeType ?? string.Empty,
            LocalPath = localPath,
            FileSizeBytes = ResolveFileSize(localPath),
            IntakeMode = intakeMode,
            ProcessingStatus = isSupported ? AttachmentProcessingStatus.Classified : AttachmentProcessingStatus.Unsupported,
            CreatedAt = DateTime.Now,
            ExtractedSummary = null
        };

        _logger.LogInformation(
            "Attachment intake route prepared. SessionId={SessionId}, FileName={FileName}, MimeType={MimeType}, FileSizeBytes={FileSizeBytes}, IntakeMode={IntakeMode}, ProcessingStatus={ProcessingStatus}",
            sessionId,
            attachment.FileName,
            attachment.MimeType,
            attachment.FileSizeBytes,
            attachment.IntakeMode,
            attachment.ProcessingStatus);

        return attachment;
    }

    private AppSettings GetSettings()
    {
        var result = _settingsService.LoadAsync().ConfigureAwait(false).GetAwaiter().GetResult();
        if (result.IsSuccess && result.Value is not null)
        {
            return result.Value;
        }

        _logger.LogWarning(
            "Attachment intake router fell back to default settings. ErrorCode={ErrorCode}, Error={Error}",
            result.ErrorCode,
            result.Error);
        return AppSettings.CreateDefault();
    }

    private static long ResolveFileSize(string localPath)
    {
        return File.Exists(localPath) ? new FileInfo(localPath).Length : 0L;
    }

    private static string? ResolveMimeType(string fileName)
    {
        return Path.GetExtension(fileName).ToLowerInvariant() switch
        {
            ".txt" => "text/plain",
            ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            ".csv" => "text/csv",
            ".pdf" => "application/pdf",
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".webp" => "image/webp",
            _ => null
        };
    }

    private static AttachmentIntakeMode ClassifyPdf(string preferredPdfHandlingMode)
    {
        return preferredPdfHandlingMode switch
        {
            "Text" => AttachmentIntakeMode.PdfText,
            "Vision" => AttachmentIntakeMode.PdfVision,
            _ => AttachmentIntakeMode.PdfText
        };
    }
}
