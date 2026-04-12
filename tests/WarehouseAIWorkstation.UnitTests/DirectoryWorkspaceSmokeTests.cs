using WarehouseAIWorkstation.Domain.Directory;
using WarehouseAIWorkstation.Presentation.ViewModels.Directory;
using Xunit;

namespace WarehouseAIWorkstation.UnitTests;

/// <summary>
/// WPF smoke-тесты для Directory workspace.
/// Проверяют Row ViewModel round-trips и базовую целостность.
/// Полная проверка команд и инициализации — в integration-тестах.
/// </summary>
public sealed class DirectoryWorkspaceSmokeTests
{
    [Fact]
    public void ItemRowViewModel_ToModel_RoundTrips()
    {
        var item = new DirectoryItem
        {
            Id = "item-1",
            Name = "Test Item",
            Sku = "SKU-001",
            Description = "Test description",
            CategoryName = "TestCategory",
            UnitName = "шт",
            IsActive = true,
            AiFlags = ["ai-suggested"]
        };

        var row = new DirectoryItemRowViewModel(item);
        var restored = row.ToModel();

        Assert.Equal(item.Id, restored.Id);
        Assert.Equal(item.Name, restored.Name);
        Assert.Equal(item.Sku, restored.Sku);
        Assert.Equal(item.Description, restored.Description);
        Assert.Equal(item.CategoryName, restored.CategoryName);
        Assert.Equal(item.UnitName, restored.UnitName);
        Assert.Equal(item.IsActive, restored.IsActive);
    }

    [Fact]
    public void CategoryRowViewModel_ToModel_RoundTrips()
    {
        var category = new DirectoryCategory
        {
            Id = "cat-1",
            Name = "Test Category",
            Code = "TC",
            ParentName = "Parent",
            SortOrder = 10,
            IsActive = true,
            AiFlags = ["ai-suggested"]
        };

        var row = new DirectoryCategoryRowViewModel(category);
        var restored = row.ToModel();

        Assert.Equal(category.Id, restored.Id);
        Assert.Equal(category.Name, restored.Name);
        Assert.Equal(category.Code, restored.Code);
        Assert.Equal(category.ParentName, restored.ParentName);
        Assert.Equal(category.SortOrder, restored.SortOrder);
        Assert.Equal(category.IsActive, restored.IsActive);
    }

    [Fact]
    public void UnitRowViewModel_ToModel_RoundTrips()
    {
        var unit = new DirectoryUnit
        {
            Id = "unit-1",
            Name = "Test Unit",
            Symbol = "tu",
            SortOrder = 5,
            IsActive = true,
            AiFlags = ["ai-suggested"]
        };

        var row = new DirectoryUnitRowViewModel(unit);
        var restored = row.ToModel();

        Assert.Equal(unit.Id, restored.Id);
        Assert.Equal(unit.Name, restored.Name);
        Assert.Equal(unit.Symbol, restored.Symbol);
        Assert.Equal(unit.SortOrder, restored.SortOrder);
        Assert.Equal(unit.IsActive, restored.IsActive);
    }

    [Fact]
    public void ItemRowViewModel_AiFlagsDisplay_FormatsCorrectly()
    {
        var itemWithFlags = new DirectoryItem { Id = "1", Name = "Test", AiFlags = ["flag1", "flag2"] };
        var rowWithFlags = new DirectoryItemRowViewModel(itemWithFlags);
        Assert.Equal("flag1, flag2", rowWithFlags.AiFlagsDisplay);

        var itemEmpty = new DirectoryItem { Id = "2", Name = "Test", AiFlags = [] };
        var rowEmpty = new DirectoryItemRowViewModel(itemEmpty);
        Assert.Equal("-", rowEmpty.AiFlagsDisplay);
    }

    [Fact]
    public void CategoryRowViewModel_AiFlagsDisplay_FormatsCorrectly()
    {
        var cat = new DirectoryCategory { Id = "1", Name = "Test", AiFlags = ["ai-duplicate"] };
        var row = new DirectoryCategoryRowViewModel(cat);
        Assert.Equal("ai-duplicate", row.AiFlagsDisplay);
    }

    [Fact]
    public void UnitRowViewModel_AiFlagsDisplay_FormatsCorrectly()
    {
        var unit = new DirectoryUnit { Id = "1", Name = "Test", AiFlags = ["ai-redundant"] };
        var row = new DirectoryUnitRowViewModel(unit);
        Assert.Equal("ai-redundant", row.AiFlagsDisplay);
    }

    [Fact]
    public void ItemRowViewModel_TrimsWhitespaceOnToModel()
    {
        var item = new DirectoryItem
        {
            Id = "item-1",
            Name = "  Test  ",
            Sku = "  SKU  ",
            Description = "  Desc  ",
            CategoryName = "  Cat  ",
            UnitName = "  Unit  ",
            IsActive = true
        };

        var row = new DirectoryItemRowViewModel(item);
        var restored = row.ToModel();

        // Name is NOT trimmed by design (it's a required field, stored as-is)
        Assert.Equal("  Test  ", restored.Name);
        Assert.Equal("SKU", restored.Sku);
        Assert.Equal("Desc", restored.Description);
        Assert.Equal("Cat", restored.CategoryName);
        Assert.Equal("Unit", restored.UnitName);
    }

    [Fact]
    public void ItemRowViewModel_NullsEmptyStringsOnToModel()
    {
        var item = new DirectoryItem { Id = "item-1", Name = "Test", Sku = "", Description = " ", CategoryName = "", UnitName = "" };
        var row = new DirectoryItemRowViewModel(item);
        var restored = row.ToModel();

        Assert.Null(restored.Sku);
        Assert.Null(restored.Description);
        Assert.Null(restored.CategoryName);
        Assert.Null(restored.UnitName);
    }
}
