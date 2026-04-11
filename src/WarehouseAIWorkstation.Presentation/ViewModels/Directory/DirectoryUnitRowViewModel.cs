using CommunityToolkit.Mvvm.ComponentModel;
using WarehouseAIWorkstation.Domain.Directory;

namespace WarehouseAIWorkstation.Presentation.ViewModels.Directory;

public sealed partial class DirectoryUnitRowViewModel : ObservableObject
{
    public DirectoryUnitRowViewModel(DirectoryUnit unit)
    {
        Id = unit.Id;
        Name = unit.Name;
        Symbol = unit.Symbol ?? string.Empty;
        SortOrder = unit.SortOrder;
        IsActive = unit.IsActive;
        AiFlags = unit.AiFlags;
    }

    public string Id { get; }
    public string Name { get; }
    public string Symbol { get; }
    public int SortOrder { get; }
    public bool IsActive { get; }
    public IReadOnlyList<string> AiFlags { get; }
    public string AiFlagsDisplay => AiFlags.Count == 0 ? "-" : string.Join(", ", AiFlags);

    [ObservableProperty]
    private bool _isSelected;
}
