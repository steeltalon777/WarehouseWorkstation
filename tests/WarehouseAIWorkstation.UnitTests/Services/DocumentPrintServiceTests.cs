using Microsoft.Extensions.Logging;
using Moq;
using WarehouseAIWorkstation.Application.Services;
using WarehouseAIWorkstation.Domain.Contracts;
using WarehouseAIWorkstation.Domain.Models;
using WarehouseAIWorkstation.Domain.Sync;
using WarehouseAIWorkstation.Shared.Results;
using Xunit;

namespace WarehouseAIWorkstation.UnitTests.Services;

public class DocumentPrintServiceTests
{
    private readonly Mock<IPrintedDocumentRepository> _mockDocRepo;
    private readonly Mock<IPrintSnapshotRepository> _mockSnapshotRepo;
    private readonly Mock<IOperationHistoryRepository> _mockOpRepo;
    private readonly Mock<ILogger<DocumentPrintService>> _mockLogger;
    private readonly DocumentPrintService _service;

    public DocumentPrintServiceTests()
    {
        _mockDocRepo = new Mock<IPrintedDocumentRepository>();
        _mockSnapshotRepo = new Mock<IPrintSnapshotRepository>();
        _mockOpRepo = new Mock<IOperationHistoryRepository>();
        _mockLogger = new Mock<ILogger<DocumentPrintService>>();

        _mockDocRepo.Setup(r => r.UpsertAsync(It.IsAny<PrintedDocument>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<bool>.Success(true));
        _mockSnapshotRepo.Setup(r => r.InsertAsync(It.IsAny<PrintSnapshotMetadata>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<bool>.Success(true));

        _service = new DocumentPrintService(
            _mockDocRepo.Object,
            _mockSnapshotRepo.Object,
            _mockOpRepo.Object,
            _mockLogger.Object);
    }

    [Fact]
    public async Task GenerateInvoiceAsync_CreatesDocumentWithCorrectType()
    {
        // Arrange
        var operation = new OperationHistoryEntry
        {
            OperationId = "op123",
            OperationType = "move",
            Description = "Перемещение",
            ExecutedBy = "user1",
            ExecutedAt = DateTime.UtcNow
        };

        // Act
        var result = await _service.GenerateInvoiceAsync(operation);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("invoice", result.DocumentType);
        Assert.Equal("op123", result.OperationId);
        Assert.NotNull(result.HtmlContent);
        Assert.Contains("Накладная", result.HtmlContent);
        _mockDocRepo.Verify(r => r.UpsertAsync(It.IsAny<PrintedDocument>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task PreviewDocumentAsync_ReturnsHtmlContent()
    {
        // Arrange
        var doc = new PrintedDocument
        {
            Id = "doc1",
            HtmlContent = "<h1>Test</h1>"
        };

        // Act
        var result = await _service.PreviewDocumentAsync(doc);

        // Assert
        Assert.Equal("<h1>Test</h1>", result);
    }

    [Fact]
    public async Task PreviewDocumentAsync_ReturnsDefaultWhenNoHtml()
    {
        // Arrange
        var doc = new PrintedDocument { Id = "doc1" };

        // Act
        var result = await _service.PreviewDocumentAsync(doc);

        // Assert
        Assert.Contains("Нет данных", result);
    }

    [Fact]
    public async Task RegisterPrintSnapshotAsync_CallsRepository()
    {
        // Arrange
        var doc = new PrintedDocument { Id = "doc1", OperationId = "op1" };
        var metadata = new PrintSnapshotMetadata
        {
            PrinterName = "printer1",
            PageCount = 2
        };

        // Act
        var result = await _service.RegisterPrintSnapshotAsync(doc, metadata);

        // Assert
        Assert.True(result.IsSuccess);
        _mockSnapshotRepo.Verify(r => r.InsertAsync(It.IsAny<PrintSnapshotMetadata>(), "doc1", It.IsAny<CancellationToken>()), Times.Once);
    }
}
