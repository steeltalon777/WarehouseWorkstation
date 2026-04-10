using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using WarehouseAIWorkstation.Integrations.AI.Clients;
using WarehouseAIWorkstation.Integrations.AI.Models;
using Xunit;

namespace WarehouseAIWorkstation.UnitTests;

public sealed class OpenAiCompatibleClientsTests
{
    [Fact]
    public async Task CompleteAsync_ParsesAssistantTextAndUsage()
    {
        var handler = new StubHttpMessageHandler(_ =>
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    """
                    {
                      "choices": [
                        {
                          "message": {
                            "role": "assistant",
                            "content": "Hello from DeepSeek"
                          }
                        }
                      ],
                      "usage": {
                        "prompt_tokens": 42,
                        "completion_tokens": 9
                      }
                    }
                    """,
                    Encoding.UTF8,
                    "application/json")
            });

        var client = new OpenAiCompatibleConversationClient(new HttpClient(handler), NullLogger<OpenAiCompatibleConversationClient>.Instance);
        var result = await client.CompleteAsync(
            new AiConversationRequest
            {
                ProviderType = "OpenAI-Compatible",
                BaseUrl = "https://api.deepseek.com",
                ApiKey = "test-key",
                Model = "deepseek-chat",
                Messages =
                [
                    new AiConversationMessage
                    {
                        Role = "user",
                        Content = "Hello"
                    }
                ]
            });

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal("Hello from DeepSeek", result.Value!.AssistantText);
        Assert.Equal(42, result.Value.PromptTokens);
        Assert.Equal(9, result.Value.CompletionTokens);
    }

    [Fact]
    public async Task GetModelsAsync_UsesSingleV1SegmentWhenBaseUrlAlreadyEndsWithV1()
    {
        Uri? capturedUri = null;
        var handler = new StubHttpMessageHandler(request =>
        {
            capturedUri = request.RequestUri;
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    """
                    {
                      "data": [
                        { "id": "deepseek-chat" },
                        { "id": "deepseek-reasoner" }
                      ]
                    }
                    """,
                    Encoding.UTF8,
                    "application/json")
            };
        });

        var client = new OpenAiCompatibleDiagnosticsClient(new HttpClient(handler), NullLogger<OpenAiCompatibleDiagnosticsClient>.Instance);
        var result = await client.GetModelsAsync(
            new AiProviderDiagnosticsRequest
            {
                ProviderType = "OpenAI-Compatible",
                BaseUrl = "https://api.deepseek.com/v1",
                ApiKey = "test-key"
            });

        Assert.True(result.IsSuccess);
        Assert.NotNull(capturedUri);
        Assert.Equal("https://api.deepseek.com/v1/models", capturedUri!.ToString());
        Assert.Equal(new[] { "deepseek-chat", "deepseek-reasoner" }, result.Value);
    }

    [Fact]
    public async Task CompleteAsync_RetriesWithProviderMaxTokensAfterInvalidMaxTokensError()
    {
        var attempt = 0;
        var observedMaxTokens = new List<int>();

        var handler = new StubHttpMessageHandler(request =>
        {
            attempt++;

            var requestBody = request.Content!.ReadAsStringAsync().GetAwaiter().GetResult();
            using var document = JsonDocument.Parse(requestBody);
            var maxTokens = document.RootElement.TryGetProperty("max_tokens", out var maxTokensElement)
                ? maxTokensElement.GetInt32()
                : 0;
            observedMaxTokens.Add(maxTokens);

            if (attempt == 1)
            {
                return new HttpResponseMessage(HttpStatusCode.BadRequest)
                {
                    Content = new StringContent(
                        """
                        {
                          "error": {
                            "message": "Invalid max_tokens value, the valid range of max_tokens is [1, 8192]",
                            "type": "invalid_request_error"
                          }
                        }
                        """,
                        Encoding.UTF8,
                        "application/json")
                };
            }

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    """
                    {
                      "choices": [
                        {
                          "message": {
                            "role": "assistant",
                            "content": "Recovered response"
                          }
                        }
                      ],
                      "usage": {
                        "prompt_tokens": 64,
                        "completion_tokens": 32
                      }
                    }
                    """,
                    Encoding.UTF8,
                    "application/json")
            };
        });

        var client = new OpenAiCompatibleConversationClient(new HttpClient(handler), NullLogger<OpenAiCompatibleConversationClient>.Instance);
        var result = await client.CompleteAsync(
            new AiConversationRequest
            {
                ProviderType = "OpenAI-Compatible",
                BaseUrl = "https://api.deepseek.com",
                ApiKey = "test-key",
                Model = "deepseek-chat",
                MaxTokens = 12000,
                Messages =
                [
                    new AiConversationMessage
                    {
                        Role = "user",
                        Content = "Hello"
                    }
                ]
            });

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal("Recovered response", result.Value!.AssistantText);
        Assert.Equal(new[] { 12000, 8192 }, observedMaxTokens);
    }

    private sealed class StubHttpMessageHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _responseFactory;

        public StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responseFactory)
        {
            _responseFactory = responseFactory;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(_responseFactory(request));
        }
    }
}
