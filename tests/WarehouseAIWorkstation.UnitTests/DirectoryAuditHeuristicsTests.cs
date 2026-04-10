using WarehouseAIWorkstation.Application.Models;
using WarehouseAIWorkstation.Application.Services;
using WarehouseAIWorkstation.Domain.Audit;
using WarehouseAIWorkstation.Domain.ToolResults;
using Xunit;

namespace WarehouseAIWorkstation.UnitTests;

public sealed class DirectoryAuditHeuristicsTests
{
    [Fact]
    public async Task AnalyzeAsync_FindsDuplicateItems_BySkuAndName()
    {
        var heuristics = new DirectoryAuditHeuristics();
        var bundle = new DirectoryAuditDataBundle
        {
            Items =
            [
                new() { Id = "1", Name = "Болт М8", Sku = "BOLT-M8", CategoryName = "Метизы", UnitName = "шт", IsActive = true },
                new() { Id = "2", Name = "болт  м8", Sku = "BOLT-M8", CategoryName = "Крепеж", UnitName = "шт", IsActive = true }
            ]
        };

        var result = await heuristics.AnalyzeAsync(bundle);

        Assert.True(result.IsSuccess);
        Assert.Contains(result.Value!, finding => finding.Type == DirectoryAuditFindingType.PossibleDuplicateItem);
    }

    [Fact]
    public async Task AnalyzeAsync_FindsDuplicateCategories_ByNormalizedName()
    {
        var heuristics = new DirectoryAuditHeuristics();
        var bundle = new DirectoryAuditDataBundle
        {
            Categories =
            [
                new() { Id = "10", Name = "Кабели", ParentName = "Электрика", IsActive = true },
                new() { Id = "11", Name = " кабели ", ParentName = "Склад", IsActive = true }
            ]
        };

        var result = await heuristics.AnalyzeAsync(bundle);

        Assert.True(result.IsSuccess);
        Assert.Contains(result.Value!, finding => finding.Type == DirectoryAuditFindingType.PossibleDuplicateCategory);
    }

    [Fact]
    public async Task AnalyzeAsync_FindsPotentialDuplicateUnits_ByAlias()
    {
        var heuristics = new DirectoryAuditHeuristics();
        var bundle = new DirectoryAuditDataBundle
        {
            Units =
            [
                new() { Id = "u1", Name = "шт", Symbol = "шт", IsActive = true },
                new() { Id = "u2", Name = "pcs", Symbol = "pcs", IsActive = true }
            ]
        };

        var result = await heuristics.AnalyzeAsync(bundle);

        Assert.True(result.IsSuccess);
        Assert.Contains(result.Value!, finding => finding.Type == DirectoryAuditFindingType.PossibleDuplicateUnit);
    }

    [Fact]
    public async Task AnalyzeAsync_FindsWeakItems_WhenCategoryMissing_AndSkuSuspicious()
    {
        var heuristics = new DirectoryAuditHeuristics();
        var bundle = new DirectoryAuditDataBundle
        {
            Items =
            [
                new() { Id = "w1", Name = "123", Sku = "1", CategoryName = null, UnitName = "шт", IsActive = true }
            ]
        };

        var result = await heuristics.AnalyzeAsync(bundle);

        Assert.True(result.IsSuccess);
        Assert.Contains(result.Value!, finding => finding.Type == DirectoryAuditFindingType.MissingCategoryAssignment);
        Assert.Contains(result.Value!, finding => finding.Type == DirectoryAuditFindingType.PoorItemNaming);
        Assert.Contains(result.Value!, finding => finding.Type == DirectoryAuditFindingType.SuspiciousSku);
    }
}
