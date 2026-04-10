using WarehouseAIWorkstation.Domain.Attachments;

namespace WarehouseAIWorkstation.Presentation.ViewModels.Chat;

public sealed class ChatAttachmentViewModel : ViewModelBase
{
    public ChatAttachmentViewModel(ChatAttachment attachment)
    {
        Attachment = attachment;
        Refresh();
    }

    public ChatAttachment Attachment { get; }

    public string FileName { get; private set; } = string.Empty;

    public string FileType { get; private set; } = string.Empty;

    public string FileSizeDisplay { get; private set; } = string.Empty;

    public string IntakeModeDisplay { get; private set; } = string.Empty;

    public string ProcessingStatusDisplay { get; private set; } = string.Empty;

    public string ExtractedSummary { get; private set; } = string.Empty;

    public bool IsSupported { get; private set; }

    public AttachmentSupportLevel SupportLevel { get; private set; }

    public string SupportBadge { get; private set; } = string.Empty;

    public void Refresh()
    {
        FileName = Attachment.FileName;
        FileType = string.IsNullOrWhiteSpace(Attachment.FileExtension)
            ? Attachment.MimeType
            : Attachment.FileExtension.TrimStart('.');
        FileSizeDisplay = FormatSize(Attachment.FileSizeBytes);
        IntakeModeDisplay = ToIntakeModeDisplay(Attachment.IntakeMode);
        ProcessingStatusDisplay = ToProcessingStatusDisplay(Attachment.ProcessingStatus);
        ExtractedSummary = string.IsNullOrWhiteSpace(Attachment.ExtractedSummary) ? "-" : Attachment.ExtractedSummary;
        SupportLevel = ResolveSupportLevel(Attachment.IntakeMode);
        IsSupported = SupportLevel != AttachmentSupportLevel.Unsupported &&
                      Attachment.ProcessingStatus != AttachmentProcessingStatus.Unsupported;
        SupportBadge = ToSupportBadge(SupportLevel);

        OnPropertyChanged(string.Empty);
    }

    private static AttachmentSupportLevel ResolveSupportLevel(AttachmentIntakeMode intakeMode)
    {
        return intakeMode switch
        {
            AttachmentIntakeMode.DirectText => AttachmentSupportLevel.SupportedTextRoute,
            AttachmentIntakeMode.PdfText => AttachmentSupportLevel.SupportedTextRoute,
            AttachmentIntakeMode.ImageVision => AttachmentSupportLevel.SupportedVisionRoute,
            AttachmentIntakeMode.Spreadsheet => AttachmentSupportLevel.PartiallySupported,
            AttachmentIntakeMode.PdfVision => AttachmentSupportLevel.PartiallySupported,
            _ => AttachmentSupportLevel.Unsupported
        };
    }

    private static string ToSupportBadge(AttachmentSupportLevel supportLevel)
    {
        return supportLevel switch
        {
            AttachmentSupportLevel.SupportedTextRoute => "Текстовый маршрут",
            AttachmentSupportLevel.SupportedVisionRoute => "Vision маршрут",
            AttachmentSupportLevel.PartiallySupported => "Частично поддерживается",
            _ => "Пока не поддерживается"
        };
    }

    private static string ToIntakeModeDisplay(AttachmentIntakeMode intakeMode)
    {
        return intakeMode switch
        {
            AttachmentIntakeMode.Unknown => "Не определен",
            AttachmentIntakeMode.DirectText => "Прямой текст",
            AttachmentIntakeMode.Spreadsheet => "Табличный маршрут",
            AttachmentIntakeMode.PdfText => "PDF через текст",
            AttachmentIntakeMode.PdfVision => "PDF через vision",
            AttachmentIntakeMode.ImageVision => "Изображение через vision",
            AttachmentIntakeMode.BinaryUnsupported => "Не поддерживается",
            _ => intakeMode.ToString()
        };
    }

    private static string ToProcessingStatusDisplay(AttachmentProcessingStatus processingStatus)
    {
        return processingStatus switch
        {
            AttachmentProcessingStatus.Pending => "В очереди",
            AttachmentProcessingStatus.Classified => "Классифицировано",
            AttachmentProcessingStatus.ReadyForProcessing => "Готово к обработке",
            AttachmentProcessingStatus.Unsupported => "Не поддерживается",
            AttachmentProcessingStatus.Failed => "Ошибка обработки",
            _ => processingStatus.ToString()
        };
    }

    private static string FormatSize(long size)
    {
        if (size >= 1024 * 1024)
        {
            return $"{size / 1024d / 1024d:0.0} MB";
        }

        if (size >= 1024)
        {
            return $"{size / 1024d:0.0} KB";
        }

        return $"{size} B";
    }
}
