using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Domain.Attachments;

namespace WarehouseAIWorkstation.Application.Services;

public sealed class AttachmentSummaryService : IAttachmentSummaryService
{
    public AttachmentSummary BuildSummary(ChatAttachment attachment)
    {
        var fileType = !string.IsNullOrWhiteSpace(attachment.FileExtension)
            ? attachment.FileExtension.TrimStart('.').ToLowerInvariant()
            : attachment.MimeType;

        var supportLevel = attachment.IntakeMode switch
        {
            AttachmentIntakeMode.DirectText => AttachmentSupportLevel.SupportedTextRoute,
            AttachmentIntakeMode.PdfText => AttachmentSupportLevel.SupportedTextRoute,
            AttachmentIntakeMode.Spreadsheet => AttachmentSupportLevel.PartiallySupported,
            AttachmentIntakeMode.PdfVision => AttachmentSupportLevel.PartiallySupported,
            AttachmentIntakeMode.ImageVision => AttachmentSupportLevel.SupportedVisionRoute,
            _ => AttachmentSupportLevel.Unsupported
        };

        var summaryText = attachment.IntakeMode switch
        {
            AttachmentIntakeMode.DirectText => "Документ текстового формата приложен. Полный структурный разбор пока не выполнен.",
            AttachmentIntakeMode.PdfText => "Документ формата PDF приложен. Полный разбор содержимого пока не выполнен.",
            AttachmentIntakeMode.PdfVision => "Документ формата PDF приложен. Для полного анализа потребуется vision pipeline на следующем этапе.",
            AttachmentIntakeMode.ImageVision => "Изображение приложено. Vision-анализ будет доступен на следующем этапе.",
            AttachmentIntakeMode.Spreadsheet => "Табличный файл приложен. Структурный разбор пока не выполнен.",
            _ => "Файл приложен. Тип пока не поддерживается на текущем этапе."
        };

        var warnings = BuildWarnings(attachment, supportLevel);
        return new AttachmentSummary
        {
            AttachmentId = attachment.Id,
            FileName = attachment.FileName,
            FileType = fileType,
            IntakeMode = attachment.IntakeMode,
            SupportLevel = supportLevel,
            SummaryText = summaryText,
            Warnings = warnings
        };
    }

    public IReadOnlyList<AttachmentSummary> BuildSummaries(IReadOnlyList<ChatAttachment> attachments)
    {
        return attachments.Select(BuildSummary).ToArray();
    }

    private static IReadOnlyList<string> BuildWarnings(ChatAttachment attachment, AttachmentSupportLevel supportLevel)
    {
        var warnings = new List<string>();

        if (supportLevel is AttachmentSupportLevel.PartiallySupported or AttachmentSupportLevel.Unsupported)
        {
            warnings.Add("Полный анализ файла на этом этапе недоступен.");
        }

        if (attachment.ProcessingStatus is AttachmentProcessingStatus.Pending or AttachmentProcessingStatus.Failed)
        {
            warnings.Add($"Текущий статус обработки: {attachment.ProcessingStatus}.");
        }

        return warnings;
    }
}
