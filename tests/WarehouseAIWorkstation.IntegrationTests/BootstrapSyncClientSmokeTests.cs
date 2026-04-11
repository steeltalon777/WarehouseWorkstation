using System.Net;
using System.Net.Http;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using WarehouseAIWorkstation.Integrations.Sync.Clients;
using WarehouseAIWorkstation.Integrations.Sync.Models;
using Xunit;

namespace WarehouseAIWorkstation.IntegrationTests;

public sealed class BootstrapSyncClientSmokeTests
{
    [Fact]
    public async Task RunInitialSetupAsync_ParsesSuccessPayload()
    {
        var payload = """
            {
              "server_time": "2026-04-11T12:00:00Z",
              "protocol_version": "1.0",
              "root_user": {
                "id": "b1355640-76dd-4dfe-a810-d7436956cbdb",
                "username": "root-admin",
                "email": "root@local",
                "full_name": "System Root",
                "is_active": true,
                "is_root": true,
                "role": "root"
              },
              "root_role": "root",
              "is_root": true,
              "device_id": 1,
              "device_registered": true,
              "message": "Bootstrap sync completed",
              "bootstrap_data": {
                "available_sites": [
                  {"site_id": 1, "code": "1", "name": "Site A", "is_active": true},
                  {"site_id": 2, "code": "2", "name": "Site B", "is_active": true}
                ],
                "protocol_version": "1.0",
                "settings": {
                  "max_tool_calls_per_request": 8,
                  "max_pages_to_read": 25,
                  "default_context_window_tokens": 128000
                }
              }
            }
            """;

        var client = CreateClient(payload);

        var result = await client.RunInitialSetupAsync("https://sync.example", "root-token", "device-token");

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.True(result.Value!.IsSuccess);
        Assert.Equal("root-admin", result.Value.RootUserIdentity);
        Assert.Equal(1, result.Value.ProtocolVersion);
        Assert.Equal("1", result.Value.DeviceContext);
        Assert.Equal(DateTimeOffset.Parse("2026-04-11T12:00:00Z"), result.Value.ServerTime);
        Assert.Contains("Bootstrap sync completed", result.Value.Message);
    }

    [Fact]
    public async Task RunInitialSetupAsync_Fails_WhenNotRoot()
    {
        var payload = """
            {
              "server_time": "2026-04-11T12:00:00Z",
              "protocol_version": "1.0",
              "root_user": {"id":"1","username":"observer","email":"","full_name":"","is_active":true,"is_root":false,"role":"observer"},
              "root_role": "observer",
              "is_root": false,
              "device_id": 1,
              "device_registered": true,
              "message": "Not a root user"
            }
            """;

        var client = CreateClient(payload);

        var result = await client.RunInitialSetupAsync("https://sync.example", "observer-token", "device-token");

        Assert.False(result.IsSuccess);
        Assert.Equal("bootstrap_root_required", result.ErrorCode);
    }

    [Fact]
    public async Task RunInitialSetupAsync_Fails_WhenDeviceNotRegistered()
    {
        var payload = """
            {
              "server_time": "2026-04-11T12:00:00Z",
              "protocol_version": "1.0",
              "root_user": {"id":"1","username":"root-admin","email":"","full_name":"","is_active":true,"is_root":true,"role":"root"},
              "root_role": "root",
              "is_root": true,
              "device_id": 0,
              "device_registered": false,
              "message": "Device not registered"
            }
            """;

        var client = CreateClient(payload);

        var result = await client.RunInitialSetupAsync("https://sync.example", "root-token", "invalid-device-token");

        Assert.False(result.IsSuccess);
        Assert.Equal("bootstrap_device_not_registered", result.ErrorCode);
    }

    [Fact]
    public async Task RunInitialSetupAsync_Fails_OnHttpError()
    {
        var client = CreateClientWithStatus(HttpStatusCode.InternalServerError, "Server error");

        var result = await client.RunInitialSetupAsync("https://sync.example", "root-token", "device-token");

        Assert.False(result.IsSuccess);
        Assert.Equal("bootstrap_sync_http_error", result.ErrorCode);
    }

    private static BootstrapSyncClient CreateClient(string payload)
    {
        var handler = new FakeHttpMessageHandler(HttpStatusCode.OK, payload);
        return new BootstrapSyncClient(
            new FakeHttpClientFactory(handler),
            NullLogger<BootstrapSyncClient>.Instance);
    }

    private static BootstrapSyncClient CreateClientWithStatus(HttpStatusCode status, string content)
    {
        var handler = new FakeHttpMessageHandler(status, content);
        return new BootstrapSyncClient(
            new FakeHttpClientFactory(handler),
            NullLogger<BootstrapSyncClient>.Instance);
    }

    private sealed class FakeHttpMessageHandler : HttpMessageHandler
    {
        private readonly HttpStatusCode _statusCode;
        private readonly string _payload;

        public FakeHttpMessageHandler(HttpStatusCode statusCode, string payload)
        {
            _statusCode = statusCode;
            _payload = payload;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var response = new HttpResponseMessage(_statusCode)
            {
                Content = new StringContent(_payload, Encoding.UTF8, "application/json")
            };

            return Task.FromResult(response);
        }
    }

    private sealed class FakeHttpClientFactory : IHttpClientFactory
    {
        private readonly HttpMessageHandler _handler;

        public FakeHttpClientFactory(HttpMessageHandler handler)
        {
            _handler = handler;
        }

        public HttpClient CreateClient(string name)
        {
            return new HttpClient(_handler);
        }
    }
}
