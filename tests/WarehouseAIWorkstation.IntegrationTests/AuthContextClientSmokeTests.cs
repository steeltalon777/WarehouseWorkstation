using System.Net;
using System.Net.Http;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using WarehouseAIWorkstation.Integrations.Sync.Clients;
using Xunit;

namespace WarehouseAIWorkstation.IntegrationTests;

public sealed class AuthContextClientSmokeTests
{
    [Fact]
    public async Task GetAuthContextAsync_ParsesCurrentNestedPayload()
    {
        var client = CreateClient("""
            {
              "user": {
                "id": 10,
                "username": "ai_observer"
              },
              "role": "observer",
              "is_root": false,
              "default_site": {
                "id": 1,
                "name": "Main Warehouse"
              },
              "available_sites": [
                {
                  "id": 1,
                  "name": "Main Warehouse"
                },
                {
                  "id": 2,
                  "name": "Reserve Warehouse"
                }
              ]
            }
            """);

        var result = await client.GetAuthContextAsync("https://sync.local", "user-token");

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal("ai_observer", result.Value!.Username);
        Assert.Equal("observer", result.Value.Role);
        Assert.False(result.Value.IsRoot);
        Assert.Equal("Main Warehouse", result.Value.DefaultSiteName);
        Assert.Equal(2, result.Value.AvailableSiteNames.Count);
    }

    private static AuthContextClient CreateClient(string payload)
    {
        var handler = new FakeHttpMessageHandler(payload);
        return new AuthContextClient(new HttpClient(handler), NullLogger<AuthContextClient>.Instance);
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
