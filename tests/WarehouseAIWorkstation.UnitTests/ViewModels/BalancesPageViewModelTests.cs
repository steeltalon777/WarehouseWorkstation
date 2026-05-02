using Moq;
using Serilog;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Application.Services;
using WarehouseAIWorkstation.Domain.Contracts;
using WarehouseAIWorkstation.Domain.Enums;
using WarehouseAIWorkstation.Domain.Sync;
using WarehouseAIWorkstation.Domain.Users;
using WarehouseAIWorkstation.Presentation.Resources;
using WarehouseAIWorkstation.Presentation.ViewModels.Balances;
using Xunit;

namespace WarehouseAIWorkstation.UnitTests.ViewModels;

public sealed class BalancesPageViewModelTests
{
    private readonly Mock<IBalanceRepository> _mockRepo;
    private readonly Mock<ICurrentSessionService> _mockSession;
    private readonly BalanceService _balanceService;
    private readonly BalancesPageViewModel _vm;

    public BalancesPageViewModelTests()
    {
        _mockRepo = new Mock<IBalanceRepository>();
        _mockSession = new Mock<ICurrentSessionService>();
        _mockSession.Setup(s => s.CurrentSession).Returns(new LocalSession
        {
            Username = "test_user",
            Role = "chief_storekeeper"
        });

        _balanceService = new BalanceService(_mockRepo.Object, Microsoft.Extensions.Logging.Abstractions.NullLogger<BalanceService>.Instance);
        var logger = new LoggerConfiguration().MinimumLevel.Fatal().CreateLogger();

        _vm = new BalancesPageViewModel(_balanceService, logger, _mockSession.Object);
    }

    [Fact]
    public void Constructor_SetsCorrectTitle()
    {
        Assert.Equal(UiStrings.Nav_Balances, _vm.Title);
    }

    [Fact]
    public void Constructor_DefaultStateIsData()
    {
        Assert.Equal(PageState.Data, _vm.State);
        Assert.Empty(_vm.ErrorText);
        Assert.Empty(_vm.Balances);
        Assert.Empty(_vm.FilterByItemCode);
        Assert.Empty(_vm.FilterBySite);
    }

    [Fact]
    public void Constructor_CommandsAreNotNull()
    {
        Assert.NotNull(_vm.CreateOperationFromBalanceCommand);
        Assert.NotNull(_vm.ShowOperationHistoryFromBalanceCommand);
    }

    [Fact]
    public async Task LoadBalancesCommand_LoadsBalancesIntoCollection()
    {
        var balances = new List<Balance>
        {
            new() { Id = "1", ItemId = "item1", SiteId = "site1", Quantity = 10, Unit = "шт" },
            new() { Id = "2", ItemId = "item2", SiteId = "site2", Quantity = 20, Unit = "кг" }
        };
        _mockRepo.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync(balances);

        await _vm.LoadBalancesCommand.ExecuteAsync(null);

        Assert.Equal(2, _vm.Balances.Count);
        Assert.Contains(_vm.Balances, b => b.ItemId == "item1");
        Assert.Contains(_vm.Balances, b => b.ItemId == "item2");
        Assert.Equal(PageState.Data, _vm.State);
    }

    [Fact]
    public async Task FilterByItemCode_FiltersBalances()
    {
        var balances = new List<Balance>
        {
            new() { Id = "1", ItemId = "item1", SiteId = "site1", Quantity = 10 },
            new() { Id = "2", ItemId = "item2", SiteId = "site1", Quantity = 20 },
            new() { Id = "3", ItemId = "other", SiteId = "site2", Quantity = 30 }
        };
        _mockRepo.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync(balances);
        await _vm.LoadBalancesCommand.ExecuteAsync(null);

        _vm.FilterByItemCode = "item";

        Assert.Equal(2, _vm.FilteredBalances.Count);
        Assert.DoesNotContain(_vm.FilteredBalances, b => b.ItemId == "other");
    }

    [Fact]
    public async Task FilterBySite_FiltersBalances()
    {
        var balances = new List<Balance>
        {
            new() { Id = "1", ItemId = "item1", SiteId = "site1", Quantity = 10 },
            new() { Id = "2", ItemId = "item2", SiteId = "site2", Quantity = 20 }
        };
        _mockRepo.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync(balances);
        await _vm.LoadBalancesCommand.ExecuteAsync(null);

        _vm.FilterBySite = "site1";

        Assert.Single(_vm.FilteredBalances);
        Assert.Equal("site1", _vm.FilteredBalances[0].SiteId);
    }

    [Fact]
    public async Task RefreshBalancesCommand_ReloadsBalances()
    {
        var balances = new List<Balance>
        {
            new() { Id = "1", ItemId = "item1", SiteId = "site1", Quantity = 10 }
        };
        _mockRepo.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync(balances);

        await _vm.RefreshBalancesCommand.ExecuteAsync(null);

        Assert.Single(_vm.Balances);
        Assert.Equal(PageState.Data, _vm.State);
    }

    [Fact]
    public async Task ExportToCsvCommand_ProducesCsvFile()
    {
        var balances = new List<Balance>
        {
            new() { Id = "1", ItemId = "item1", SiteId = "site1", Quantity = 10, Unit = "шт", LastSyncedAt = DateTime.UtcNow }
        };
        _mockRepo.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync(balances);
        await _vm.LoadBalancesCommand.ExecuteAsync(null);

        await _vm.ExportToCsvCommand.ExecuteAsync(null);

        Assert.Contains("Экспорт завершён", _vm.StatusMessage);
    }

    [Fact]
    public async Task ExportToCsvCommand_EmptyCollection_ShowsMessage()
    {
        _mockRepo.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new List<Balance>());
        await _vm.LoadBalancesCommand.ExecuteAsync(null);

        await _vm.ExportToCsvCommand.ExecuteAsync(null);

        Assert.Equal("Нет данных для экспорта", _vm.StatusMessage);
    }

    [Fact]
    public async Task LoadBalances_PopulatesAvailableSites()
    {
        var balances = new List<Balance>
        {
            new() { Id = "1", ItemId = "item1", SiteId = "siteA", Quantity = 10 },
            new() { Id = "2", ItemId = "item2", SiteId = "siteB", Quantity = 20 },
            new() { Id = "3", ItemId = "item3", SiteId = "siteA", Quantity = 30 }
        };
        _mockRepo.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync(balances);

        await _vm.LoadBalancesCommand.ExecuteAsync(null);

        Assert.Equal(2, _vm.AvailableSites.Count);
        Assert.Contains("siteA", _vm.AvailableSites);
        Assert.Contains("siteB", _vm.AvailableSites);
    }

    [Fact]
    public async Task CreateOperationFromBalance_RaisesNavigateEvent()
    {
        string? capturedItemId = null;
        _vm.NavigateToOperations += itemId => capturedItemId = itemId;

        _vm.CreateOperationFromBalanceCommand.Execute(new Balance { ItemId = "test-item", SiteId = "site1" });

        Assert.Equal("test-item", capturedItemId);
    }

    [Fact]
    public async Task ShowOperationHistoryFromBalance_RaisesFilterEvent()
    {
        string? capturedItemId = null;
        _vm.FilterOperationsByItem += itemId => capturedItemId = itemId;

        _vm.ShowOperationHistoryFromBalanceCommand.Execute(new Balance { ItemId = "test-item", SiteId = "site1" });

        Assert.Equal("test-item", capturedItemId);
    }

    [Fact]
    public async Task ErrorDuringLoad_SetsErrorState()
    {
        _mockRepo.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("DB error"));

        await _vm.LoadBalancesCommand.ExecuteAsync(null);

        Assert.Equal(PageState.Error, _vm.State);
        Assert.Contains("DB error", _vm.ErrorText);
    }

    [Fact]
    public void FilteredBalances_EmptyWhenNoBalances()
    {
        Assert.Empty(_vm.FilteredBalances);
    }

    [Fact]
    public void Constructor_AutoRefreshDefaults()
    {
        Assert.False(_vm.IsAutoRefreshEnabled);
        Assert.Empty(_vm.AutoRefreshStatus);
    }
}
