using Microsoft.Extensions.Logging.Abstractions;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Application.Services;
using WarehouseAIWorkstation.Domain.Tools;
using WarehouseAIWorkstation.Shared.Results;
using Xunit;

namespace WarehouseAIWorkstation.UnitTests;

public sealed class ToolExecutorTests
{
    [Fact]
    public async Task ExecuteAsync_ReturnsValidationError_ForInvalidArguments()
    {
        var executor = new ToolExecutor(new ToolRegistry(), new FakeDirectoryToolService(), NullLogger<ToolExecutor>.Instance);

        var result = await executor.ExecuteAsync(
            new ToolInvocationRequest
            {
                ToolName = "search_items",
                Arguments = new Dictionary<string, object?>
                {
                    ["search"] = "",
                    ["page"] = 0
                },
                RequestedAt = DateTime.UtcNow
            });

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal(ToolInvocationStatus.ValidationError, result.Value!.Status);
    }

    [Fact]
    public async Task ExecuteAsync_DispatchesToDirectoryService()
    {
        var service = new FakeDirectoryToolService();
        var executor = new ToolExecutor(new ToolRegistry(), service, NullLogger<ToolExecutor>.Instance);

        var result = await executor.ExecuteAsync(
            new ToolInvocationRequest
            {
                ToolName = "search_categories",
                Arguments = new Dictionary<string, object?>
                {
                    ["search"] = "метизы",
                    ["page"] = 1,
                    ["page_size"] = 20
                },
                RequestedAt = DateTime.UtcNow
            });

        Assert.True(result.IsSuccess);
        Assert.Equal("search_categories", service.LastCall);
    }

    private sealed class FakeDirectoryToolService : IReadOnlyDirectoryToolService
    {
        public string? LastCall { get; private set; }

        public Task<Result<ToolInvocationResult>> GetAuthContextAsync(CancellationToken ct = default) => Complete("get_auth_context");

        public Task<Result<ToolInvocationResult>> SearchItemsAsync(string search, int? categoryId, int page, int pageSize, int? siteId, CancellationToken ct = default) => Complete("search_items");

        public Task<Result<ToolInvocationResult>> SearchCategoriesAsync(string search, int? parentId, int page, int pageSize, int? siteId, CancellationToken ct = default) => Complete("search_categories");

        public Task<Result<ToolInvocationResult>> GetCategoryItemsAsync(int categoryId, string? search, int page, int pageSize, int? siteId, CancellationToken ct = default) => Complete("get_category_items");

        public Task<Result<ToolInvocationResult>> GetCategoryChildrenAsync(int categoryId, int page, int pageSize, int? siteId, CancellationToken ct = default) => Complete("get_category_children");

        public Task<Result<ToolInvocationResult>> GetCategoryParentChainAsync(int categoryId, int? siteId, CancellationToken ct = default) => Complete("get_category_parent_chain");

        public Task<Result<ToolInvocationResult>> ListUnitsAsync(string? updatedAfter, int? limit, int? siteId, CancellationToken ct = default) => Complete("list_units");

        public Task<Result<ToolInvocationResult>> ListSitesAsync(bool? isActive, CancellationToken ct = default) => Complete("list_sites");

        private Task<Result<ToolInvocationResult>> Complete(string toolName)
        {
            LastCall = toolName;
            return Task.FromResult(
                Result<ToolInvocationResult>.Success(
                    new ToolInvocationResult
                    {
                        ToolName = toolName,
                        Status = ToolInvocationStatus.Success,
                        Summary = "ok"
                    }));
        }
    }
}
