using CommunityToolkit.Mvvm.ComponentModel;
using WarehouseAIWorkstation.Domain.Directory;

namespace WarehouseAIWorkstation.Presentation.ViewModels.Directory;

public sealed partial class DirectoryItemRowViewModel : ObservableObject
{
    public DirectoryItemRowViewModel(DirectoryItem item)
    {
        Id = item.Id;
        Name = item.Name;
        Sku = item.Sku ?? string.Empty;
        CategoryName = item.CategoryName ?? "-";
        UnitName = item.UnitName ?? "-";
        IsActive = item.IsActive;
        AiFlags = item.AiFlags;
    }

    public string Id { get; }
    public string Name { get; }
    public string Sku { get; }
    public string CategoryName { get; }
    public string UnitName { get; }
    public bool IsActive { get; }
    public IReadOnlyList<string> AiFlags { get; }
    public string AiFlagsDisplay => AiFlags.Count == 0 ? "-" : string.Join(", ", AiFlags);

    [ObservableProperty]
    private bool _isSelected;
}
