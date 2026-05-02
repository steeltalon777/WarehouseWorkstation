using Moq;
using Serilog;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Application.Services;
using WarehouseAIWorkstation.Domain.Contracts;
using WarehouseAIWorkstation.Domain.Enums;
using WarehouseAIWorkstation.Domain.Models;
using WarehouseAIWorkstation.Domain.Sync;
using WarehouseAIWorkstation.Domain.Users;
using WarehouseAIWorkstation.Presentation.Resources;
using WarehouseAIWorkstation.Presentation.ViewModels.Documents;
using WarehouseAIWorkstation.Shared.Results;
using Xunit;

namespace WarehouseAIWorkstation.UnitTests.ViewModels;

public sealed class DocumentsPrintPageViewModelTests
{
    private readonly Mock<IPrintedDocumentRepository> _mockDocRepo;
    private readonly Mock<IPrintSnapshotRepository> _mockSnapshotRepo;
    private readonly Mock<IOperationHistoryRepository> _mockOpRepo;
    private readonly Mock<ICurrentSessionService> _mockSession;
    private readonly DocumentPrintService _printService;
    private readonly DocumentsPrintPageViewModel _vm;

    public DocumentsPrintPageViewModelTests()
    {
        _mockDocRepo = new Mock<IPrintedDocumentRepository>();
        _mockSnapshotRepo = new Mock<IPrintSnapshotRepository>();
        _mockOpRepo = new Mock<IOperationHistoryRepository>();
        _mockSession = new Mock<ICurrentSessionService>();

        _mockSession.Setup(s => s.CurrentSession).Returns(new LocalSession
        {
            Username = "test_user",
            Role = "chief_storekeeper"
        });

        _mockDocRepo.Setup(r => r.UpsertAsync(It.IsAny<PrintedDocument>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<bool>.Success(true));
        _mockDocRepo.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<IReadOnlyList<PrintedDocument>>.Success(new List<PrintedDocument>()));
        _mockSnapshotRepo.Setup(r => r.InsertAsync(It.IsAny<PrintSnapshotMetadata>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<bool>.Success(true));

        var logger = new LoggerConfiguration().MinimumLevel.Fatal().CreateLogger();
        _printService = new DocumentPrintService(
            _mockDocRepo.Object,
            _mockSnapshotRepo.Object,
            _mockOpRepo.Object,
            Microsoft.Extensions.Logging.Abstractions.NullLogger<DocumentPrintService>.Instance);

        _vm = new DocumentsPrintPageViewModel(_printService, _mockOpRepo.Object, _mockSession.Object, logger);
    }

    [Fact]
    public void Constructor_SetsCorrectTitle()
    {
        Assert.Equal(UiStrings.Nav_DocumentsPrint, _vm.Title);
    }

    [Fact]
    public void Constructor_DefaultStateIsData()
    {
        Assert.Equal(PageState.Data, _vm.State);
        Assert.Empty(_vm.ErrorText);
        Assert.Empty(_vm.Documents);
        Assert.Empty(_vm.AvailableOperations);
    }

    [Fact]
    public async Task LoadOperationsCommand_LoadsOperations()
    {
        var operations = new List<OperationHistoryEntry>
        {
            new() { Id = 1, OperationId = "op1", OperationType = "move", ExecutedAt = DateTime.UtcNow }
        };
        _mockOpRepo.Setup(r => r.GetByDateRangeAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(operations);

        await _vm.LoadOperationsCommand.ExecuteAsync(null);

        Assert.Single(_vm.AvailableOperations);
        Assert.Equal("op1", _vm.AvailableOperations[0].OperationId);
        Assert.Equal(PageState.Data, _vm.State);
    }

    [Fact]
    public async Task LoadDocumentsCommand_LoadsDocuments()
    {
        var documents = new List<PrintedDocument>
        {
            new() { Id = "doc1", OperationId = "op1", DocumentType = "invoice", HtmlContent = "<h1>Test</h1>" }
        };
        _mockDocRepo.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<IReadOnlyList<PrintedDocument>>.Success(documents));

        await _vm.LoadDocumentsCommand.ExecuteAsync(null);

        Assert.Single(_vm.Documents);
        Assert.Equal("doc1", _vm.Documents[0].Id);
        Assert.Equal(PageState.Data, _vm.State);
    }

    [Fact]
    public async Task GenerateInvoiceCommand_NoSelection_ShowsMessage()
    {
        await _vm.GenerateInvoiceCommand.ExecuteAsync(null);

        Assert.Equal("Выберите операцию для создания накладной", _vm.StatusMessage);
    }

    [Fact]
    public async Task GenerateInvoiceCommand_CreatesDocument()
    {
        var operation = new OperationHistoryEntry
        {
            OperationId = "op1",
            OperationType = "move",
            Description = "Move 1",
            ExecutedBy = "user1",
            ExecutedAt = DateTime.UtcNow
        };
        _vm.AvailableOperations.Add(operation);
        _vm.SelectedOperation = operation;

        await _vm.GenerateInvoiceCommand.ExecuteAsync(null);

        Assert.Single(_vm.Documents);
        Assert.Equal("invoice", _vm.Documents[0].DocumentType);
        Assert.Equal("op1", _vm.Documents[0].OperationId);
        Assert.Contains("Накладная", _vm.PreviewHtml);
        Assert.Equal("Накладная успешно создана", _vm.StatusMessage);
        Assert.Equal(PageState.Data, _vm.State);
    }

    [Fact]
    public async Task PreviewCommand_NoSelection_ShowsMessage()
    {
        await _vm.PreviewCommand.ExecuteAsync(null);

        Assert.Equal("Выберите документ для предпросмотра", _vm.StatusMessage);
    }

    [Fact]
    public async Task PreviewCommand_LoadsHtml()
    {
        var document = new PrintedDocument
        {
            Id = "doc1",
            OperationId = "op1",
            HtmlContent = "<h1>Preview Test</h1>"
        };
        _vm.Documents.Add(document);
        _vm.SelectedDocument = document;

        await _vm.PreviewCommand.ExecuteAsync(null);

        Assert.Equal("<h1>Preview Test</h1>", _vm.PreviewHtml);
        Assert.Equal("Предпросмотр обновлён", _vm.StatusMessage);
    }

    [Fact]
    public async Task RegisterSnapshotCommand_NoSelection_ShowsMessage()
    {
        await _vm.RegisterSnapshotCommand.ExecuteAsync(null);

        Assert.Equal("Выберите документ для регистрации снимка", _vm.StatusMessage);
    }

    [Fact]
    public async Task RegisterSnapshotCommand_RegistersSnapshot()
    {
        var document = new PrintedDocument { Id = "doc1", OperationId = "op1" };
        _vm.Documents.Add(document);
        _vm.SelectedDocument = document;

        await _vm.RegisterSnapshotCommand.ExecuteAsync(null);

        Assert.Equal("Снимок печати зарегистрирован", _vm.StatusMessage);
        _mockSnapshotRepo.Verify(r => r.InsertAsync(It.IsAny<PrintSnapshotMetadata>(), "doc1", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task LoadDocumentsCommand_Error_ShowsMessage()
    {
        _mockDocRepo.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<IReadOnlyList<PrintedDocument>>.Failure("Repo error"));

        await _vm.LoadDocumentsCommand.ExecuteAsync(null);

        Assert.Contains("Repo error", _vm.StatusMessage);
    }

    [Fact]
    public async Task ErrorDuringLoad_SetsErrorState()
    {
        _mockOpRepo.Setup(r => r.GetByDateRangeAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("DB error"));

        await _vm.LoadOperationsCommand.ExecuteAsync(null);

        Assert.Equal(PageState.Error, _vm.State);
        Assert.Contains("DB error", _vm.ErrorText);
    }

    [Fact]
    public async Task Warehouseman_CannotMutateDocuments()
    {
        _mockSession.Setup(s => s.CurrentSession).Returns(new LocalSession
        {
            Username = "warehouse_user",
            Role = "warehouseman"
        });
        var operation = new OperationHistoryEntry { OperationId = "op1", OperationType = "move", ExecutedAt = DateTime.UtcNow };
        _vm.AvailableOperations.Add(operation);
        _vm.SelectedOperation = operation;

        await _vm.GenerateInvoiceCommand.ExecuteAsync(null);

        Assert.Equal("Недостаточно прав для создания документов", _vm.StatusMessage);
    }

    [Fact]
    public async Task NoSession_CannotMutateDocuments()
    {
        _mockSession.Setup(s => s.CurrentSession).Returns(null as LocalSession);
        var operation = new OperationHistoryEntry { OperationId = "op1", OperationType = "move", ExecutedAt = DateTime.UtcNow };
        _vm.AvailableOperations.Add(operation);
        _vm.SelectedOperation = operation;

        await _vm.GenerateInvoiceCommand.ExecuteAsync(null);

        Assert.Equal("Недостаточно прав для создания документов", _vm.StatusMessage);
    }

    [Fact]
    public async Task PrintAsync_NoSelection_ShowsMessage()
    {
        await _vm.PrintCommand.ExecuteAsync(null);

        Assert.Equal("Выберите документ для печати", _vm.StatusMessage);
    }

    [Fact]
    public async Task PrintAsync_WithSelection_GeneratesPdfAndRegistersSnapshot()
    {
        var document = new PrintedDocument { Id = "doc1", OperationId = "op1", HtmlContent = "<p>test</p>" };
        _mockDocRepo.Setup(r => r.UpsertAsync(It.IsAny<PrintedDocument>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<bool>.Success(true));
        _mockSnapshotRepo.Setup(r => r.InsertAsync(It.IsAny<PrintSnapshotMetadata>(), "doc1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<bool>.Success(true));

        _vm.Documents.Add(document);
        _vm.SelectedDocument = document;

        await _vm.PrintCommand.ExecuteAsync(null);

        Assert.Equal("Документ успешно отправлен на печать", _vm.StatusMessage);
        Assert.Equal(PageState.Data, _vm.State);
    }
}
