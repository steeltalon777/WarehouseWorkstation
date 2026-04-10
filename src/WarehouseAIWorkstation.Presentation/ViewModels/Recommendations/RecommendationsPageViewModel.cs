using System.Collections.ObjectModel;
using WarehouseAIWorkstation.Domain.AuditResults;
using WarehouseAIWorkstation.Domain.Enums;

namespace WarehouseAIWorkstation.Presentation.ViewModels.Recommendations;

public sealed class RecommendationsPageViewModel : PageViewModelBase
{
    public RecommendationsPageViewModel() : base("Рекомендации")
    {
        Findings = [];
        RecommendedActions = [];
        Summary = "Аудит ещё не запускался.";
        State = PageState.Data;
    }

    public ObservableCollection<AuditFindingCardViewModel> Findings { get; }

    public ObservableCollection<string> RecommendedActions { get; }

    private string _summary = string.Empty;
    public string Summary
    {
        get => _summary;
        private set => SetProperty(ref _summary, value);
    }

    public void ShowAuditResult(DirectoryAuditResult result)
    {
        Findings.Clear();
        foreach (var finding in result.Findings)
        {
            Findings.Add(new AuditFindingCardViewModel(finding));
        }

        RecommendedActions.Clear();
        foreach (var action in result.RecommendedNextActions)
        {
            RecommendedActions.Add(action);
        }

        Summary = result.Summary;
        ErrorText = string.Empty;
        State = PageState.Data;
    }

    public void ShowError(string error)
    {
        Findings.Clear();
        RecommendedActions.Clear();
        Summary = "Аудит завершился ошибкой.";
        ErrorText = error;
        State = PageState.Error;
    }

    public sealed class AuditFindingCardViewModel
    {
        public AuditFindingCardViewModel(DirectoryAuditFinding finding)
        {
            Id = finding.Id;
            Title = finding.Title;
            Type = finding.Type.ToString();
            Severity = finding.Severity.ToString();
            Confidence = finding.Confidence.ToString();
            Description = finding.Description;
            Evidence = finding.EvidenceLines.Count == 0
                ? "-"
                : string.Join(Environment.NewLine, finding.EvidenceLines);
            Recommendations = finding.Recommendations.Count == 0
                ? "-"
                : string.Join(Environment.NewLine, finding.Recommendations);
        }

        public string Id { get; }

        public string Title { get; }

        public string Type { get; }

        public string Severity { get; }

        public string Confidence { get; }

        public string Description { get; }

        public string Evidence { get; }

        public string Recommendations { get; }
    }
}
