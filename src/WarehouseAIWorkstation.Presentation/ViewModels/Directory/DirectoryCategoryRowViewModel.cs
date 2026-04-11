using CommunityToolkit.Mvvm.ComponentModel;
using WarehouseAIWorkstation.Domain.Directory;

namespace WarehouseAIWorkstation.Presentation.ViewModels.Directory;

public sealed partial class DirectoryCategoryRowViewModel : ObservableObject
{
    public DirectoryCategoryRowViewModel(DirectoryCategory category)
    {
        Id = category.Id;
        Name = category.Name;
        ParentName = category.ParentName ?? "-";
        IsActive = category.IsActive;
        AiFlags = category.AiFlags;
    }

    public string Id { get; }
    public string Name { get; }
    public string ParentName { get; }
    public bool IsActive { get; }
    public IReadOnlyList<string> AiFlags { get; }
    public string AiFlagsDisplay => AiFlags.Count == 0 ? "-" : string.Join(", ", AiFlags);

    [ObservableProperty]
    private bool _isSelected;
}
