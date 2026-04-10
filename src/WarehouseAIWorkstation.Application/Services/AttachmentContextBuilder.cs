using System.Text;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Domain.Attachments;

namespace WarehouseAIWorkstation.Application.Services;

public sealed class AttachmentContextBuilder : IAttachmentContextBuilder
{
    public string BuildContextBlock(IReadOnlyList<AttachmentSummary> attachments)
    {
        if (attachments.Count == 0)
        {
            return "К текущей сессии вложения не приложены.";
        }

        var builder = new StringBuilder();
        builder.AppendLine("К текущей сессии приложены материалы:");
        builder.AppendLine();

        for (var i = 0; i < attachments.Count; i++)
        {
            var item = attachments[i];
            builder.AppendLine($"{i + 1}. {item.FileName}");
            builder.AppendLine($"- тип: {item.FileType}");
            builder.AppendLine($"- маршрут: {item.IntakeMode}");
            builder.AppendLine($"- поддержка: {ToSupportLabel(item.SupportLevel)}");
            builder.AppendLine($"- примечание: {item.SummaryText}");

            foreach (var warning in item.Warnings)
            {
                builder.AppendLine($"- ограничение: {warning}");
            }

            if (i < attachments.Count - 1)
            {
                builder.AppendLine();
            }
        }

        return builder.ToString().TrimEnd();
    }

    private static string ToSupportLabel(AttachmentSupportLevel supportLevel)
    {
        return supportLevel switch
        {
            AttachmentSupportLevel.SupportedTextRoute => "Текстовый маршрут",
            AttachmentSupportLevel.SupportedVisionRoute => "Vision маршрут",
            AttachmentSupportLevel.PartiallySupported => "Частично поддерживается",
            AttachmentSupportLevel.Unsupported => "Пока не поддерживается",
            _ => "Не определено"
        };
    }
}
