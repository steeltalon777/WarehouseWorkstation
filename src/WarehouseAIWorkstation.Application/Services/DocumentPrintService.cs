using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using WarehouseAIWorkstation.Domain.Contracts;
using WarehouseAIWorkstation.Domain.Models;
using WarehouseAIWorkstation.Domain.Sync;
using WarehouseAIWorkstation.Shared.Results;
using Microsoft.Extensions.Logging;

namespace WarehouseAIWorkstation.Application.Services;


public sealed class DocumentPrintService
{
    private readonly IPrintedDocumentRepository _documentRepository;
    private readonly IPrintSnapshotRepository _snapshotRepository;
    private readonly IOperationHistoryRepository _operationHistoryRepository;
    private readonly ILogger<DocumentPrintService> _logger;

    static DocumentPrintService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public DocumentPrintService(
        IPrintedDocumentRepository documentRepository,
        IPrintSnapshotRepository snapshotRepository,
        IOperationHistoryRepository operationHistoryRepository,
        ILogger<DocumentPrintService> logger)
    {
        _documentRepository = documentRepository;
        _snapshotRepository = snapshotRepository;
        _operationHistoryRepository = operationHistoryRepository;
        _logger = logger;
    }

    public async Task<PrintedDocument> GenerateInvoiceAsync(OperationHistoryEntry operation, CancellationToken ct = default)
    {
        var document = new PrintedDocument
        {
            Id = Guid.NewGuid().ToString("N"),
            OperationId = operation.OperationId,
            DocumentType = "invoice",
            TemplateName = "DefaultInvoice",
            GeneratedAt = DateTime.UtcNow,
            HtmlContent = GenerateInvoiceHtml(operation)
        };

        // Persist to DB
        var result = await _documentRepository.UpsertAsync(document, ct);
        if (!result.IsSuccess)
        {
            _logger.LogWarning("Failed to persist document {Id}: {Error}", document.Id, result.Error);
        }

        return document;
    }

    public Task<string> PreviewDocumentAsync(PrintedDocument document, CancellationToken ct = default)
    {
        // Return HTML content for preview
        return Task.FromResult(document.HtmlContent ?? "<p>Нет данных для отображения</p>");
    }

    public async Task<string> GeneratePdfForPrintingAsync(PrintedDocument document, CancellationToken ct = default)
    {
        try
        {
            // Generate PDF first
            var documentsDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "WarehouseAIWorkstation", "Documents",
                DateTime.UtcNow.Year.ToString(),
                DateTime.UtcNow.Month.ToString("D2"));
            Directory.CreateDirectory(documentsDir);

            var pdfPath = Path.Combine(documentsDir, $"Invoice_{document.OperationId}_{DateTime.UtcNow:yyyyMMdd_HHmmss}.pdf");
            await GeneratePdfAsync(document, pdfPath, ct);
            
            document.FilePath = pdfPath;

            // Update DB
            await _documentRepository.UpsertAsync(document, ct);
            return pdfPath;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to generate PDF for document {Id}", document.Id);
            throw;
        }
    }

    public async Task<bool> PrintDocumentAsync(PrintedDocument document, string printerName, CancellationToken ct = default)
    {
        // Legacy method - kept for compatibility
        try
        {
            var pdfPath = await GeneratePdfForPrintingAsync(document, ct);
            _logger.LogWarning("PrintDocumentAsync is deprecated. PDF generated at {Path}, but printing must be handled in WPF layer", pdfPath);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public async Task<string> SaveDocumentAsPdfAsync(PrintedDocument document, string filePath, CancellationToken ct = default)
    {
        try
        {
            await GeneratePdfAsync(document, filePath, ct);
            document.FilePath = filePath;

            // Update DB
            var result = await _documentRepository.UpsertAsync(document, ct);
            if (!result.IsSuccess)
            {
                _logger.LogWarning("Failed to update document path {Id}: {Error}", document.Id, result.Error);
            }

            return filePath;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save document as PDF {Id}", document.Id);
            throw;
        }
    }

    public async Task<Result<bool>> RegisterPrintSnapshotAsync(PrintedDocument document, PrintSnapshotMetadata metadata, CancellationToken ct = default)
    {
        try
        {
            var result = await _snapshotRepository.InsertAsync(metadata, document.Id, ct);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to register print snapshot for document {Id}", document.Id);
            return Result<bool>.Failure($"Ошибка регистрации снимка: {ex.Message}");
        }
    }

    public async Task<Result<IReadOnlyList<PrintedDocument>>> GetAllDocumentsAsync(CancellationToken ct = default)
    {
        return await _documentRepository.GetAllAsync(ct);
    }

    public async Task<Result<IReadOnlyList<PrintSnapshotMetadata>>> GetSnapshotsAsync(string documentId, CancellationToken ct = default)
    {
        return await _snapshotRepository.GetByDocumentIdAsync(documentId, ct);
    }

    private async Task GeneratePdfAsync(PrintedDocument document, string filePath, CancellationToken ct = default)
    {
        // Ensure directory exists
        var dir = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        var operation = await ParseOperationFromDocumentAsync(document, ct);

        await Task.Run(() =>
        {
            var pdfBytes = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(40);
                    page.DefaultTextStyle(x => x.FontSize(12).FontFamily("Arial"));

                    page.Header()
                        .Text("НАКЛАДНАЯ")
                        .FontSize(24).Bold().FontColor(Colors.Blue.Darken2);

                    page.Content()
                        .PaddingVertical(20)
                        .Column(column =>
                        {
                            column.Spacing(10);

                            column.Item().Table(table =>
                            {
                                table.ColumnsDefinition(columns =>
                                {
                                    columns.RelativeColumn(1);
                                    columns.RelativeColumn(2);
                                });

                                table.Cell().Element(CellStyle).Text("Операция:").Bold();
                                table.Cell().Element(CellStyle).Text(operation.OperationId);

                                table.Cell().Element(CellStyle).Text("Тип:").Bold();
                                table.Cell().Element(CellStyle).Text(operation.OperationType);

                                table.Cell().Element(CellStyle).Text("Описание:").Bold();
                                table.Cell().Element(CellStyle).Text(operation.Description ?? "—");

                                table.Cell().Element(CellStyle).Text("Дата:").Bold();
                                table.Cell().Element(CellStyle).Text(operation.ExecutedAt.ToString("dd.MM.yyyy HH:mm"));

                                table.Cell().Element(CellStyle).Text("Исполнитель:").Bold();
                                table.Cell().Element(CellStyle).Text(operation.ExecutedBy ?? "—");

                                static IContainer CellStyle(IContainer container) =>
                                    container.Border(1).BorderColor(Colors.Grey.Lighten2).Padding(5);
                            });

                            column.Item().PaddingTop(20).LineHorizontal(1).LineColor(Colors.Grey.Lighten1);

                            column.Item().Text("Подпись: _________________").FontSize(10).FontColor(Colors.Grey.Medium);
                        });

                    page.Footer()
                        .AlignCenter()
                        .Text(x =>
                        {
                            x.Span("WarehouseAIWorkstation — ").FontSize(8).FontColor(Colors.Grey.Medium);
                            x.Span($"Сгенерировано: {DateTime.UtcNow:dd.MM.yyyy HH:mm}").FontSize(8).FontColor(Colors.Grey.Medium);
                        });
                });
            }).GeneratePdf();

            File.WriteAllBytes(filePath, pdfBytes);
        }, ct);
    }

    private async Task<OperationHistoryEntry> ParseOperationFromDocumentAsync(PrintedDocument document, CancellationToken ct = default)
    {
        if (!string.IsNullOrEmpty(document.OperationId))
        {
            var entry = await _operationHistoryRepository.GetByOperationIdAsync(document.OperationId, ct);
            if (entry is not null)
            {
                return entry;
            }
        }

        _logger.LogWarning("Operation {OperationId} not found in history, creating placeholder", document.OperationId);
        return new OperationHistoryEntry
        {
            OperationId = document.OperationId,
            OperationType = document.DocumentType,
            Description = document.Metadata,
            ExecutedAt = document.GeneratedAt,
            ExecutedBy = "system"
        };
    }

    private static string GenerateInvoiceHtml(OperationHistoryEntry operation)
    {
        return $"""
            <!DOCTYPE html>
            <html>
            <head><meta charset="utf-8"><title>Накладная {operation.OperationId}</title></head>
            <body style="font-family: Arial, sans-serif; padding: 20px;">
                <h1>Накладная</h1>
                <p><strong>Операция:</strong> {operation.OperationId}</p>
                <p><strong>Тип:</strong> {operation.OperationType}</p>
                <p><strong>Описание:</strong> {operation.Description ?? "—"}</p>
                <p><strong>Дата:</strong> {operation.ExecutedAt:dd.MM.yyyy HH:mm}</p>
                <p><strong>Исполнитель:</strong> {operation.ExecutedBy ?? "—"}</p>
            </body>
            </html>
            """;
    }
}
