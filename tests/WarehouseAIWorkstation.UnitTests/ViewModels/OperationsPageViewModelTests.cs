using Moq;
using Serilog;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Application.Services;
using WarehouseAIWorkstation.Domain.Contracts;
using WarehouseAIWorkstation.Domain.Enums;
using WarehouseAIWorkstation.Domain.Sync;
using WarehouseAIWorkstation.Domain.Users;
using WarehouseAIWorkstation.Presentation.Resources;
using WarehouseAIWorkstation.Presentation.ViewModels.Operations;
using Xunit;

namespace WarehouseAIWorkstation.UnitTests.ViewModels;

public sealed class OperationsPageViewModelTests
{
    private readonly Mock<IOperationHistoryRepository> _mockRepo;
    private readonly Mock<ICurrentSessionService> _mockSession;
    private readonly OperationService _operationService;
    private readonly OperationsPageViewModel _vm;

    public OperationsPageViewModelTests()
    {
        _mockRepo = new Mock<IOperationHistoryRepository>();
        _mockSession = new Mock<ICurrentSessionService>();
        _mockSession.Setup(s => s.CurrentSession).Returns(new LocalSession
        {
            Username = "test_user",
            Role = "chief_storekeeper"
        });

        _operationService = new OperationService(_mockRepo.Object);
        var logger = new LoggerConfiguration().MinimumLevel.Fatal().CreateLogger();

        _vm = new OperationsPageViewModel(_operationService, _mockSession.Object, logger);
    }

    [Fact]
    public void Constructor_SetsCorrectTitle()
    {
        Assert.Equal(UiStrings.Nav_Operations, _vm.Title);
    }

    [Fact]
    public void Constructor_DefaultStateIsData()
    {
        Assert.Equal(PageState.Data, _vm.State);
        Assert.Empty(_vm.ErrorText);
        Assert.Empty(_vm.Operations);
        Assert.False(_vm.IsCreateDialogOpen);
    }

    [Fact]
    public void Constructor_CommandsAreNotNull()
    {
        Assert.NotNull(_vm.CreateOperationCommand);
        Assert.NotNull(_vm.ExportToCsvCommand);
    }

    [Fact]
    public async Task LoadOperationsCommand_LoadsOperations()
    {
        var operations = new List<OperationHistoryEntry>
        {
            new() { Id = 1, OperationId = "op1", OperationType = "move", Description = "Move 1", ExecutedAt = DateTime.UtcNow },
            new() { Id = 2, OperationId = "op2", OperationType = "write_off", Description = "Write off 1", ExecutedAt = DateTime.UtcNow }
        };
        _mockRepo.Setup(r => r.GetByDateRangeAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(operations);

        await _vm.LoadOperationsCommand.ExecuteAsync(null);

        Assert.Equal(2, _vm.Operations.Count);
        Assert.Contains(_vm.Operations, op => op.OperationId == "op1");
        Assert.Contains(_vm.Operations, op => op.OperationId == "op2");
        Assert.Equal(PageState.Data, _vm.State);
    }

    [Fact]
    public async Task SubmitCreateOperationCommand_CreatesOperation()
    {
        _mockRepo.Setup(r => r.AddAsync(It.IsAny<OperationHistoryEntry>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(1L);
        _mockRepo.Setup(r => r.GetByDateRangeAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<OperationHistoryEntry>());

        _vm.DialogItemCode = "item-001";
        _vm.DialogQuantity = 5;
        _vm.DialogOperationType = "write_off";

        await _vm.SubmitCreateOperationCommand.ExecuteAsync(null);

        Assert.False(_vm.IsCreateDialogOpen);
        Assert.Contains("Операция создана", _vm.StatusMessage);
        Assert.Equal(PageState.Data, _vm.State);
    }

    [Fact]
    public async Task SubmitCreateOperationCommand_ValidatesItemCode()
    {
        _vm.IsCreateDialogOpen = true;
        _vm.DialogItemCode = "";
        _vm.DialogQuantity = 5;

        await _vm.SubmitCreateOperationCommand.ExecuteAsync(null);

        Assert.Equal("Укажите код ТМЦ", _vm.StatusMessage);
        Assert.True(_vm.IsCreateDialogOpen);
    }

    [Fact]
    public async Task SubmitCreateOperationCommand_ValidatesQuantity()
    {
        _vm.DialogItemCode = "item-001";
        _vm.DialogQuantity = 0;

        await _vm.SubmitCreateOperationCommand.ExecuteAsync(null);

        Assert.Equal("Количество должно быть больше нуля", _vm.StatusMessage);
    }

    [Fact]
    public async Task SubmitCreateOperationCommand_ValidatesMoveDestination()
    {
        _vm.DialogItemCode = "item-001";
        _vm.DialogQuantity = 5;
        _vm.DialogOperationType = "move";
        _vm.DialogDestinationSite = "";

        await _vm.SubmitCreateOperationCommand.ExecuteAsync(null);

        Assert.Equal("Для перемещения укажите склад назначения", _vm.StatusMessage);
    }

    [Fact]
    public void CancelCreateOperationCommand_ClosesDialog()
    {
        _vm.IsCreateDialogOpen = true;

        _vm.CancelCreateOperationCommand.Execute(null);

        Assert.False(_vm.IsCreateDialogOpen);
    }

    [Fact]
    public async Task FilterByDateRangeCommand_ReloadsOperations()
    {
        var operations = new List<OperationHistoryEntry>
        {
            new() { Id = 1, OperationId = "op1", OperationType = "move", Description = "Move 1", ExecutedAt = DateTime.UtcNow }
        };
        _mockRepo.Setup(r => r.GetByDateRangeAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(operations);

        _vm.FilterFrom = DateTime.UtcNow.AddDays(-1);
        _vm.FilterTo = DateTime.UtcNow.AddDays(1);

        await _vm.FilterByDateRangeCommand.ExecuteAsync(null);

        Assert.Single(_vm.Operations);
    }

    [Fact]
    public void PreFillItemCode_SetsDialogAndOpens()
    {
        _mockSession.Setup(s => s.CurrentSession).Returns(new LocalSession
        {
            Username = "test_user",
            Role = "chief_storekeeper"
        });

        _vm.PreFillItemCode("item-001");

        Assert.Equal("item-001", _vm.DialogItemCode);
        Assert.True(_vm.IsCreateDialogOpen);
    }

    [Fact]
    public void FilterByItemCode_SetsSearchText()
    {
        _mockRepo.Setup(r => r.GetByDateRangeAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<OperationHistoryEntry>());

        _vm.FilterByItemCode("item-001");

        Assert.Equal("item-001", _vm.SearchText);
    }

    [Fact]
    public void CreateOperationCommand_Warehouseman_ShowsPermissionError()
    {
        _mockSession.Setup(s => s.CurrentSession).Returns(new LocalSession
        {
            Username = "warehouse_user",
            Role = "warehouseman"
        });

        _vm.CreateOperationCommand.Execute(null);

        Assert.False(_vm.IsCreateDialogOpen);
        Assert.Equal("Недостаточно прав для создания операций", _vm.StatusMessage);
    }

    [Fact]
    public void CreateOperationCommand_NoSession_ShowsError()
    {
        _mockSession.Setup(s => s.CurrentSession).Returns(null as LocalSession);

        _vm.CreateOperationCommand.Execute(null);

        Assert.False(_vm.IsCreateDialogOpen);
        Assert.Equal("Нет активной сессии", _vm.StatusMessage);
    }

    [Fact]
    public void ExportToCsvCommand_EmptyCollection_ShowsMessage()
    {
        _vm.ExportToCsvCommand.Execute(null);

        Assert.Equal("Нет данных для экспорта", _vm.StatusMessage);
    }

    [Fact]
    public void FilteredOperations_DefaultRange_ReturnsAll()
    {
        var op = new OperationHistoryEntry
        {
            Id = 1,
            OperationId = "op1",
            OperationType = "move",
            ExecutedAt = DateTime.UtcNow
        };
        _vm.Operations.Add(op);

        var filtered = _vm.FilteredOperations;

        Assert.Single(filtered);
    }

    [Fact]
    public async Task ErrorDuringLoad_SetsErrorState()
    {
        _mockRepo.Setup(r => r.GetByDateRangeAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("DB error"));

        await _vm.LoadOperationsCommand.ExecuteAsync(null);

        Assert.Equal(PageState.Error, _vm.State);
        Assert.Contains("DB error", _vm.ErrorText);
    }

    [Fact]
    public async Task SubmitCreateOperation_RaisesEvent()
    {
        OperationHistoryEntry? capturedOp = null;
        _vm.OperationCreated += op => capturedOp = op;

        _mockRepo.Setup(r => r.AddAsync(It.IsAny<OperationHistoryEntry>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(42L);
        _mockRepo.Setup(r => r.GetByDateRangeAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<OperationHistoryEntry>());

        _vm.DialogItemCode = "item-001";
        _vm.DialogQuantity = 1;
        _vm.DialogOperationType = "write_off";

        await _vm.SubmitCreateOperationCommand.ExecuteAsync(null);

        Assert.NotNull(capturedOp);
        Assert.Equal(42L.ToString(), capturedOp!.OperationId);
    }
}
