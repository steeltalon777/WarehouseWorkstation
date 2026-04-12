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
        AiFlags = unit.AiFlags.ToArray();
    }

    [ObservableProperty]
    private string _id = string.Empty;

    [ObservableProperty]
    private string _name = string.Empty;

    [ObservableProperty]
    private string _symbol = string.Empty;

    [ObservableProperty]
    private int _sortOrder;

    [ObservableProperty]
    private bool _isActive = true;

    [ObservableProperty]
    private IReadOnlyList<string> _aiFlags = Array.Empty<string>();

    public string AiFlagsDisplay => AiFlags.Count == 0 ? "-" : string.Join(", ", AiFlags);

    [ObservableProperty]
    private bool _isSelected;

    public DirectoryUnit ToModel()
    {
        return new DirectoryUnit
        {
            Id = Id,
            Name = Name,
            Symbol = string.IsNullOrWhiteSpace(Symbol) ? null : Symbol.Trim(),
            SortOrder = SortOrder,
            IsActive = IsActive,
            AiFlags = AiFlags.ToArray()
        };
    }
}
