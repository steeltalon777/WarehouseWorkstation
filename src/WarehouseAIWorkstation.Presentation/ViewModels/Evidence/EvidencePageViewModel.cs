using System.Collections.ObjectModel;
using WarehouseAIWorkstation.Domain.AuditResults;
using WarehouseAIWorkstation.Domain.Enums;

namespace WarehouseAIWorkstation.Presentation.ViewModels.Evidence;

public sealed class EvidencePageViewModel : PageViewModelBase
{
    public EvidencePageViewModel() : base("Анализ")
    {
        UsedTools = [];
        EvidenceLines = [];
        Summary = "Evidence ещё не собран.";
        State = PageState.Data;
    }

    public ObservableCollection<string> UsedTools { get; }

    public ObservableCollection<string> EvidenceLines { get; }

    private string _summary = string.Empty;
    public string Summary
    {
        get => _summary;
        private set => SetProperty(ref _summary, value);
    }

    private string _inspectedItems = "0";
    public string InspectedItems
    {
        get => _inspectedItems;
        private set => SetProperty(ref _inspectedItems, value);
    }

    private string _inspectedCategories = "0";
    public string InspectedCategories
    {
        get => _inspectedCategories;
        private set => SetProperty(ref _inspectedCategories, value);
    }

    private string _inspectedUnits = "0";
    public string InspectedUnits
    {
        get => _inspectedUnits;
        private set => SetProperty(ref _inspectedUnits, value);
    }

    public void ShowAuditResult(DirectoryAuditResult result)
    {
        UsedTools.Clear();
        foreach (var tool in result.UsedTools)
        {
            UsedTools.Add(tool);
        }

        EvidenceLines.Clear();
        foreach (var line in result.Findings.SelectMany(finding => finding.EvidenceLines).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            EvidenceLines.Add(line);
        }

        Summary = result.Summary;
        InspectedItems = result.InspectedItemsCount.ToString();
        InspectedCategories = result.InspectedCategoriesCount.ToString();
        InspectedUnits = result.InspectedUnitsCount.ToString();
        ErrorText = string.Empty;
        State = PageState.Data;
    }

    public void ShowError(string error)
    {
        UsedTools.Clear();
        EvidenceLines.Clear();
        Summary = "Evidence недоступен.";
        InspectedItems = "0";
        InspectedCategories = "0";
        InspectedUnits = "0";
        ErrorText = error;
        State = PageState.Error;
    }
}
