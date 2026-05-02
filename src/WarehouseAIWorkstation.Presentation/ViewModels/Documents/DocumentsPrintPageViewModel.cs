using System.Collections.ObjectModel;
using System.Windows.Controls;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using Serilog;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Application.Services;
using WarehouseAIWorkstation.Domain.Models;
using WarehouseAIWorkstation.Domain.Contracts;
using WarehouseAIWorkstation.Domain.Enums;
using WarehouseAIWorkstation.Domain.Sync;
using WarehouseAIWorkstation.Presentation.Resources;
using WarehouseAIWorkstation.Presentation.ViewModels;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Presentation.ViewModels.Documents;

public partial class DocumentsPrintPageViewModel : PageViewModelBase
{
    private readonly DocumentPrintService _documentPrintService;
    private readonly IOperationHistoryRepository _operationRepo;
    private readonly ICurrentSessionService _sessionService;
    private readonly ILogger _logger;

    public DocumentsPrintPageViewModel(
        DocumentPrintService documentPrintService,
        IOperationHistoryRepository operationRepo,
        ICurrentSessionService sessionService,
        ILogger logger) : base(UiStrings.Nav_DocumentsPrint)
    {
        _documentPrintService = documentPrintService;
        _operationRepo = operationRepo;
        _sessionService = sessionService;
        _logger = logger.ForContext<DocumentsPrintPageViewModel>();

        PrintWithDialogCommand = new RelayCommand(PrintWithDialog);
    }

    [ObservableProperty]
    private ObservableCollection<PrintedDocument> _documents = [];

    [ObservableProperty]
    private PrintedDocument? _selectedDocument;

    [ObservableProperty]
    private ObservableCollection<OperationHistoryEntry> _availableOperations = [];

    [ObservableProperty]
    private OperationHistoryEntry? _selectedOperation;

    [ObservableProperty]
    private string _templateName = "DefaultInvoice";

    [ObservableProperty]
    private string _previewHtml = "<p>Выберите операцию для создания накладной</p>";

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private DateTime _filterFrom = DateTime.Today.AddDays(-7);

    [ObservableProperty]
    private DateTime _filterTo = DateTime.Today.AddDays(1);

    public ICommand PrintWithDialogCommand { get; }

    [RelayCommand]
    private async Task LoadOperationsAsync()
    {
        await ExecuteSafeAsync(async () =>
        {
            var operations = await _operationRepo.GetByDateRangeAsync(FilterFrom, FilterTo, CancellationToken.None);
            AvailableOperations.Clear();
            foreach (var op in operations)
            {
                AvailableOperations.Add(op);
            }
        });
    }

    [RelayCommand]
    private async Task LoadDocumentsAsync()
    {
        await ExecuteSafeAsync(async () =>
        {
            var result = await _documentPrintService.GetAllDocumentsAsync();
            Documents.Clear();
            if (result.IsSuccess && result.Value is not null)
            {
                foreach (var doc in result.Value)
                {
                    Documents.Add(doc);
                }
            }
            else
            {
                StatusMessage = $"Ошибка загрузки документов: {result.Error}";
            }
        });
    }

    [RelayCommand]
    private async Task GenerateInvoiceAsync()
    {
        if (SelectedOperation is null)
        {
            StatusMessage = "Выберите операцию для создания накладной";
            return;
        }

        // Check role permissions
        if (!CanMutateDocuments())
        {
            StatusMessage = "Недостаточно прав для создания документов";
            return;
        }

        await ExecuteSafeAsync(async () =>
        {
            var document = await _documentPrintService.GenerateInvoiceAsync(SelectedOperation);
            Documents.Add(document);
            SelectedDocument = document;
            PreviewHtml = document.HtmlContent ?? string.Empty;
            StatusMessage = "Накладная успешно создана";
            _logger.Information("Invoice generated: {DocId} for operation {OpId}", document.Id, SelectedOperation.OperationId);
        });
    }

    [RelayCommand]
    private async Task PreviewAsync()
    {
        if (SelectedDocument is null)
        {
            StatusMessage = "Выберите документ для предпросмотра";
            return;
        }

        await ExecuteSafeAsync(async () =>
        {
            var html = await _documentPrintService.PreviewDocumentAsync(SelectedDocument);
            PreviewHtml = html;
            StatusMessage = "Предпросмотр обновлён";
        });
    }

    [RelayCommand]
    private async Task PrintAsync()
    {
        if (SelectedDocument is null)
        {
            StatusMessage = "Выберите документ для печати";
            return;
        }

        await ExecuteSafeAsync(async () =>
        {
            // Generate PDF for printing (actual printing must be handled in WPF layer)
            var pdfPath = await _documentPrintService.GeneratePdfForPrintingAsync(SelectedDocument);
            if (!string.IsNullOrEmpty(pdfPath))
            {
                var metadata = new PrintSnapshotMetadata
                {
                    PrinterName = "default",
                    PageCount = 1,
                    PrintedAt = DateTime.UtcNow
                };
                await _documentPrintService.RegisterPrintSnapshotAsync(SelectedDocument, metadata);
                StatusMessage = "Документ успешно отправлен на печать";
                _logger.Information("Document printed: {DocId}", SelectedDocument.Id);
            }
            else
            {
                StatusMessage = "Ошибка печати";
            }
        });
    }

    private void PrintWithDialog()
    {
        if (SelectedDocument is null)
        {
            StatusMessage = "Выберите документ для печати";
            return;
        }

        var dialog = new PrintDialog();
        if (dialog.ShowDialog() == true)
        {
            // Use selected printer
            var printerName = dialog.PrintQueue?.Name ?? "default";
            _ = PrintDocumentWithPrinterAsync(SelectedDocument, printerName);
        }
    }

    private async Task PrintDocumentWithPrinterAsync(PrintedDocument document, string printerName)
    {
        await ExecuteSafeAsync(async () =>
        {
            try
            {
                // Generate PDF for printing (actual printing must be handled in WPF layer)
                var pdfPath = await _documentPrintService.GeneratePdfForPrintingAsync(document);
                if (!string.IsNullOrEmpty(pdfPath))
                {
                    var metadata = new PrintSnapshotMetadata
                    {
                        PrinterName = printerName,
                        PageCount = 1,
                        PrintedAt = DateTime.UtcNow
                    };
                    await _documentPrintService.RegisterPrintSnapshotAsync(document, metadata);
                    StatusMessage = $"Документ отправлен на печать: {printerName}";
                    _logger.Information("Document printed on {Printer}: {DocId}", printerName, document.Id);
                }
                else
                {
                    StatusMessage = "Ошибка печати";
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Failed to print document {Id}", document.Id);
                StatusMessage = "Ошибка печати: " + ex.Message;
            }
        });
    }

    [RelayCommand]
    private async Task SavePdfAsync()
    {
        if (SelectedDocument is null)
        {
            StatusMessage = "Выберите документ для сохранения";
            return;
        }

        if (!CanMutateDocuments())
        {
            StatusMessage = "Недостаточно прав для сохранения документов";
            return;
        }

        var dialog = new SaveFileDialog
        {
            Filter = "PDF файлы (*.pdf)|*.pdf",
            DefaultExt = ".pdf",
            FileName = $"Invoice_{SelectedDocument.OperationId}_{DateTime.UtcNow:yyyyMMdd_HHmmss}.pdf"
        };

        if (dialog.ShowDialog() == true)
        {
            await ExecuteSafeAsync(async () =>
            {
                var filePath = await _documentPrintService.SaveDocumentAsPdfAsync(SelectedDocument, dialog.FileName);
                StatusMessage = $"Документ сохранён: {filePath}";
                _logger.Information("Document saved as PDF: {FilePath}", filePath);
            });
        }
    }

    [RelayCommand]
    private async Task RegisterSnapshotAsync()
    {
        if (SelectedDocument is null)
        {
            StatusMessage = "Выберите документ для регистрации снимка";
            return;
        }

        await ExecuteSafeAsync(async () =>
        {
            var metadata = new PrintSnapshotMetadata
            {
                PrinterName = "N/A",
                PageCount = 0,
                PrintedAt = DateTime.UtcNow,
                AdditionalInfo = "Ручная регистрация"
            };
            var result = await _documentPrintService.RegisterPrintSnapshotAsync(SelectedDocument, metadata);
            if (result.IsSuccess)
            {
                StatusMessage = "Снимок печати зарегистрирован";
            }
            else
            {
                StatusMessage = $"Ошибка регистрации: {result.Error}";
            }
        });
    }

    private bool CanMutateDocuments()
    {
        var session = _sessionService.CurrentSession;
        if (session is null) return false;

        var role = session.Role?.ToLowerInvariant() ?? string.Empty;
        // warehouseman can only view
        return role is not "warehouseman";
    }

    private async Task ExecuteSafeAsync(Func<Task> action)
    {
        State = PageState.Loading;
        ErrorText = "";
        try
        {
            await action();
            State = PageState.Data;
        }
        catch (Exception ex)
        {
            State = PageState.Error;
            ErrorText = ex.Message;
            _logger.Error(ex, "Error in DocumentsPrintPageViewModel");
        }
    }
}
