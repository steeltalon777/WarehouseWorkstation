using Microsoft.Extensions.Logging;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Application.Models;
using WarehouseAIWorkstation.Domain.Audit;
using WarehouseAIWorkstation.Domain.AuditResults;
using WarehouseAIWorkstation.Domain.Chat;
using WarehouseAIWorkstation.Domain.ToolResults;
using WarehouseAIWorkstation.Domain.Tools;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Application.Services;

public sealed class DirectoryAuditService : IDirectoryAuditService
{
    private readonly IToolExecutor _toolExecutor;
    private readonly IDirectoryAuditHeuristics _directoryAuditHeuristics;
    private readonly ISettingsService _settingsService;
    private readonly IModelProfileService _modelProfileService;
    private readonly ITimeContextService _timeContextService;
    private readonly ITokenEstimatorService _tokenEstimatorService;
    private readonly IPromptContextBuilder _promptContextBuilder;
    private readonly IAiConversationService _aiConversationService;
    private readonly ILogger<DirectoryAuditService> _logger;

    public DirectoryAuditService(
        IToolExecutor toolExecutor,
        IDirectoryAuditHeuristics directoryAuditHeuristics,
        ISettingsService settingsService,
        IModelProfileService modelProfileService,
        ITimeContextService timeContextService,
        ITokenEstimatorService tokenEstimatorService,
        IPromptContextBuilder promptContextBuilder,
        IAiConversationService aiConversationService,
        ILogger<DirectoryAuditService> logger)
    {
        _toolExecutor = toolExecutor;
        _directoryAuditHeuristics = directoryAuditHeuristics;
        _settingsService = settingsService;
        _modelProfileService = modelProfileService;
        _timeContextService = timeContextService;
        _tokenEstimatorService = tokenEstimatorService;
        _promptContextBuilder = promptContextBuilder;
        _aiConversationService = aiConversationService;
        _logger = logger;
    }

    public async Task<Result<DirectoryAuditResult>> RunAuditAsync(DirectoryAuditRequest request, CancellationToken ct = default)
    {
        if (request.SessionId == Guid.Empty)
        {
            return Result<DirectoryAuditResult>.Failure("Нет активной сессии для аудита.", "directory_audit_session_missing");
        }

        if (string.IsNullOrWhiteSpace(request.UserGoal))
        {
            return Result<DirectoryAuditResult>.Failure("Не задана цель аудита.", "directory_audit_goal_missing");
        }

        try
        {
            _logger.LogInformation(
                "Directory audit started. SessionId={SessionId}, SearchHint={SearchHint}, CategoryId={CategoryId}, IncludeItems={IncludeItems}, IncludeCategories={IncludeCategories}, IncludeUnits={IncludeUnits}, MaxItemsToInspect={MaxItemsToInspect}",
                request.SessionId,
                request.SearchHint,
                request.CategoryId,
                request.IncludeItems,
                request.IncludeCategories,
                request.IncludeUnits,
                request.MaxItemsToInspect);

            var usedTools = new List<string>();
            var rawMetadata = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);

            var authResult = await ExecuteToolAsync("get_auth_context", [], usedTools, ct);
            if (!authResult.IsSuccess || authResult.Value is null)
            {
                return Result<DirectoryAuditResult>.Failure(authResult.Error ?? "Не удалось получить auth context.", authResult.ErrorCode);
            }

            var siteResult = await ExecuteToolAsync(
                "list_sites",
                new Dictionary<string, object?> { ["is_active"] = true },
                usedTools,
                ct);
            if (!siteResult.IsSuccess || siteResult.Value is null)
            {
                return Result<DirectoryAuditResult>.Failure(siteResult.Error ?? "Не удалось получить площадки.", siteResult.ErrorCode);
            }

            rawMetadata["auth_summary"] = authResult.Value.Summary;
            rawMetadata["sites_summary"] = siteResult.Value.Summary;
            rawMetadata["site_count"] = ExtractArray<NormalizedSiteResult>(siteResult.Value.Data).Count;

            var bundle = new DirectoryAuditDataBundle
            {
                AuthContext = authResult.Value.Data as NormalizedAuthContextResult,
                RawMetadata = rawMetadata
            };

            if (request.IncludeUnits)
            {
                var unitResult = await ExecuteToolAsync(
                    "list_units",
                    new Dictionary<string, object?> { ["limit"] = Math.Max(20, request.MaxItemsToInspect) },
                    usedTools,
                    ct);
                if (!unitResult.IsSuccess || unitResult.Value is null)
                {
                    return Result<DirectoryAuditResult>.Failure(unitResult.Error ?? "Не удалось получить единицы измерения.", unitResult.ErrorCode);
                }

                bundle.Units = ExtractArray<NormalizedUnitResult>(unitResult.Value.Data);
                rawMetadata["units_summary"] = unitResult.Value.Summary;
            }

            if (request.IncludeCategories)
            {
                bundle.Categories = await LoadCategoriesAsync(request, usedTools, rawMetadata, ct);
                if (bundle.Categories.Count == 0 && request.CategoryId.HasValue)
                {
                    _logger.LogInformation("Directory audit category scope returned no categories. CategoryId={CategoryId}", request.CategoryId.Value);
                }
            }

            if (request.IncludeItems)
            {
                bundle.Items = await LoadItemsAsync(request, usedTools, rawMetadata, ct);
            }

            var findingsResult = await _directoryAuditHeuristics.AnalyzeAsync(bundle, ct);
            if (!findingsResult.IsSuccess || findingsResult.Value is null)
            {
                _logger.LogWarning(
                    "Directory audit heuristics failed. SessionId={SessionId}, ErrorCode={ErrorCode}, Error={Error}",
                    request.SessionId,
                    findingsResult.ErrorCode,
                    findingsResult.Error);
                return Result<DirectoryAuditResult>.Failure(findingsResult.Error ?? "Не удалось проанализировать данные аудита.", findingsResult.ErrorCode);
            }

            var findings = findingsResult.Value.Take(10).ToArray();
            var result = new DirectoryAuditResult
            {
                Findings = findings,
                UsedTools = usedTools.Distinct(StringComparer.OrdinalIgnoreCase).ToArray(),
                InspectedItemsCount = bundle.Items.Count,
                InspectedCategoriesCount = bundle.Categories.Count,
                InspectedUnitsCount = bundle.Units.Count,
                RecommendedNextActions = BuildRecommendedNextActions(findings)
            };

            result.Summary = await SynthesizeSummaryAsync(request, bundle, result, ct);

            _logger.LogInformation(
                "Directory audit completed. SessionId={SessionId}, Items={Items}, Categories={Categories}, Units={Units}, Findings={Findings}, High={High}, Medium={Medium}, Low={Low}",
                request.SessionId,
                result.InspectedItemsCount,
                result.InspectedCategoriesCount,
                result.InspectedUnitsCount,
                result.Findings.Count,
                result.Findings.Count(finding => finding.Severity == DirectoryAuditSeverity.High),
                result.Findings.Count(finding => finding.Severity == DirectoryAuditSeverity.Medium),
                result.Findings.Count(finding => finding.Severity == DirectoryAuditSeverity.Low));

            return Result<DirectoryAuditResult>.Success(result);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Directory audit crashed. SessionId={SessionId}", request.SessionId);
            return Result<DirectoryAuditResult>.Failure(exception.Message, "directory_audit_failed");
        }
    }

    private async Task<IReadOnlyList<NormalizedCategoryResult>> LoadCategoriesAsync(
        DirectoryAuditRequest request,
        List<string> usedTools,
        IDictionary<string, object?> rawMetadata,
        CancellationToken ct)
    {
        var categories = new List<NormalizedCategoryResult>();
        if (request.CategoryId.HasValue)
        {
            var childrenResult = await ExecuteToolAsync(
                "get_category_children",
                new Dictionary<string, object?>
                {
                    ["category_id"] = request.CategoryId.Value,
                    ["page"] = 1,
                    ["page_size"] = Math.Max(20, request.MaxItemsToInspect)
                },
                usedTools,
                ct);
            if (!childrenResult.IsSuccess || childrenResult.Value is null)
            {
                throw new InvalidOperationException(childrenResult.Error ?? "Не удалось получить дочерние категории.");
            }

            categories.AddRange(ExtractArray<NormalizedCategoryResult>(childrenResult.Value.Data));
            rawMetadata["categories_summary"] = childrenResult.Value.Summary;

            var parentChainResult = await ExecuteToolAsync(
                "get_category_parent_chain",
                new Dictionary<string, object?> { ["category_id"] = request.CategoryId.Value },
                usedTools,
                ct);
            if (!parentChainResult.IsSuccess || parentChainResult.Value is null)
            {
                throw new InvalidOperationException(parentChainResult.Error ?? "Не удалось получить parent chain категории.");
            }

            categories.AddRange(ExtractArray<NormalizedCategoryResult>(parentChainResult.Value.Data));
            rawMetadata["category_parent_chain_summary"] = parentChainResult.Value.Summary;
        }
        else
        {
            foreach (var searchSeed in ResolveSearchSeeds(request))
            {
                var categoryResult = await ExecuteToolAsync(
                    "search_categories",
                    new Dictionary<string, object?>
                    {
                        ["search"] = searchSeed,
                        ["page"] = 1,
                        ["page_size"] = Math.Max(20, request.MaxItemsToInspect)
                    },
                    usedTools,
                    ct);
                if (!categoryResult.IsSuccess || categoryResult.Value is null)
                {
                    throw new InvalidOperationException(categoryResult.Error ?? "Не удалось выполнить поиск категорий.");
                }

                categories.AddRange(ExtractArray<NormalizedCategoryResult>(categoryResult.Value.Data));
                rawMetadata[$"categories_summary_{searchSeed}"] = categoryResult.Value.Summary;
            }
        }

        return categories
            .GroupBy(category => category.Id, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .Take(request.MaxItemsToInspect)
            .ToArray();
    }

    private async Task<IReadOnlyList<NormalizedItemResult>> LoadItemsAsync(
        DirectoryAuditRequest request,
        List<string> usedTools,
        IDictionary<string, object?> rawMetadata,
        CancellationToken ct)
    {
        var items = new List<NormalizedItemResult>();
        if (request.CategoryId.HasValue)
        {
            var categoryItemsResult = await ExecuteToolAsync(
                "get_category_items",
                new Dictionary<string, object?>
                {
                    ["category_id"] = request.CategoryId.Value,
                    ["page"] = 1,
                    ["page_size"] = Math.Max(20, request.MaxItemsToInspect)
                },
                usedTools,
                ct);
            if (!categoryItemsResult.IsSuccess || categoryItemsResult.Value is null)
            {
                throw new InvalidOperationException(categoryItemsResult.Error ?? "Не удалось получить ТМЦ категории.");
            }

            items.AddRange(ExtractArray<NormalizedItemResult>(categoryItemsResult.Value.Data));
            rawMetadata["items_summary"] = categoryItemsResult.Value.Summary;
        }
        else
        {
            foreach (var searchSeed in ResolveSearchSeeds(request))
            {
                var itemResult = await ExecuteToolAsync(
                    "search_items",
                    new Dictionary<string, object?>
                    {
                        ["search"] = searchSeed,
                        ["page"] = 1,
                        ["page_size"] = Math.Max(20, request.MaxItemsToInspect)
                    },
                    usedTools,
                    ct);
                if (!itemResult.IsSuccess || itemResult.Value is null)
                {
                    throw new InvalidOperationException(itemResult.Error ?? "Не удалось выполнить поиск ТМЦ.");
                }

                items.AddRange(ExtractArray<NormalizedItemResult>(itemResult.Value.Data));
                rawMetadata[$"items_summary_{searchSeed}"] = itemResult.Value.Summary;
            }
        }

        return items
            .GroupBy(item => item.Id, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .Take(request.MaxItemsToInspect)
            .ToArray();
    }

    private async Task<Result<ToolInvocationResult>> ExecuteToolAsync(
        string toolName,
        Dictionary<string, object?> arguments,
        List<string> usedTools,
        CancellationToken ct)
    {
        var result = await _toolExecutor.ExecuteAsync(
            new ToolInvocationRequest
            {
                ToolName = toolName,
                Arguments = arguments,
                RequestedAt = DateTime.UtcNow
            },
            ct);

        if (result.IsSuccess && result.Value is not null)
        {
            usedTools.Add(toolName);
            _logger.LogInformation(
                "Directory audit tool call finished. ToolName={ToolName}, Status={Status}, Summary={Summary}",
                toolName,
                result.Value.Status,
                result.Value.Summary);
        }
        else
        {
            _logger.LogWarning(
                "Directory audit tool call failed. ToolName={ToolName}, ErrorCode={ErrorCode}, Error={Error}",
                toolName,
                result.ErrorCode,
                result.Error);
        }

        return result;
    }

    private async Task<string> SynthesizeSummaryAsync(
        DirectoryAuditRequest request,
        DirectoryAuditDataBundle bundle,
        DirectoryAuditResult auditResult,
        CancellationToken ct)
    {
        var fallbackSummary = BuildFallbackSummary(auditResult);

        var settingsResult = await _settingsService.LoadAsync(ct);
        if (!settingsResult.IsSuccess || settingsResult.Value is null)
        {
            return fallbackSummary;
        }

        var timeContext = settingsResult.Value.EnableTimeContextInjection
            ? _timeContextService.GetCurrent(settingsResult.Value.TimeZoneId, settingsResult.Value.TimestampFormat)
            : _timeContextService.GetCurrent(TimeZoneInfo.Local.Id, settingsResult.Value.TimestampFormat);

        var profile = _modelProfileService.BuildFromSettings(settingsResult.Value);
        if (string.IsNullOrWhiteSpace(profile.ModelName))
        {
            return fallbackSummary;
        }

        var llmInput = BuildLlmUserInput(request, bundle, auditResult);
        var tokenEstimate = _tokenEstimatorService.EstimateText(
            llmInput,
            profile.MaxContextTokens > 0 ? profile.MaxContextTokens : settingsResult.Value.DefaultContextWindowTokens,
            settingsResult.Value.ContextWarningThresholdPercent,
            settingsResult.Value.ContextCriticalThresholdPercent);

        var turnResult = await _aiConversationService.SendTurnAsync(
            new ConversationTurnRequest
            {
                SessionId = request.SessionId,
                UserText = llmInput,
                Mode = ChatMode.DirectoryAudit,
                ResponseStyle = ChatResponseStyle.DetailedAnalysis,
                ModelProfile = profile,
                TimeContext = timeContext,
                TokenEstimate = tokenEstimate,
                SystemContext = _promptContextBuilder.BuildSystemContext(ChatMode.DirectoryAudit, ChatResponseStyle.DetailedAnalysis, profile, timeContext),
                RuntimeContext = _promptContextBuilder.BuildRuntimeContext(
                    new ChatSession
                    {
                        Id = request.SessionId,
                        Title = "Directory audit",
                        Mode = ChatMode.DirectoryAudit,
                        ResponseStyle = ChatResponseStyle.DetailedAnalysis,
                        ContextWindowTokens = tokenEstimate.ContextWindowTokens
                    },
                    profile,
                    timeContext,
                    tokenEstimate),
                History = Array.Empty<ChatMessage>()
            },
            ct);

        if (!turnResult.IsSuccess || turnResult.Value is null || string.IsNullOrWhiteSpace(turnResult.Value.AssistantText))
        {
            _logger.LogWarning(
                "Directory audit LLM synthesis failed. SessionId={SessionId}, ErrorCode={ErrorCode}, Error={Error}",
                request.SessionId,
                turnResult.ErrorCode,
                turnResult.Error);
            return fallbackSummary;
        }

        return turnResult.Value.AssistantText.Trim();
    }

    private static string BuildLlmUserInput(
        DirectoryAuditRequest request,
        DirectoryAuditDataBundle bundle,
        DirectoryAuditResult auditResult)
    {
        var lines = new List<string>
        {
            "Prepare a structured directory audit response in Russian.",
            "Use only the provided evidence. Do not invent missing facts.",
            "Format the response with these sections:",
            "1. Что найдено",
            "2. Основные проблемы",
            "3. Что требует ручной проверки",
            "4. Что рекомендовано",
            string.Empty,
            $"User goal: {request.UserGoal}",
            $"Inspected items: {auditResult.InspectedItemsCount}",
            $"Inspected categories: {auditResult.InspectedCategoriesCount}",
            $"Inspected units: {auditResult.InspectedUnitsCount}",
            $"Used tools: {string.Join(", ", auditResult.UsedTools)}"
        };

        if (bundle.AuthContext is not null)
        {
            lines.Add($"Auth context: user={bundle.AuthContext.Username}, role={bundle.AuthContext.Role}, sites={string.Join(", ", bundle.AuthContext.AvailableSiteNames)}");
        }

        lines.Add(string.Empty);
        lines.Add("Findings:");
        foreach (var finding in auditResult.Findings)
        {
            lines.Add($"- [{finding.Severity}/{finding.Confidence}] {finding.Title}");
            lines.Add($"  Type: {finding.Type}");
            lines.Add($"  Description: {finding.Description}");
            foreach (var evidenceLine in finding.EvidenceLines.Take(3))
            {
                lines.Add($"  Evidence: {evidenceLine}");
            }

            foreach (var recommendation in finding.Recommendations.Take(2))
            {
                lines.Add($"  Recommendation: {recommendation}");
            }
        }

        return string.Join(Environment.NewLine, lines);
    }

    private static string BuildFallbackSummary(DirectoryAuditResult auditResult)
    {
        var primaryFindings = auditResult.Findings.Take(3).ToArray();
        var summaryLines = new List<string>
        {
            "1. Что найдено",
            $"- Проверено ТМЦ: {auditResult.InspectedItemsCount}, категорий: {auditResult.InspectedCategoriesCount}, единиц: {auditResult.InspectedUnitsCount}.",
            $"- Найдено проблем: {auditResult.Findings.Count}.",
            string.Empty,
            "2. Основные проблемы"
        };

        if (primaryFindings.Length == 0)
        {
            summaryLines.Add("- Явных проблем в текущей выборке не найдено, но выборка может быть неполной.");
        }
        else
        {
            foreach (var finding in primaryFindings)
            {
                summaryLines.Add($"- [{finding.Severity}/{finding.Confidence}] {finding.Title}: {finding.Description}");
            }
        }

        summaryLines.Add(string.Empty);
        summaryLines.Add("3. Что требует ручной проверки");
        var manualReview = auditResult.Findings
            .Where(finding => finding.Confidence is DirectoryAuditConfidence.NeedsManualReview or DirectoryAuditConfidence.Low)
            .Take(3)
            .Select(finding => $"- {finding.Title}")
            .ToArray();
        if (manualReview.Length == 0)
        {
            summaryLines.Add("- Спорных кейсов в текущей выборке немного, но дубль-кандидаты всё равно стоит перепроверить вручную.");
        }
        else
        {
            summaryLines.AddRange(manualReview);
        }

        summaryLines.Add(string.Empty);
        summaryLines.Add("4. Что рекомендовано");
        foreach (var action in auditResult.RecommendedNextActions)
        {
            summaryLines.Add($"- {action}");
        }

        return string.Join(Environment.NewLine, summaryLines);
    }

    private static IReadOnlyList<string> BuildRecommendedNextActions(IReadOnlyList<DirectoryAuditFinding> findings)
    {
        var actions = new List<string>();

        if (findings.Any(finding => finding.Type == DirectoryAuditFindingType.PossibleDuplicateItem))
        {
            actions.Add("Соберите shortlist кандидатов в дубли ТМЦ и перепроверьте SKU, category и unit перед чисткой.");
        }

        if (findings.Any(finding => finding.Type == DirectoryAuditFindingType.PossibleDuplicateUnit))
        {
            actions.Add("Согласуйте единый словарь единиц измерения и уберите дублирующие варианты написания.");
        }

        if (findings.Any(finding => finding.Type is DirectoryAuditFindingType.WeakCategoryStructure or DirectoryAuditFindingType.PossibleDuplicateCategory))
        {
            actions.Add("Пересмотрите дерево категорий и объедините слишком общие или повторяющиеся ветки.");
        }

        if (findings.Any(finding => finding.Type is DirectoryAuditFindingType.MissingCategoryAssignment or DirectoryAuditFindingType.PoorItemNaming or DirectoryAuditFindingType.SuspiciousSku))
        {
            actions.Add("Подготовьте правила naming/SKU и доснимите обязательные поля у слабых карточек.");
        }

        if (actions.Count == 0)
        {
            actions.Add("Расширьте выборку аудита или задайте поисковую подсказку, чтобы проверить более узкий сегмент каталога.");
        }

        return actions.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    }

    private static IReadOnlyList<string> ResolveSearchSeeds(DirectoryAuditRequest request)
    {
        if (!string.IsNullOrWhiteSpace(request.SearchHint))
        {
            return [request.SearchHint.Trim()];
        }

        var extractedHint = TryExtractSearchHint(request.UserGoal);
        if (!string.IsNullOrWhiteSpace(extractedHint))
        {
            return [extractedHint];
        }

        return ["а", "a"];
    }

    private static string? TryExtractSearchHint(string userGoal)
    {
        var lowered = userGoal.ToLowerInvariant();
        var markers = new[]
        {
            "по ",
            "в категории ",
            "категории ",
            "для ",
            "по запросу "
        };

        foreach (var marker in markers)
        {
            var index = lowered.IndexOf(marker, StringComparison.Ordinal);
            if (index < 0)
            {
                continue;
            }

            var fragment = userGoal[(index + marker.Length)..].Trim();
            if (string.IsNullOrWhiteSpace(fragment))
            {
                continue;
            }

            var clean = fragment.Trim(' ', '.', ',', ':', ';', '"');
            return clean.Length <= 80 ? clean : clean[..80].Trim();
        }

        return null;
    }

    private static IReadOnlyList<T> ExtractArray<T>(object? data)
    {
        return data as IReadOnlyList<T> ?? Array.Empty<T>();
    }
}
