using Microsoft.Extensions.Logging.Abstractions;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Application.Services;
using WarehouseAIWorkstation.Domain.Audit;
using WarehouseAIWorkstation.Domain.AuditResults;
using WarehouseAIWorkstation.Domain.Directory;
using WarehouseAIWorkstation.Domain.ToolResults;
using WarehouseAIWorkstation.Domain.Tools;
using WarehouseAIWorkstation.Shared.Results;
using Xunit;

namespace WarehouseAIWorkstation.UnitTests;

public sealed class DirectoryWorkspaceServiceTests
{
    [Fact]
    public async Task GetItemsAsync_LoadsRowsFromTools()
    {
        var service = new DirectoryWorkspaceService(new FakeToolExecutor(), new FakeAuditService(), NullLogger<DirectoryWorkspaceService>.Instance);

        var result = await service.GetItemsAsync("болт", null, null, true, 1, 50);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.NotEmpty(result.Value!);
    }

    [Fact]
    public async Task BuildPreviewAsync_FlagsDeleteInactiveValidation()
    {
        var service = new DirectoryWorkspaceService(new FakeToolExecutor(), new FakeAuditService(), NullLogger<DirectoryWorkspaceService>.Instance);
        await service.GetItemsAsync(null, null, null, null, 1, 10);

        var preview = await service.BuildPreviewAsync(
            new BatchProposal
            {
                EntityType = DirectoryEntityType.Item,
                PlannedAction = BatchActionType.DeleteInactive,
                SelectedEntityIds = ["item-1"]
            });

        Assert.True(preview.IsSuccess);
        Assert.NotNull(preview.Value);
        Assert.NotEmpty(preview.Value!.ValidationIssues);
    }

    [Fact]
    public async Task AnalyzeAsync_MapsAuditFindingsToRecommendations()
    {
        var service = new DirectoryWorkspaceService(new FakeToolExecutor(), new FakeAuditService(), NullLogger<DirectoryWorkspaceService>.Instance);

        var result = await service.AnalyzeAsync(new DirectoryRecommendationQuery { UserGoal = "Проведи аудит справочника" });

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.NotEmpty(result.Value!.Items);
    }

    private sealed class FakeToolExecutor : IToolExecutor
    {
        public Task<Result<ToolInvocationResult>> ExecuteAsync(ToolInvocationRequest request, CancellationToken ct = default)
        {
            object data = request.ToolName switch
            {
                "search_items" => new[]
                {
                    new NormalizedItemResult
                    {
                        Id = "item-1",
                        Name = "Болт М8",
                        Sku = "BOLT-M8",
                        CategoryName = "Метизы",
                        UnitName = "шт",
                        IsActive = true
                    }
                },
                "search_categories" => new[]
                {
                    new NormalizedCategoryResult
                    {
                        Id = "cat-1",
                        Name = "Метизы",
                        ParentName = "Склад",
                        IsActive = true
                    }
                },
                "list_units" => new[]
                {
                    new NormalizedUnitResult
                    {
                        Id = "unit-1",
                        Name = "Штука",
                        Symbol = "шт",
                        IsActive = true
                    }
                },
                _ => Array.Empty<object>()
            };

            return Task.FromResult(
                Result<ToolInvocationResult>.Success(
                    new ToolInvocationResult
                    {
                        ToolName = request.ToolName,
                        Status = ToolInvocationStatus.Success,
                        Summary = "ok",
                        Data = data
                    }));
        }
    }

    private sealed class FakeAuditService : IDirectoryAuditService
    {
        public Task<Result<DirectoryAuditResult>> RunAuditAsync(DirectoryAuditRequest request, CancellationToken ct = default)
        {
            return Task.FromResult(
                Result<DirectoryAuditResult>.Success(
                    new DirectoryAuditResult
                    {
                        Summary = "audit summary",
                        Findings =
                        [
                            new DirectoryAuditFinding
                            {
                                Id = "finding-1",
                                Type = DirectoryAuditFindingType.PossibleDuplicateItem,
                                Severity = DirectoryAuditSeverity.Medium,
                                Confidence = DirectoryAuditConfidence.NeedsManualReview,
                                Title = "Duplicate bolt",
                                Description = "Two bolt items look similar.",
                                RelatedEntityIds = ["item-1", "item-2"],
                                Recommendations = ["Review and deactivate duplicate."]
                            }
                        ]
                    }));
        }
    }
}
