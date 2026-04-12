using CommunityToolkit.Mvvm.ComponentModel;
using WarehouseAIWorkstation.Domain.Directory;

namespace WarehouseAIWorkstation.Presentation.ViewModels.Directory;

public sealed partial class DirectoryCategoryRowViewModel : ObservableObject
{
    public DirectoryCategoryRowViewModel(DirectoryCategory category)
    {
        Id = category.Id;
        Name = category.Name;
        Code = category.Code ?? string.Empty;
        ParentName = category.ParentName ?? string.Empty;
        SortOrder = category.SortOrder;
        IsActive = category.IsActive;
        AiFlags = category.AiFlags.ToArray();
    }

    [ObservableProperty]
    private string _id = string.Empty;

    [ObservableProperty]
    private string _name = string.Empty;

    [ObservableProperty]
    private string _code = string.Empty;

    [ObservableProperty]
    private string _parentName = string.Empty;

    [ObservableProperty]
    private int _sortOrder;

    [ObservableProperty]
    private bool _isActive = true;

    [ObservableProperty]
    private IReadOnlyList<string> _aiFlags = Array.Empty<string>();

    public string AiFlagsDisplay => AiFlags.Count == 0 ? "-" : string.Join(", ", AiFlags);

    [ObservableProperty]
    private bool _isSelected;

    public DirectoryCategory ToModel()
    {
        return new DirectoryCategory
        {
            Id = Id,
            Name = Name,
            Code = string.IsNullOrWhiteSpace(Code) ? null : Code.Trim(),
            ParentName = string.IsNullOrWhiteSpace(ParentName) ? null : ParentName.Trim(),
            SortOrder = SortOrder,
            IsActive = IsActive,
            AiFlags = AiFlags.ToArray()
        };
    }
}
