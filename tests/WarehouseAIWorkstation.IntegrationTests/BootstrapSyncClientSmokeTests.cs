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
              "protocol_version": 1,
              "root_user": "root-admin",
              "root_role": "root",
              "is_root": true,
              "device_id": "device-001",
              "device_registered": true,
              "message": "Bootstrap sync completed",
              "bootstrap_data": {
                "sites": ["warehouse-1", "warehouse-2"],
                "catalog_version": 12345,
                "notes": "Initial bootstrap"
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
        Assert.Equal("device-001", result.Value.DeviceContext);
        Assert.Equal(DateTimeOffset.Parse("2026-04-11T12:00:00Z"), result.Value.ServerTime);
        Assert.Contains("Bootstrap sync completed", result.Value.Message);
    }

    [Fact]
    public async Task RunInitialSetupAsync_Fails_WhenNotRoot()
    {
        var payload = """
            {
              "server_time": "2026-04-11T12:00:00Z",
              "protocol_version": 1,
              "root_user": "observer",
              "root_role": "observer",
              "is_root": false,
              "device_id": "device-001",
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
              "protocol_version": 1,
              "root_user": "root-admin",
              "root_role": "root",
              "is_root": true,
              "device_id": null,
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
