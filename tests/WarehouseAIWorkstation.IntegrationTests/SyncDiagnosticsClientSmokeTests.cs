using System.Net;
using System.Net.Http;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using WarehouseAIWorkstation.Integrations.Sync.Clients;
using Xunit;

namespace WarehouseAIWorkstation.IntegrationTests;

public sealed class SyncDiagnosticsClientSmokeTests
{
    [Fact]
    public async Task CheckAuthContextAsync_ParsesCurrentNestedPayload()
    {
        var client = CreateClient("""
            {
              "user": {
                "id": 10,
                "username": "ai_observer"
              },
              "role": "observer",
              "is_root": false,
              "permissions_summary": {
                "can_view": true,
                "can_operate": false,
                "can_manage_catalog": false
              }
            }
            """);

        var result = await client.CheckAuthContextAsync("https://sync.local", "user-token");

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.True(result.Value!.IsAuthorized);
        Assert.Equal("ai_observer", result.Value.Username);
        Assert.Equal("observer", result.Value.Role);
        Assert.False(result.Value.IsRoot);
        Assert.Contains("can_view", result.Value.AllowedTools);
    }

    private static SyncDiagnosticsClient CreateClient(string payload)
    {
        var handler = new FakeHttpMessageHandler(payload);
        return new SyncDiagnosticsClient(new HttpClient(handler), NullLogger<SyncDiagnosticsClient>.Instance);
    }

    private sealed class FakeHttpMessageHandler : HttpMessageHandler
    {
        private readonly string _payload;

        public FakeHttpMessageHandler(string payload)
        {
            _payload = payload;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(_payload, Encoding.UTF8, "application/json")
            };

            return Task.FromResult(response);
        }
    }
}
