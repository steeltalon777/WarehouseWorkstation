using Microsoft.Extensions.Logging.Abstractions;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Application.Models;
using WarehouseAIWorkstation.Application.Services;
using WarehouseAIWorkstation.Domain.AI;
using WarehouseAIWorkstation.Domain.Audit;
using WarehouseAIWorkstation.Domain.Settings;
using WarehouseAIWorkstation.Domain.Time;
using WarehouseAIWorkstation.Domain.ToolResults;
using WarehouseAIWorkstation.Domain.Tools;
using WarehouseAIWorkstation.Shared.Results;
using Xunit;

namespace WarehouseAIWorkstation.UnitTests;

public sealed class DirectoryAuditServiceTests
{
    [Fact]
    public async Task RunAuditAsync_ReturnsStructuredResult_WhenToolsAndHeuristicsSucceed()
    {
        var service = CreateService(
            new FakeToolExecutor(),
            new FakeAiConversationService("LLM summary"));

        var result = await service.RunAuditAsync(
            new DirectoryAuditRequest
            {
                SessionId = Guid.NewGuid(),
                UserGoal = "Проведи аудит справочника по болтам",
                SearchHint = "болт",
                IncludeItems = true,
                IncludeCategories = true,
                IncludeUnits = true,
                MaxItemsToInspect = 20
            });

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal("LLM summary", result.Value!.Summary);
        Assert.Contains("search_items", result.Value.UsedTools);
        Assert.NotEmpty(result.Value.Findings);
    }

    [Fact]
    public async Task RunAuditAsync_UsesFallbackSummary_WhenLlmFails()
    {
        var service = CreateService(
            new FakeToolExecutor(),
            new FakeAiConversationService(null, isSuccess: false));

        var result = await service.RunAuditAsync(
            new DirectoryAuditRequest
            {
                SessionId = Guid.NewGuid(),
                UserGoal = "Найди возможные дубли по болтам",
                SearchHint = "болт",
                IncludeItems = true,
                IncludeCategories = false,
                IncludeUnits = false
            });

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Contains("Что найдено", result.Value!.Summary);
    }

    [Fact]
    public async Task RunAuditAsync_PropagatesError_WhenToolFails()
    {
        var service = CreateService(
            new FakeToolExecutor(failOnToolName: "search_items"),
            new FakeAiConversationService("unused"));

        var result = await service.RunAuditAsync(
            new DirectoryAuditRequest
            {
                SessionId = Guid.NewGuid(),
                UserGoal = "Найди возможные дубли по болтам",
                SearchHint = "болт",
                IncludeItems = true,
                IncludeCategories = false,
                IncludeUnits = false
            });

        Assert.False(result.IsSuccess);
        Assert.Contains("search_items", result.Error);
    }

    private static DirectoryAuditService CreateService(IToolExecutor toolExecutor, IAiConversationService aiConversationService)
    {
        return new DirectoryAuditService(
            toolExecutor,
            new DirectoryAuditHeuristics(),
            new StubSettingsService(),
            new StubModelProfileService(),
            new StubTimeContextService(),
            new StubTokenEstimatorService(),
            new PromptContextBuilder(),
            aiConversationService,
            NullLogger<DirectoryAuditService>.Instance);
    }

    private sealed class FakeToolExecutor : IToolExecutor
    {
        private readonly string? _failOnToolName;

        public FakeToolExecutor(string? failOnToolName = null)
        {
            _failOnToolName = failOnToolName;
        }

        public Task<Result<ToolInvocationResult>> ExecuteAsync(ToolInvocationRequest request, CancellationToken ct = default)
        {
            if (request.ToolName == _failOnToolName)
            {
                return Task.FromResult(Result<ToolInvocationResult>.Failure($"Tool failed: {request.ToolName}", "tool_failed"));
            }

            var result = request.ToolName switch
            {
                "get_auth_context" => new ToolInvocationResult
                {
                    ToolName = request.ToolName,
                    Status = ToolInvocationStatus.Success,
                    Summary = "auth ok",
                    Data = new NormalizedAuthContextResult
                    {
                        Username = "ai_observer",
                        Role = "observer",
                        AvailableSiteNames = ["Main"]
                    }
                },
                "list_sites" => new ToolInvocationResult
                {
                    ToolName = request.ToolName,
                    Status = ToolInvocationStatus.Success,
                    Summary = "sites ok",
                    Data = new[]
                    {
                        new NormalizedSiteResult { Id = "s1", Name = "Main", IsActive = true }
                    }
                },
                "list_units" => new ToolInvocationResult
                {
                    ToolName = request.ToolName,
                    Status = ToolInvocationStatus.Success,
                    Summary = "units ok",
                    Data = new[]
                    {
                        new NormalizedUnitResult { Id = "u1", Name = "шт", Symbol = "шт", IsActive = true },
                        new NormalizedUnitResult { Id = "u2", Name = "pcs", Symbol = "pcs", IsActive = true }
                    }
                },
                "search_categories" => new ToolInvocationResult
                {
                    ToolName = request.ToolName,
                    Status = ToolInvocationStatus.Success,
                    Summary = "categories ok",
                    Data = new[]
                    {
                        new NormalizedCategoryResult { Id = "c1", Name = "Метизы", ParentName = "Склад", IsActive = true },
                        new NormalizedCategoryResult { Id = "c2", Name = " метизы ", ParentName = "Номенклатура", IsActive = true }
                    }
                },
                "search_items" => new ToolInvocationResult
                {
                    ToolName = request.ToolName,
                    Status = ToolInvocationStatus.Success,
                    Summary = "items ok",
                    Data = new[]
                    {
                        new NormalizedItemResult { Id = "i1", Name = "Болт М8", Sku = "BOLT-M8", CategoryName = "Метизы", UnitName = "шт", IsActive = true },
                        new NormalizedItemResult { Id = "i2", Name = "болт м8", Sku = "BOLT-M8", CategoryName = "Крепеж", UnitName = "шт", IsActive = true }
                    }
                },
                "get_category_items" => new ToolInvocationResult
                {
                    ToolName = request.ToolName,
                    Status = ToolInvocationStatus.Success,
                    Summary = "category items ok",
                    Data = Array.Empty<NormalizedItemResult>()
                },
                "get_category_children" => new ToolInvocationResult
                {
                    ToolName = request.ToolName,
                    Status = ToolInvocationStatus.Success,
                    Summary = "category children ok",
                    Data = Array.Empty<NormalizedCategoryResult>()
                },
                "get_category_parent_chain" => new ToolInvocationResult
                {
                    ToolName = request.ToolName,
                    Status = ToolInvocationStatus.Success,
                    Summary = "parent chain ok",
                    Data = Array.Empty<NormalizedCategoryResult>()
                },
                _ => new ToolInvocationResult
                {
                    ToolName = request.ToolName,
                    Status = ToolInvocationStatus.NotFound,
                    Summary = "unknown"
                }
            };

            return Task.FromResult(Result<ToolInvocationResult>.Success(result));
        }
    }

    private sealed class FakeAiConversationService : IAiConversationService
    {
        private readonly string? _assistantText;
        private readonly bool _isSuccess;

        public FakeAiConversationService(string? assistantText, bool isSuccess = true)
        {
            _assistantText = assistantText;
            _isSuccess = isSuccess;
        }

        public Task<Result<ConversationTurnResult>> SendTurnAsync(ConversationTurnRequest request, CancellationToken ct = default)
        {
            return Task.FromResult(
                _isSuccess && !string.IsNullOrWhiteSpace(_assistantText)
                    ? Result<ConversationTurnResult>.Success(
                        new ConversationTurnResult
                        {
                            IsSuccess = true,
                            AssistantText = _assistantText
                         })
                    : Result<ConversationTurnResult>.Failure("LLM unavailable", "ai_unavailable"));
        }

        public async IAsyncEnumerable<ConversationStreamChunk> SendTurnStreamAsync(
            ConversationTurnRequest request,
            [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct = default)
        {
            if (!_isSuccess || string.IsNullOrWhiteSpace(_assistantText))
            {
                yield break;
            }

            await Task.CompletedTask;

            yield return new ConversationStreamChunk
            {
                Delta = _assistantText,
                FinishReason = "stop",
                ProviderMessageId = "msg_1"
            };
        }
    }

    private sealed class StubSettingsService : ISettingsService
    {
        public Task<Result<AppSettings>> LoadAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult(
                Result<AppSettings>.Success(
                    new AppSettings
                    {
                        AiBaseUrl = "https://ai.local",
                        AiModel = "deepseek-chat",
                        DefaultContextWindowTokens = 128000,
                        ContextWarningThresholdPercent = 75,
                        ContextCriticalThresholdPercent = 90,
                        EnableTimeContextInjection = true,
                        TimeZoneId = TimeZoneInfo.Utc.Id,
                        TimestampFormat = "O"
                    }));
        }

        public Task<Result> SaveAsync(AppSettings settings, SecretSettings secrets, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<Result<AppSettings>> ResetToDefaultsAsync(CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<Result<SecretSettings>> LoadSecretsAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Result<SecretSettings>.Success(new SecretSettings()));
        }
    }

    private sealed class StubModelProfileService : IModelProfileService
    {
        public IReadOnlyList<ModelProfile> GetBuiltInProfiles() => [BuildDefault()];

        public ModelProfile? GetByName(string profileName) => BuildDefault();

        public ModelProfile BuildFromSettings(AppSettings settings)
        {
            return new ModelProfile
            {
                ProfileName = "audit",
                ProviderType = "OpenAI-Compatible",
                ModelName = settings.AiModel,
                MaxContextTokens = settings.DefaultContextWindowTokens
            };
        }

        private static ModelProfile BuildDefault()
        {
            return new ModelProfile
            {
                ProfileName = "audit",
                ProviderType = "OpenAI-Compatible",
                ModelName = "deepseek-chat",
                MaxContextTokens = 128000
            };
        }
    }

    private sealed class StubTimeContextService : ITimeContextService
    {
        public TimeContext GetCurrent()
        {
            return Build(TimeZoneInfo.Utc.Id, "O");
        }

        public TimeContext GetCurrent(string timeZoneId, string timestampFormat)
        {
            return Build(timeZoneId, timestampFormat);
        }

        public string BuildPromptBlock() => "Time context.";

        public string BuildPromptBlock(string timeZoneId, string timestampFormat) => "Time context.";

        private static TimeContext Build(string timeZoneId, string timestampFormat)
        {
            return new TimeContext
            {
                LocalNow = DateTime.UtcNow,
                TimeZoneId = timeZoneId,
                FormattedTimestamp = DateTime.UtcNow.ToString("O"),
                FormattedDate = DateTime.UtcNow.ToString("yyyy-MM-dd"),
                DayOfWeekLabel = "Friday",
                PromptBlock = "Time context."
            };
        }
    }

    private sealed class StubTokenEstimatorService : ITokenEstimatorService
    {
        public TokenEstimate EstimateText(string text, int contextWindowTokens, int warningThresholdPercent, int criticalThresholdPercent)
        {
            return new TokenEstimate
            {
                EstimatedUsedTokens = Math.Max(text.Length / 4, 1),
                ContextWindowTokens = contextWindowTokens,
                DisplayText = "~100 / 128000",
                HealthLabel = "Low",
                LoadPercent = 1
            };
        }

        public TokenEstimate EstimateMessages(IEnumerable<WarehouseAIWorkstation.Domain.Chat.ChatMessage> messages, int contextWindowTokens, int warningThresholdPercent, int criticalThresholdPercent) =>
            EstimateText(string.Join(Environment.NewLine, messages.Select(message => message.Text)), contextWindowTokens, warningThresholdPercent, criticalThresholdPercent);

        public TokenEstimate EstimateSession(WarehouseAIWorkstation.Domain.Chat.ChatSession session, IEnumerable<WarehouseAIWorkstation.Domain.Chat.ChatMessage> messages, int contextWindowTokens, int warningThresholdPercent, int criticalThresholdPercent) =>
            EstimateMessages(messages, contextWindowTokens, warningThresholdPercent, criticalThresholdPercent);
    }
}
