using CommunityToolkit.Mvvm.ComponentModel;

namespace WarehouseAIWorkstation.Domain.Directory;

public sealed partial class RecommendationItem : ObservableObject
{
    [ObservableProperty]
    private string _id = Guid.NewGuid().ToString("N");

    [ObservableProperty]
    private string _problemType = string.Empty;

    [ObservableProperty]
    private DirectoryEntityType _entityType;

    [ObservableProperty]
    private IReadOnlyList<string> _candidateEntityIds = Array.Empty<string>();

    [ObservableProperty]
    private string _title = string.Empty;

    [ObservableProperty]
    private string _summary = string.Empty;

    [ObservableProperty]
    private string _reason = string.Empty;

    [ObservableProperty]
    private string _confidence = "medium";

    [ObservableProperty]
    private string _recommendedAction = string.Empty;

    [ObservableProperty]
    private IReadOnlyList<string> _manualActionsAvailable = Array.Empty<string>();

    [ObservableProperty]
    private bool _canAddToBatch = true;

    [ObservableProperty]
    private RecommendationStatus _status = RecommendationStatus.New;
}
