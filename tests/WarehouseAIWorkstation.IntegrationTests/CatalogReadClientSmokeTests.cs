using System.Net;
using System.Net.Http;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using WarehouseAIWorkstation.Integrations.Sync.Clients;
using Xunit;

namespace WarehouseAIWorkstation.IntegrationTests;

public sealed class CatalogReadClientSmokeTests
{
    [Fact]
    public async Task GetItemsAsync_ParsesItemsPayload()
    {
        var client = CreateClient("""
            {
              "items": [
                {
                  "id": 101,
                  "name": "Болт М8",
                  "sku": "BOLT-M8",
                  "category_name": "Метизы",
                  "unit_name": "шт",
                  "is_active": true
                }
              ]
            }
            """);

        var result = await client.GetItemsAsync("https://sync.local", "user-token", "болт", null, 1, 20, null);

        Assert.True(result.IsSuccess);
        Assert.Single(result.Value!);
        Assert.Equal("Болт М8", result.Value![0].Name);
    }

    [Fact]
    public async Task GetCategoriesAsync_ParsesArrayPayload()
    {
        var client = CreateClient("""
            [
              {
                "id": 501,
                "name": "Метизы",
                "parent_name": "Склад",
                "is_active": true
              }
            ]
            """);

        var result = await client.GetCategoriesAsync("https://sync.local", "user-token", "метизы", null, 1, 20, null);

        Assert.True(result.IsSuccess);
        Assert.Single(result.Value!);
        Assert.Equal("Метизы", result.Value![0].Name);
    }

    private static CatalogReadClient CreateClient(string payload)
    {
        var handler = new FakeHttpMessageHandler(payload);
        return new CatalogReadClient(new HttpClient(handler), NullLogger<CatalogReadClient>.Instance);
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
