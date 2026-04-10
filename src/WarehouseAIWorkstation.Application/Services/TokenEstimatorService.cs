using Microsoft.Extensions.Logging;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Domain.AI;
using WarehouseAIWorkstation.Domain.Chat;

namespace WarehouseAIWorkstation.Application.Services;

public sealed class TokenEstimatorService : ITokenEstimatorService
{
    private readonly ILogger<TokenEstimatorService> _logger;

    public TokenEstimatorService(ILogger<TokenEstimatorService> logger)
    {
        _logger = logger;
    }

    public TokenEstimate EstimateText(string text, int contextWindowTokens, int warningThresholdPercent, int criticalThresholdPercent)
    {
        var estimatedTokens = Math.Max(1, (int)Math.Ceiling((text ?? string.Empty).Length / 4d));
        return BuildEstimate(estimatedTokens, contextWindowTokens, warningThresholdPercent, criticalThresholdPercent);
    }

    public TokenEstimate EstimateMessages(IEnumerable<ChatMessage> messages, int contextWindowTokens, int warningThresholdPercent, int criticalThresholdPercent)
    {
        var materializedMessages = messages as IReadOnlyCollection<ChatMessage> ?? messages.ToArray();
        var estimatedTokens = materializedMessages.Sum(message => EstimateText(message.Text, contextWindowTokens, warningThresholdPercent, criticalThresholdPercent).EstimatedUsedTokens);
        var estimate = BuildEstimate(estimatedTokens, contextWindowTokens, warningThresholdPercent, criticalThresholdPercent);

        _logger.LogDebug(
            "Message token estimate calculated. MessageCount={MessageCount}, EstimatedUsedTokens={EstimatedUsedTokens}, ContextWindowTokens={ContextWindowTokens}, LoadPercent={LoadPercent}",
            materializedMessages.Count,
            estimate.EstimatedUsedTokens,
            estimate.ContextWindowTokens,
            estimate.LoadPercent);

        return estimate;
    }

    public TokenEstimate EstimateSession(ChatSession session, IEnumerable<ChatMessage> messages, int contextWindowTokens, int warningThresholdPercent, int criticalThresholdPercent)
    {
        var materializedMessages = messages as IReadOnlyCollection<ChatMessage> ?? messages.ToArray();
        var messageEstimate = EstimateMessages(materializedMessages, contextWindowTokens, warningThresholdPercent, criticalThresholdPercent);
        var titleTokens = EstimateText(session.Title, contextWindowTokens, warningThresholdPercent, criticalThresholdPercent).EstimatedUsedTokens;
        var estimate = BuildEstimate(messageEstimate.EstimatedUsedTokens + titleTokens, contextWindowTokens, warningThresholdPercent, criticalThresholdPercent);

        _logger.LogDebug(
            "Session token estimate calculated. SessionId={SessionId}, MessageCount={MessageCount}, TitleTokens={TitleTokens}, EstimatedUsedTokens={EstimatedUsedTokens}, ContextWindowTokens={ContextWindowTokens}, LoadPercent={LoadPercent}",
            session.Id,
            materializedMessages.Count,
            titleTokens,
            estimate.EstimatedUsedTokens,
            estimate.ContextWindowTokens,
            estimate.LoadPercent);

        return estimate;
    }

    private static TokenEstimate BuildEstimate(int estimatedUsedTokens, int contextWindowTokens, int warningThresholdPercent, int criticalThresholdPercent)
    {
        var loadPercent = contextWindowTokens <= 0
            ? 0
            : Math.Round((double)estimatedUsedTokens / contextWindowTokens * 100d, 1);
        var isCritical = loadPercent >= criticalThresholdPercent;
        var isWarning = !isCritical && loadPercent >= warningThresholdPercent;

        return new TokenEstimate
        {
            EstimatedUsedTokens = estimatedUsedTokens,
            ContextWindowTokens = contextWindowTokens,
            LoadPercent = loadPercent,
            IsWarning = isWarning,
            IsCritical = isCritical,
            DisplayText = $"~{estimatedUsedTokens:N0} / {contextWindowTokens:N0}".Replace(",", " "),
            HealthLabel = isCritical
                ? "Критическая загрузка"
                : isWarning
                    ? "Высокая загрузка"
                    : loadPercent >= warningThresholdPercent * 0.5
                        ? "Средняя загрузка"
                        : "Низкая загрузка"
        };
    }
}
