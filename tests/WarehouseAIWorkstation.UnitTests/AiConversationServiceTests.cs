using Microsoft.Extensions.Logging.Abstractions;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Application.Models;
using WarehouseAIWorkstation.Application.Services;
using WarehouseAIWorkstation.Domain.AI;
using WarehouseAIWorkstation.Domain.Chat;
using WarehouseAIWorkstation.Domain.Settings;
using WarehouseAIWorkstation.Domain.Time;
using WarehouseAIWorkstation.Integrations.AI.Clients;
using WarehouseAIWorkstation.Integrations.AI.Models;
using WarehouseAIWorkstation.Shared.Results;
using Xunit;

namespace WarehouseAIWorkstation.UnitTests;

public sealed class AiConversationServiceTests
{
    [Fact]
    public async Task SendTurnAsync_BuildsOpenAiCompatiblePayload_AndReturnsUsage()
    {
        var settings = new AppSettings
        {
            AiBaseUrl = "https://api.example.com",
            AiModel = "deepseek-chat",
            AiMaxTokens = 3200,
            AiTemperature = 0.3,
            DefaultContextWindowTokens = 128000,
            ContextWarningThresholdPercent = 75,
            ContextCriticalThresholdPercent = 90
        };

        var secrets = new SecretSettings
        {
            AiApiKey = "test-key"
        };

        var capturingClient = new CapturingChatClient();
        var service = new AiConversationService(
            new StubSettingsService(settings, secrets),
            new TokenEstimatorService(NullLogger<TokenEstimatorService>.Instance),
            capturingClient,
            NullLogger<AiConversationService>.Instance);

        var result = await service.SendTurnAsync(
            new ConversationTurnRequest
            {
                SessionId = Guid.NewGuid(),
                UserText = "Explain bottlenecks.",
                Mode = ChatMode.GeneralAnalysis,
                ResponseStyle = ChatResponseStyle.Standard,
                ModelProfile = new ModelProfile
                {
                    ProfileName = "DeepSeek",
                    ProviderType = "OpenAI-Compatible",
                    ModelName = "deepseek-chat",
                    MaxContextTokens = 128000
                },
                TimeContext = new TimeContext
                {
                    FormattedTimestamp = "2026-04-10 10:00",
                    PromptBlock = "Time context"
                },
                TokenEstimate = new TokenEstimate
                {
                    EstimatedUsedTokens = 120,
                    ContextWindowTokens = 128000,
                    DisplayText = "~120 / 128000",
                    HealthLabel = "Low"
                },
                SystemContext = "System context",
                RuntimeContext = "Runtime context",
                History =
                [
                    new ChatMessage
                    {
                        Id = Guid.NewGuid(),
                        SessionId = Guid.NewGuid(),
                        Role = ChatMessageRole.User,
                        Text = "Previous question",
                        CreatedAt = DateTime.UtcNow
                    },
                    new ChatMessage
                    {
                        Id = Guid.NewGuid(),
                        SessionId = Guid.NewGuid(),
                        Role = ChatMessageRole.Assistant,
                        Text = "Previous answer",
                        CreatedAt = DateTime.UtcNow
                    }
                ]
            });

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.NotNull(capturingClient.LastRequest);
        Assert.Equal(settings.AiMaxTokens, capturingClient.LastRequest!.MaxTokens);
        Assert.Equal(5, capturingClient.LastRequest.Messages.Count); // 2 system + history(2) + current user
        Assert.Equal(111, result.Value!.PromptEstimatedTokens);
        Assert.Equal(222, result.Value.CompletionEstimatedTokens);
    }

    private sealed class CapturingChatClient : IAiChatClient
    {
        public AiChatRequest? LastRequest { get; private set; }

        public Task<Result<AiChatResponse>> SendChatAsync(AiChatRequest request, CancellationToken ct = default)
        {
            LastRequest = request;
            return Task.FromResult(
                Result<AiChatResponse>.Success(
                    new AiChatResponse
                    {
                        Id = "msg_1",
                        PromptTokens = 111,
                        CompletionTokens = 222,
                        Choices =
                        [
                            new AiChatChoice
                            {
                                Message = new AiChatMessage
                                {
                                    Role = "assistant",
                                    Content = "Answer"
                                },
                                FinishReason = "stop"
                            }
                        ]
                     }));
        }

        public async IAsyncEnumerable<AiChatStreamChunk> SendChatStreamAsync(
            AiChatRequest request,
            [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct = default)
        {
            LastRequest = request;

            await Task.CompletedTask;

            yield return new AiChatStreamChunk
            {
                Id = "msg_1",
                Delta = "Answer",
                FinishReason = "stop"
            };
        }
    }

    private sealed class StubSettingsService : ISettingsService
    {
        private readonly AppSettings _settings;
        private readonly SecretSettings _secrets;

        public StubSettingsService(AppSettings settings, SecretSettings secrets)
        {
            _settings = settings;
            _secrets = secrets;
        }

        public Task<Result<AppSettings>> LoadAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Result<AppSettings>.Success(_settings.Clone()));
        }

        public Task<Result> SaveAsync(AppSettings settings, SecretSettings secrets, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task<Result<AppSettings>> ResetToDefaultsAsync(CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task<Result<SecretSettings>> LoadSecretsAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Result<SecretSettings>.Success(_secrets.Clone()));
        }
    }
}
