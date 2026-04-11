using CommunityToolkit.Mvvm.ComponentModel;
using WarehouseAIWorkstation.Domain.Directory;

namespace WarehouseAIWorkstation.Presentation.ViewModels.Directory;

public sealed partial class DirectorySelectionEntryViewModel : ObservableObject
{
    public DirectorySelectionEntryViewModel(DirectoryEntityType entityType, string entityId, string title, string subtitle, IReadOnlyList<string> flags)
    {
        EntityType = entityType;
        EntityId = entityId;
        Title = title;
        Subtitle = subtitle;
        Flags = flags;
    }

    public DirectoryEntityType EntityType { get; }

    public string EntityId { get; }

    public string Title { get; }

    public string Subtitle { get; }

    public IReadOnlyList<string> Flags { get; }

    public string FlagsDisplay => Flags.Count == 0 ? "-" : string.Join(", ", Flags);

    [ObservableProperty]
    private bool _isSelected;
}
