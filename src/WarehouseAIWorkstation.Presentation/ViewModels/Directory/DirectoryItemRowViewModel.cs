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
        Description = item.Description ?? string.Empty;
        CategoryName = item.CategoryName ?? string.Empty;
        UnitName = item.UnitName ?? string.Empty;
        IsActive = item.IsActive;
        AiFlags = item.AiFlags.ToArray();
    }

    [ObservableProperty]
    private string _id = string.Empty;

    [ObservableProperty]
    private string _name = string.Empty;

    [ObservableProperty]
    private string _sku = string.Empty;

    [ObservableProperty]
    private string _description = string.Empty;

    [ObservableProperty]
    private string _categoryName = string.Empty;

    [ObservableProperty]
    private string _unitName = string.Empty;

    [ObservableProperty]
    private bool _isActive = true;

    [ObservableProperty]
    private IReadOnlyList<string> _aiFlags = Array.Empty<string>();

    public string AiFlagsDisplay => AiFlags.Count == 0 ? "-" : string.Join(", ", AiFlags);

    [ObservableProperty]
    private bool _isSelected;

    public DirectoryItem ToModel()
    {
        return new DirectoryItem
        {
            Id = Id,
            Name = Name,
            Sku = string.IsNullOrWhiteSpace(Sku) ? null : Sku.Trim(),
            Description = string.IsNullOrWhiteSpace(Description) ? null : Description.Trim(),
            CategoryName = string.IsNullOrWhiteSpace(CategoryName) ? null : CategoryName.Trim(),
            UnitName = string.IsNullOrWhiteSpace(UnitName) ? null : UnitName.Trim(),
            IsActive = IsActive,
            AiFlags = AiFlags.ToArray()
        };
    }
}
