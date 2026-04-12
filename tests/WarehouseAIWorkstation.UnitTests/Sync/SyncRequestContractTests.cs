using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using WarehouseAIWorkstation.Integrations.Sync.Clients;
using Xunit;

namespace WarehouseAIWorkstation.UnitTests.Sync;

public sealed class SyncRequestContractTests
{
    [Fact]
    public async Task DeviceTokenValidator_SendsPingContractPayload()
    {
        var handler = new RecordingHandler(request =>
        {
            if (request.Method != HttpMethod.Post)
            {
                return new HttpResponseMessage(HttpStatusCode.MethodNotAllowed);
            }

            if (request.RequestUri?.ToString() != "https://sync.example/api/v1/ping")
            {
                return new HttpResponseMessage(HttpStatusCode.NotFound);
            }

            if (!request.Headers.TryGetValues("X-Device-Token", out var values)
                || values.Single() != "device-token")
            {
                return new HttpResponseMessage(HttpStatusCode.Forbidden);
            }

            var body = request.Content?.ReadAsStringAsync().GetAwaiter().GetResult() ?? string.Empty;
            using var json = JsonDocument.Parse(body);
            var root = json.RootElement;

            if (!root.TryGetProperty("site_id", out var siteId) || siteId.GetInt32() != 0)
            {
                return new HttpResponseMessage(HttpStatusCode.UnprocessableEntity);
            }

            if (!root.TryGetProperty("device_id", out var deviceId) || deviceId.GetInt32() != 0)
            {
                return new HttpResponseMessage(HttpStatusCode.UnprocessableEntity);
            }

            if (!root.TryGetProperty("last_server_seq", out var lastServerSeq) || lastServerSeq.GetInt32() != 0)
            {
                return new HttpResponseMessage(HttpStatusCode.UnprocessableEntity);
            }

            if (!root.TryGetProperty("outbox_count", out var outboxCount) || outboxCount.GetInt32() != 0)
            {
                return new HttpResponseMessage(HttpStatusCode.UnprocessableEntity);
            }

            if (!root.TryGetProperty("client_time", out var clientTime)
                || !DateTimeOffset.TryParse(clientTime.GetString(), out _))
            {
                return new HttpResponseMessage(HttpStatusCode.UnprocessableEntity);
            }

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{\"server_seq_upto\":0,\"backoff_seconds\":0}", Encoding.UTF8, "application/json")
            };
        });

        using var httpClient = new HttpClient(handler);
        var validator = new DeviceTokenValidator(httpClient, NullLogger<DeviceTokenValidator>.Instance);

        var result = await validator.ValidateAsync("https://sync.example", "device-token");

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.True(result.Value!.IsValid);
    }

    [Fact]
    public async Task BootstrapSyncClient_SendsBootstrapContractPayload()
    {
        var handler = new RecordingHandler(request =>
        {
            if (request.Method != HttpMethod.Post)
            {
                return new HttpResponseMessage(HttpStatusCode.MethodNotAllowed);
            }

            if (request.RequestUri?.ToString() != "https://sync.example/api/v1/bootstrap/sync")
            {
                return new HttpResponseMessage(HttpStatusCode.NotFound);
            }

            if (!request.Headers.TryGetValues("X-User-Token", out var userTokenValues)
                || userTokenValues.Single() != "root-token")
            {
                return new HttpResponseMessage(HttpStatusCode.Forbidden);
            }

            if (!request.Headers.TryGetValues("X-Device-Token", out var deviceTokenValues)
                || deviceTokenValues.Single() != "device-token")
            {
                return new HttpResponseMessage(HttpStatusCode.Forbidden);
            }

            var body = request.Content?.ReadAsStringAsync().GetAwaiter().GetResult() ?? string.Empty;
            using var json = JsonDocument.Parse(body);
            var root = json.RootElement;

            if (!root.TryGetProperty("site_id", out var siteId) || siteId.GetInt32() != 0)
            {
                return new HttpResponseMessage(HttpStatusCode.UnprocessableEntity);
            }

            if (!root.TryGetProperty("device_id", out var deviceId) || deviceId.GetInt32() != 0)
            {
                return new HttpResponseMessage(HttpStatusCode.UnprocessableEntity);
            }

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    """
                    {
                      "server_time":"2026-04-12T07:15:55.273661+00:00",
                      "protocol_version":"1.0",
                      "root_user":{"username":"root"},
                      "root_role":"root",
                      "is_root":true,
                      "device_id":1,
                      "device_registered":true,
                      "message":"bootstrap complete"
                    }
                    """,
                    Encoding.UTF8,
                    "application/json")
            };
        });

        using var httpClient = new HttpClient(handler);
        var client = new BootstrapSyncClient(new StubHttpClientFactory(httpClient), NullLogger<BootstrapSyncClient>.Instance);

        var result = await client.RunInitialSetupAsync("https://sync.example", "root-token", "device-token");

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.True(result.Value!.IsSuccess);
        Assert.Equal("1", result.Value.DeviceContext);
    }

    private sealed class RecordingHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _responder;

        public RecordingHandler(Func<HttpRequestMessage, HttpResponseMessage> responder)
        {
            _responder = responder;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(_responder(request));
        }
    }

    private sealed class StubHttpClientFactory : IHttpClientFactory
    {
        private readonly HttpClient _httpClient;

        public StubHttpClientFactory(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public HttpClient CreateClient(string name = "")
        {
            return _httpClient;
        }
    }
}
