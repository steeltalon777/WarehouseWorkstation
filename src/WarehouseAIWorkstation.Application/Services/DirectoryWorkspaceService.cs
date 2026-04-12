using System.Text.Json;
using Microsoft.Extensions.Logging;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Application.Models;
using WarehouseAIWorkstation.Domain.Contracts;
using WarehouseAIWorkstation.Domain.Directory;
using WarehouseAIWorkstation.Domain.ToolResults;
using WarehouseAIWorkstation.Domain.Users;
using WarehouseAIWorkstation.Integrations.Sync.Clients;
using WarehouseAIWorkstation.Integrations.Sync.Models;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Application.Services;

public sealed class DirectoryWorkspaceService :
    IItemsDirectoryService,
    ICategoriesDirectoryService,
    IUnitsDirectoryService,
    IBatchDirectoryService,
    IRecommendationService,
    IDirectoryWorkspaceSyncService
{
    private const int SyncPageSize = 200;
    private static readonly JsonSerializerOptions RecommendationJson = new(JsonSerializerDefaults.Web);

    private readonly IDirectoryWorkspaceRepository _cache;
    private readonly IRecommendationRepository _recommendations;
    private readonly IDirectoryAuditHeuristics _heuristics;
    private readonly ISettingsService _settingsService;
    private readonly ICurrentSessionService _currentSessionService;
    private readonly ILocalUserStore _localUserStore;
    private readonly IAuthContextClient _authContextClient;
    private readonly ICatalogAdminClient _catalogAdminClient;
    private readonly ICatalogReadClient _catalogReadClient;
    private readonly ISyncStateService _syncStateService;
    private readonly ILogger<DirectoryWorkspaceService> _logger;
    private readonly SemaphoreSlim _sync = new(1, 1);

    public DirectoryWorkspaceService(
        IDirectoryWorkspaceRepository cache,
        IRecommendationRepository recommendations,
        IDirectoryAuditHeuristics heuristics,
        ISettingsService settingsService,
        ICurrentSessionService currentSessionService,
        ILocalUserStore localUserStore,
        IAuthContextClient authContextClient,
        ICatalogAdminClient catalogAdminClient,
        ICatalogReadClient catalogReadClient,
        ISyncStateService syncStateService,
        ILogger<DirectoryWorkspaceService> logger)
    {
        _cache = cache;
        _recommendations = recommendations;
        _heuristics = heuristics;
        _settingsService = settingsService;
        _currentSessionService = currentSessionService;
        _localUserStore = localUserStore;
        _authContextClient = authContextClient;
        _catalogAdminClient = catalogAdminClient;
        _catalogReadClient = catalogReadClient;
        _syncStateService = syncStateService;
        _logger = logger;
    }

    public async Task<Result> EnsureCacheReadyAsync(CancellationToken ct = default)
    {
        var itemCount = await _cache.GetItemCountAsync(ct);
        var categoryCount = await _cache.GetCategoryCountAsync(ct);
        var unitCount = await _cache.GetUnitCountAsync(ct);
        if (itemCount > 0 || categoryCount > 0 || unitCount > 0)
        {
            return Result.Success();
        }

        return await RefreshAsync(ct);
    }

    public async Task<Result> RefreshAsync(CancellationToken ct = default)
    {
        await _sync.WaitAsync(ct);
        try
        {
            await _syncStateService.InitializeDefaultDatasetsAsync(ct);
            await _syncStateService.SetDatasetStateAsync(WarehouseAIWorkstation.Domain.Sync.DatasetKeys.Directories, WarehouseAIWorkstation.Domain.Sync.DatasetSyncState.Syncing, ct);

            var contextResult = await GetServerContextAsync(requireMutation: false, ct);
            if (!contextResult.IsSuccess || contextResult.Value is null)
            {
                await _syncStateService.RecordDatasetAttemptAsync(WarehouseAIWorkstation.Domain.Sync.DatasetKeys.Directories, false, contextResult.Error, ct);
                await _syncStateService.RecalculateGlobalStateAsync(ct);
                return Result.Failure(contextResult.Error ?? "Не удалось подготовить серверный контекст справочников.", contextResult.ErrorCode);
            }

            var snapshotResult = contextResult.Value.CanMutate
                ? await LoadAdminSnapshotAsync(contextResult.Value, ct)
                : await LoadReadOnlySnapshotAsync(contextResult.Value, ct);

            if (!snapshotResult.IsSuccess || snapshotResult.Value is null)
            {
                await _syncStateService.RecordDatasetAttemptAsync(WarehouseAIWorkstation.Domain.Sync.DatasetKeys.Directories, false, snapshotResult.Error, ct);
                await _syncStateService.RecalculateGlobalStateAsync(ct);
                return Result.Failure(snapshotResult.Error ?? "Не удалось синхронизировать справочники.", snapshotResult.ErrorCode);
            }

            var syncedAt = DateTimeOffset.UtcNow;
            await _cache.ReplaceSnapshotAsync(snapshotResult.Value.Items, snapshotResult.Value.Categories, snapshotResult.Value.Units, syncedAt, ct);
            await _syncStateService.RecordDatasetAttemptAsync(WarehouseAIWorkstation.Domain.Sync.DatasetKeys.Directories, true, ct: ct);
            await _syncStateService.UpdateDatasetWatermarkAsync(WarehouseAIWorkstation.Domain.Sync.DatasetKeys.Directories, syncedAt.ToString("O"), snapshotResult.Value.Source, ct);
            await _syncStateService.RecalculateGlobalStateAsync(ct);

            _logger.LogInformation(
                "Directory cache refreshed. Source={Source}, Items={Items}, Categories={Categories}, Units={Units}",
                snapshotResult.Value.Source,
                snapshotResult.Value.Items.Count,
                snapshotResult.Value.Categories.Count,
                snapshotResult.Value.Units.Count);

            return Result.Success();
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Directory refresh failed.");
            await _syncStateService.RecordDatasetAttemptAsync(WarehouseAIWorkstation.Domain.Sync.DatasetKeys.Directories, false, exception.Message, ct);
            await _syncStateService.RecalculateGlobalStateAsync(ct);
            return Result.Failure($"Не удалось обновить справочники: {exception.Message}", "directory_sync_failed");
        }
        finally
        {
            _sync.Release();
        }
    }

    public async Task<Result<IReadOnlyList<DirectoryItem>>> GetItemsAsync(string? searchName, string? searchSku, string? categoryId, bool? isActive, int page, int pageSize, CancellationToken ct = default)
    {
        var ready = await EnsureCacheReadyAsync(ct);
        if (!ready.IsSuccess)
        {
            return Result<IReadOnlyList<DirectoryItem>>.Failure(ready.Error ?? "Кэш справочников не готов.", ready.ErrorCode);
        }

        var items = await _cache.SearchItemsAsync(searchName, searchSku, categoryId, isActive, page, pageSize, ct);
        return Result<IReadOnlyList<DirectoryItem>>.Success(items.Select(WithItemFlags).ToArray());
    }

    public async Task<Result<DirectoryItem>> SaveItemAsync(DirectoryItem item, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(item.Name))
        {
            return Result<DirectoryItem>.Failure("Название номенклатуры обязательно.", "directory_item_name_required");
        }

        var ready = await EnsureCacheReadyAsync(ct);
        if (!ready.IsSuccess)
        {
            return Result<DirectoryItem>.Failure(ready.Error ?? "Кэш справочников не готов.", ready.ErrorCode);
        }

        var contextResult = await GetServerContextAsync(requireMutation: true, ct);
        if (!contextResult.IsSuccess || contextResult.Value is null)
        {
            return Result<DirectoryItem>.Failure(contextResult.Error ?? "Серверный mutate-path недоступен.", contextResult.ErrorCode);
        }

        var existing = string.IsNullOrWhiteSpace(item.Id) ? null : await _cache.GetItemByIdAsync(item.Id, ct);
        var draft = MergeItem(existing, item);
        var categoryResolution = await ResolveCategoryAsync(draft.CategoryId, draft.CategoryName, ct);
        if (!categoryResolution.IsSuccess)
        {
            return Result<DirectoryItem>.Failure(categoryResolution.Error ?? "Не удалось разрешить категорию.", categoryResolution.ErrorCode);
        }

        var unitResolution = await ResolveUnitAsync(draft.UnitId, draft.UnitName, ct, required: true);
        if (!unitResolution.IsSuccess)
        {
            return Result<DirectoryItem>.Failure(unitResolution.Error ?? "Не удалось разрешить единицу измерения.", unitResolution.ErrorCode);
        }

        var request = new CatalogItemUpsertRequest
        {
            Name = draft.Name.Trim(),
            Sku = NullIfWhiteSpace(draft.Sku),
            CategoryId = categoryResolution.Value?.Id,
            UnitId = unitResolution.Value?.Id,
            Description = NullIfWhiteSpace(draft.Description),
            IsActive = draft.IsActive
        };

        var response = string.IsNullOrWhiteSpace(draft.Id)
            ? await _catalogAdminClient.CreateItemAsync(contextResult.Value.BaseUrl, contextResult.Value.UserToken, request, contextResult.Value.SiteId, ct)
            : await _catalogAdminClient.UpdateItemAsync(contextResult.Value.BaseUrl, contextResult.Value.UserToken, draft.Id, request, contextResult.Value.SiteId, ct);

        if (!response.IsSuccess || response.Value is null)
        {
            return Result<DirectoryItem>.Failure(response.Error ?? "Сервер не сохранил позицию.", response.ErrorCode);
        }

        var saved = WithItemFlags(Map(response.Value));
        await _cache.UpsertItemAsync(saved, DateTimeOffset.UtcNow, ct);
        return Result<DirectoryItem>.Success(saved);
    }

    public async Task<Result> DeactivateItemAsync(string itemId, CancellationToken ct = default)
    {
        var existing = await _cache.GetItemByIdAsync(itemId, ct);
        if (existing is null)
        {
            return Result.Failure("Позиция не найдена.", "directory_item_not_found");
        }

        existing.IsActive = false;
        var result = await SaveItemAsync(existing, ct);
        return result.IsSuccess ? Result.Success() : Result.Failure(result.Error ?? "Не удалось деактивировать позицию.", result.ErrorCode);
    }

    public Task<Result<int>> DeleteInactiveItemsAsync(IReadOnlyList<string> itemIds, CancellationToken ct = default)
        => DeleteInactiveAsync(DirectoryEntityType.Item, itemIds, ct);

    public async Task<Result<IReadOnlyList<DirectoryCategory>>> GetCategoriesAsync(string? search, string? parentId, bool? isActive, int page, int pageSize, CancellationToken ct = default)
    {
        var ready = await EnsureCacheReadyAsync(ct);
        if (!ready.IsSuccess)
        {
            return Result<IReadOnlyList<DirectoryCategory>>.Failure(ready.Error ?? "Кэш справочников не готов.", ready.ErrorCode);
        }

        var categories = await _cache.SearchCategoriesAsync(search, parentId, isActive, page, pageSize, ct);
        return Result<IReadOnlyList<DirectoryCategory>>.Success(categories.Select(WithCategoryFlags).ToArray());
    }

    public async Task<Result<DirectoryCategory>> SaveCategoryAsync(DirectoryCategory category, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(category.Name))
        {
            return Result<DirectoryCategory>.Failure("Название категории обязательно.", "directory_category_name_required");
        }

        var ready = await EnsureCacheReadyAsync(ct);
        if (!ready.IsSuccess)
        {
            return Result<DirectoryCategory>.Failure(ready.Error ?? "Кэш справочников не готов.", ready.ErrorCode);
        }

        var contextResult = await GetServerContextAsync(requireMutation: true, ct);
        if (!contextResult.IsSuccess || contextResult.Value is null)
        {
            return Result<DirectoryCategory>.Failure(contextResult.Error ?? "Серверный mutate-path недоступен.", contextResult.ErrorCode);
        }

        var existing = string.IsNullOrWhiteSpace(category.Id) ? null : await _cache.GetCategoryByIdAsync(category.Id, ct);
        var draft = MergeCategory(existing, category);
        var parentResolution = await ResolveCategoryAsync(draft.ParentId, draft.ParentName, ct, allowEmpty: true);
        if (!parentResolution.IsSuccess)
        {
            return Result<DirectoryCategory>.Failure(parentResolution.Error ?? "Не удалось разрешить родительскую категорию.", parentResolution.ErrorCode);
        }

        if (!string.IsNullOrWhiteSpace(draft.Id) && string.Equals(draft.Id, parentResolution.Value?.Id, StringComparison.OrdinalIgnoreCase))
        {
            return Result<DirectoryCategory>.Failure("Категория не может быть родителем самой себе.", "directory_category_self_parent");
        }

        var request = new CatalogCategoryUpsertRequest
        {
            Name = draft.Name.Trim(),
            Code = NullIfWhiteSpace(draft.Code),
            ParentId = parentResolution.Value?.Id,
            SortOrder = draft.SortOrder,
            IsActive = draft.IsActive
        };

        var response = string.IsNullOrWhiteSpace(draft.Id)
            ? await _catalogAdminClient.CreateCategoryAsync(contextResult.Value.BaseUrl, contextResult.Value.UserToken, request, contextResult.Value.SiteId, ct)
            : await _catalogAdminClient.UpdateCategoryAsync(contextResult.Value.BaseUrl, contextResult.Value.UserToken, draft.Id, request, contextResult.Value.SiteId, ct);

        if (!response.IsSuccess || response.Value is null)
        {
            return Result<DirectoryCategory>.Failure(response.Error ?? "Сервер не сохранил категорию.", response.ErrorCode);
        }

        var saved = WithCategoryFlags(Map(response.Value));
        await _cache.UpsertCategoryAsync(saved, DateTimeOffset.UtcNow, ct);
        return Result<DirectoryCategory>.Success(saved);
    }

    public async Task<Result> DeactivateCategoryAsync(string categoryId, CancellationToken ct = default)
    {
        var existing = await _cache.GetCategoryByIdAsync(categoryId, ct);
        if (existing is null)
        {
            return Result.Failure("Категория не найдена.", "directory_category_not_found");
        }

        existing.IsActive = false;
        var result = await SaveCategoryAsync(existing, ct);
        return result.IsSuccess ? Result.Success() : Result.Failure(result.Error ?? "Не удалось деактивировать категорию.", result.ErrorCode);
    }

    public Task<Result<int>> DeleteInactiveCategoriesAsync(IReadOnlyList<string> categoryIds, CancellationToken ct = default)
        => DeleteInactiveAsync(DirectoryEntityType.Category, categoryIds, ct);

    public async Task<Result<IReadOnlyList<DirectoryUnit>>> GetUnitsAsync(string? searchName, string? searchSymbol, bool? isActive, int page, int pageSize, CancellationToken ct = default)
    {
        var ready = await EnsureCacheReadyAsync(ct);
        if (!ready.IsSuccess)
        {
            return Result<IReadOnlyList<DirectoryUnit>>.Failure(ready.Error ?? "Кэш справочников не готов.", ready.ErrorCode);
        }

        var units = await _cache.SearchUnitsAsync(searchName, searchSymbol, isActive, page, pageSize, ct);
        return Result<IReadOnlyList<DirectoryUnit>>.Success(units.Select(WithUnitFlags).ToArray());
    }

    public async Task<Result<DirectoryUnit>> SaveUnitAsync(DirectoryUnit unit, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(unit.Name))
        {
            return Result<DirectoryUnit>.Failure("Название единицы обязательно.", "directory_unit_name_required");
        }

        var ready = await EnsureCacheReadyAsync(ct);
        if (!ready.IsSuccess)
        {
            return Result<DirectoryUnit>.Failure(ready.Error ?? "Кэш справочников не готов.", ready.ErrorCode);
        }

        var contextResult = await GetServerContextAsync(requireMutation: true, ct);
        if (!contextResult.IsSuccess || contextResult.Value is null)
        {
            return Result<DirectoryUnit>.Failure(contextResult.Error ?? "Серверный mutate-path недоступен.", contextResult.ErrorCode);
        }

        var existing = string.IsNullOrWhiteSpace(unit.Id) ? null : await _cache.GetUnitByIdAsync(unit.Id, ct);
        var draft = MergeUnit(existing, unit);
        var request = new CatalogUnitUpsertRequest
        {
            Name = draft.Name.Trim(),
            Symbol = NullIfWhiteSpace(draft.Symbol),
            SortOrder = draft.SortOrder,
            IsActive = draft.IsActive
        };

        var response = string.IsNullOrWhiteSpace(draft.Id)
            ? await _catalogAdminClient.CreateUnitAsync(contextResult.Value.BaseUrl, contextResult.Value.UserToken, request, contextResult.Value.SiteId, ct)
            : await _catalogAdminClient.UpdateUnitAsync(contextResult.Value.BaseUrl, contextResult.Value.UserToken, draft.Id, request, contextResult.Value.SiteId, ct);

        if (!response.IsSuccess || response.Value is null)
        {
            return Result<DirectoryUnit>.Failure(response.Error ?? "Сервер не сохранил единицу измерения.", response.ErrorCode);
        }

        var saved = WithUnitFlags(Map(response.Value));
        await _cache.UpsertUnitAsync(saved, DateTimeOffset.UtcNow, ct);
        return Result<DirectoryUnit>.Success(saved);
    }

    public async Task<Result> DeactivateUnitAsync(string unitId, CancellationToken ct = default)
    {
        var existing = await _cache.GetUnitByIdAsync(unitId, ct);
        if (existing is null)
        {
            return Result.Failure("Единица измерения не найдена.", "directory_unit_not_found");
        }

        existing.IsActive = false;
        var result = await SaveUnitAsync(existing, ct);
        return result.IsSuccess ? Result.Success() : Result.Failure(result.Error ?? "Не удалось деактивировать единицу измерения.", result.ErrorCode);
    }

    public Task<Result<int>> DeleteInactiveUnitsAsync(IReadOnlyList<string> unitIds, CancellationToken ct = default)
        => DeleteInactiveAsync(DirectoryEntityType.Unit, unitIds, ct);

    public async Task<Result<BatchProposal>> BuildPreviewAsync(BatchProposal proposal, CancellationToken ct = default)
    {
        var ready = await EnsureCacheReadyAsync(ct);
        if (!ready.IsSuccess)
        {
            return Result<BatchProposal>.Failure(ready.Error ?? "Кэш справочников не готов.", ready.ErrorCode);
        }

        var warnings = new List<string>();
        var validationIssues = new List<string>();
        var previewRows = new List<BatchPreviewRow>();

        if (proposal.PlannedAction == BatchActionType.Create)
        {
            var parsedCreateRows = await ParseCreateRowsAsync(proposal, ct);
            if (!parsedCreateRows.IsSuccess || parsedCreateRows.Value is null)
            {
                return Result<BatchProposal>.Failure(parsedCreateRows.Error ?? "Не удалось разобрать batch create.", parsedCreateRows.ErrorCode);
            }

            foreach (var row in parsedCreateRows.Value)
            {
                previewRows.Add(row.PreviewRow);
                if (!string.IsNullOrWhiteSpace(row.PreviewRow.Warning))
                {
                    warnings.Add(row.PreviewRow.Warning);
                }

                if (!string.IsNullOrWhiteSpace(row.PreviewRow.ValidationIssue))
                {
                    validationIssues.Add(row.PreviewRow.ValidationIssue);
                }
            }

            if (proposal.DraftRows.Count == 0)
            {
                warnings.Add("Не добавлены строки для batch create.");
            }
        }
        else
        {
            var selectedIds = proposal.SelectedEntityIds.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            if (selectedIds.Length == 0)
            {
                warnings.Add("Выборка пуста.");
            }

            foreach (var id in selectedIds)
            {
                var row = await BuildMutationPreviewRowAsync(proposal, id, ct);
                previewRows.Add(row);
                if (!string.IsNullOrWhiteSpace(row.Warning))
                {
                    warnings.Add(row.Warning);
                }

                if (!string.IsNullOrWhiteSpace(row.ValidationIssue))
                {
                    validationIssues.Add(row.ValidationIssue);
                }
            }
        }

        return Result<BatchProposal>.Success(new BatchProposal
        {
            Id = proposal.Id,
            EntityType = proposal.EntityType,
            PlannedAction = proposal.PlannedAction,
            SelectedEntityIds = proposal.SelectedEntityIds.Distinct(StringComparer.OrdinalIgnoreCase).ToArray(),
            FieldUpdates = proposal.FieldUpdates,
            DraftRows = proposal.DraftRows,
            PreviewRows = previewRows,
            Warnings = warnings.Distinct(StringComparer.OrdinalIgnoreCase).ToArray(),
            ValidationIssues = validationIssues.Distinct(StringComparer.OrdinalIgnoreCase).ToArray(),
            CreatedAt = proposal.CreatedAt,
            Source = proposal.Source
        });
    }

    public async Task<Result<BatchProposal>> ApplyAsync(BatchProposal proposal, CancellationToken ct = default)
    {
        var preview = await BuildPreviewAsync(proposal, ct);
        if (!preview.IsSuccess || preview.Value is null)
        {
            return Result<BatchProposal>.Failure(preview.Error ?? "Не удалось построить preview batch-операции.", preview.ErrorCode);
        }

        if (preview.Value.ValidationIssues.Count > 0)
        {
            return Result<BatchProposal>.Failure("Batch содержит ошибки валидации.", "directory_batch_validation_failed");
        }

        if (preview.Value.PlannedAction == BatchActionType.Create)
        {
            var createResult = await ApplyCreateBatchAsync(preview.Value, ct);
            return createResult.IsSuccess
                ? preview
                : Result<BatchProposal>.Failure(createResult.Error ?? "Не удалось применить batch create.", createResult.ErrorCode);
        }

        foreach (var id in preview.Value.SelectedEntityIds)
        {
            var applySingle = await ApplySingleAsync(preview.Value, id, ct);
            if (!applySingle.IsSuccess)
            {
                return Result<BatchProposal>.Failure(applySingle.Error ?? $"Не удалось применить batch для {id}.", applySingle.ErrorCode);
            }
        }

        return preview;
    }

    public async Task<Result<RecommendationSet>> AnalyzeAsync(DirectoryRecommendationQuery query, CancellationToken ct = default)
    {
        var ready = await EnsureCacheReadyAsync(ct);
        if (!ready.IsSuccess)
        {
            return Result<RecommendationSet>.Failure(ready.Error ?? "Кэш справочников не готов.", ready.ErrorCode);
        }

        var bundle = await BuildAuditBundleAsync(query, ct);
        var findings = await _heuristics.AnalyzeAsync(bundle, ct);
        if (!findings.IsSuccess || findings.Value is null)
        {
            return Result<RecommendationSet>.Failure(findings.Error ?? "Не удалось построить рекомендации по справочникам.", findings.ErrorCode);
        }

        await _recommendations.PurgeAllAsync(ct);
        var items = findings.Value.Select(MapFinding).ToArray();
        foreach (var item in items)
        {
            await _recommendations.UpsertAsync(ToRecommendationRecord(item), ct);
        }

        return Result<RecommendationSet>.Success(new RecommendationSet
        {
            Summary = BuildRecommendationSummary(bundle, items),
            Items = items
        });
    }

    public async Task<Result<RecommendationItem>> SetStatusAsync(string recommendationId, RecommendationStatus status, CancellationToken ct = default)
    {
        var current = await _recommendations.GetByIdAsync(recommendationId, ct);
        if (current is null)
        {
            return Result<RecommendationItem>.Failure("Рекомендация не найдена.", "directory_recommendation_not_found");
        }

        var item = FromRecommendationRecord(current);
        item.Status = status;
        await _recommendations.UpsertAsync(ToRecommendationRecord(item), ct);
        return Result<RecommendationItem>.Success(item);
    }

    public async Task<Result<BatchProposal>> AddToBatchAsync(IReadOnlyList<string> recommendationIds, CancellationToken ct = default)
    {
        var current = await GetCurrentAsync(ct);
        if (!current.IsSuccess || current.Value is null)
        {
            return Result<BatchProposal>.Failure(current.Error ?? "Не удалось загрузить рекомендации.", current.ErrorCode);
        }

        var selected = current.Value.Where(x => recommendationIds.Contains(x.Id, StringComparer.OrdinalIgnoreCase)).ToArray();
        if (selected.Length == 0)
        {
            return Result<BatchProposal>.Failure("Нет рекомендаций для batch.", "directory_recommendation_batch_empty");
        }

        foreach (var entry in selected)
        {
            entry.Status = RecommendationStatus.Batched;
            await _recommendations.UpsertAsync(ToRecommendationRecord(entry), ct);
        }

        return Result<BatchProposal>.Success(new BatchProposal
        {
            EntityType = selected.GroupBy(x => x.EntityType).OrderByDescending(x => x.Count()).First().Key,
            PlannedAction = BatchActionType.Deactivate,
            SelectedEntityIds = selected.SelectMany(x => x.CandidateEntityIds).Distinct(StringComparer.OrdinalIgnoreCase).ToArray(),
            Source = "ai"
        });
    }

    public async Task<Result<IReadOnlyList<RecommendationItem>>> GetCurrentAsync(CancellationToken ct = default)
    {
        var data = await _recommendations.GetAllAsync(ct);
        return Result<IReadOnlyList<RecommendationItem>>.Success(data.Select(FromRecommendationRecord).ToArray());
    }

    private async Task<Result> ApplySingleAsync(BatchProposal proposal, string id, CancellationToken ct)
    {
        return proposal.EntityType switch
        {
            DirectoryEntityType.Item => await ApplyItemBatchAsync(proposal, id, ct),
            DirectoryEntityType.Category => await ApplyCategoryBatchAsync(proposal, id, ct),
            DirectoryEntityType.Unit => await ApplyUnitBatchAsync(proposal, id, ct),
            _ => Result.Failure("Неизвестный тип сущности batch-операции.", "directory_batch_unknown_entity")
        };
    }

    private async Task<Result> ApplyCreateBatchAsync(BatchProposal proposal, CancellationToken ct)
    {
        foreach (var row in proposal.DraftRows)
        {
            var parts = SplitDraftRow(row);
            switch (proposal.EntityType)
            {
                case DirectoryEntityType.Item:
                {
                    var saveResult = await SaveItemAsync(new DirectoryItem
                    {
                        Name = parts.ElementAtOrDefault(0) ?? string.Empty,
                        Sku = parts.ElementAtOrDefault(1),
                        CategoryName = parts.ElementAtOrDefault(2),
                        UnitName = parts.ElementAtOrDefault(3),
                        Description = parts.ElementAtOrDefault(4)
                    }, ct);
                    if (!saveResult.IsSuccess)
                    {
                        return Result.Failure(saveResult.Error ?? $"Не удалось создать позицию из строки: {row}", saveResult.ErrorCode);
                    }

                    break;
                }
                case DirectoryEntityType.Category:
                {
                    var saveResult = await SaveCategoryAsync(new DirectoryCategory
                    {
                        Name = parts.ElementAtOrDefault(0) ?? string.Empty,
                        ParentName = parts.ElementAtOrDefault(1),
                        Code = parts.ElementAtOrDefault(2)
                    }, ct);
                    if (!saveResult.IsSuccess)
                    {
                        return Result.Failure(saveResult.Error ?? $"Не удалось создать категорию из строки: {row}", saveResult.ErrorCode);
                    }

                    break;
                }
                case DirectoryEntityType.Unit:
                {
                    var sortOrder = 0;
                    _ = int.TryParse(parts.ElementAtOrDefault(2), out sortOrder);
                    var saveResult = await SaveUnitAsync(new DirectoryUnit
                    {
                        Name = parts.ElementAtOrDefault(0) ?? string.Empty,
                        Symbol = parts.ElementAtOrDefault(1),
                        SortOrder = sortOrder
                    }, ct);
                    if (!saveResult.IsSuccess)
                    {
                        return Result.Failure(saveResult.Error ?? $"Не удалось создать единицу измерения из строки: {row}", saveResult.ErrorCode);
                    }

                    break;
                }
            }
        }

        return Result.Success();
    }

    private async Task<Result> ApplyItemBatchAsync(BatchProposal proposal, string id, CancellationToken ct)
    {
        var existing = await _cache.GetItemByIdAsync(id, ct);
        if (existing is null)
        {
            return Result.Failure("Позиция batch не найдена.", "directory_item_not_found");
        }

        switch (proposal.PlannedAction)
        {
            case BatchActionType.Deactivate:
                return await DeactivateItemAsync(id, ct);
            case BatchActionType.DeleteInactive:
            {
                var delete = await DeleteInactiveItemsAsync([id], ct);
                return delete.IsSuccess ? Result.Success() : Result.Failure(delete.Error ?? "Не удалось удалить неактивную позицию.", delete.ErrorCode);
            }
            case BatchActionType.Update:
            {
                ApplyItemFieldUpdates(existing, proposal.FieldUpdates);
                var save = await SaveItemAsync(existing, ct);
                return save.IsSuccess ? Result.Success() : Result.Failure(save.Error ?? "Не удалось обновить позицию batch-операцией.", save.ErrorCode);
            }
            case BatchActionType.Normalize:
            {
                existing.Name = existing.Name.Trim();
                existing.Sku = existing.Sku?.Trim().ToUpperInvariant();
                existing.Description = existing.Description?.Trim();
                var save = await SaveItemAsync(existing, ct);
                return save.IsSuccess ? Result.Success() : Result.Failure(save.Error ?? "Не удалось нормализовать позицию.", save.ErrorCode);
            }
            default:
                return Result.Failure("Действие batch не поддерживается для позиций.", "directory_batch_item_action_not_supported");
        }
    }

    private async Task<Result> ApplyCategoryBatchAsync(BatchProposal proposal, string id, CancellationToken ct)
    {
        var existing = await _cache.GetCategoryByIdAsync(id, ct);
        if (existing is null)
        {
            return Result.Failure("Категория batch не найдена.", "directory_category_not_found");
        }

        switch (proposal.PlannedAction)
        {
            case BatchActionType.Deactivate:
                return await DeactivateCategoryAsync(id, ct);
            case BatchActionType.DeleteInactive:
            {
                var delete = await DeleteInactiveCategoriesAsync([id], ct);
                return delete.IsSuccess ? Result.Success() : Result.Failure(delete.Error ?? "Не удалось удалить неактивную категорию.", delete.ErrorCode);
            }
            case BatchActionType.Reparent:
            case BatchActionType.Update:
            {
                ApplyCategoryFieldUpdates(existing, proposal.FieldUpdates);
                var save = await SaveCategoryAsync(existing, ct);
                return save.IsSuccess ? Result.Success() : Result.Failure(save.Error ?? "Не удалось обновить категорию batch-операцией.", save.ErrorCode);
            }
            case BatchActionType.Normalize:
            {
                existing.Name = existing.Name.Trim();
                existing.Code = existing.Code?.Trim().ToUpperInvariant();
                var save = await SaveCategoryAsync(existing, ct);
                return save.IsSuccess ? Result.Success() : Result.Failure(save.Error ?? "Не удалось нормализовать категорию.", save.ErrorCode);
            }
            default:
                return Result.Failure("Действие batch не поддерживается для категорий.", "directory_batch_category_action_not_supported");
        }
    }

    private async Task<Result> ApplyUnitBatchAsync(BatchProposal proposal, string id, CancellationToken ct)
    {
        var existing = await _cache.GetUnitByIdAsync(id, ct);
        if (existing is null)
        {
            return Result.Failure("Единица batch не найдена.", "directory_unit_not_found");
        }

        switch (proposal.PlannedAction)
        {
            case BatchActionType.Deactivate:
                return await DeactivateUnitAsync(id, ct);
            case BatchActionType.DeleteInactive:
            {
                var delete = await DeleteInactiveUnitsAsync([id], ct);
                return delete.IsSuccess ? Result.Success() : Result.Failure(delete.Error ?? "Не удалось удалить неактивную единицу.", delete.ErrorCode);
            }
            case BatchActionType.Update:
            case BatchActionType.Normalize:
            {
                ApplyUnitFieldUpdates(existing, proposal.FieldUpdates);
                if (proposal.PlannedAction == BatchActionType.Normalize)
                {
                    existing.Name = existing.Name.Trim();
                    existing.Symbol = existing.Symbol?.Trim().ToLowerInvariant();
                }

                var save = await SaveUnitAsync(existing, ct);
                return save.IsSuccess ? Result.Success() : Result.Failure(save.Error ?? "Не удалось обновить единицу batch-операцией.", save.ErrorCode);
            }
            default:
                return Result.Failure("Действие batch не поддерживается для единиц измерения.", "directory_batch_unit_action_not_supported");
        }
    }

    private async Task<Result<int>> DeleteInactiveAsync(DirectoryEntityType entityType, IReadOnlyList<string> ids, CancellationToken ct)
    {
        var contextResult = await GetServerContextAsync(requireMutation: true, ct);
        if (!contextResult.IsSuccess || contextResult.Value is null)
        {
            return Result<int>.Failure(contextResult.Error ?? "Серверный mutate-path недоступен.", contextResult.ErrorCode);
        }

        return entityType switch
        {
            DirectoryEntityType.Item => await DeleteInactiveItemsCoreAsync(contextResult.Value, ids, ct),
            DirectoryEntityType.Category => await DeleteInactiveCategoriesCoreAsync(contextResult.Value, ids, ct),
            DirectoryEntityType.Unit => await DeleteInactiveUnitsCoreAsync(contextResult.Value, ids, ct),
            _ => Result<int>.Failure("Неизвестный тип сущности для delete inactive.", "directory_delete_inactive_unknown_entity")
        };
    }

    private async Task<Result<int>> DeleteInactiveItemsCoreAsync(ServerDirectoryContext context, IReadOnlyList<string> ids, CancellationToken ct)
    {
        var targets = await _cache.GetInactiveItemsAsync(ids, ct);
        var deleted = 0;
        foreach (var item in targets)
        {
            var result = await _catalogAdminClient.DeleteItemAsync(context.BaseUrl, context.UserToken, item.Id, context.SiteId, ct);
            if (!result.IsSuccess)
            {
                return Result<int>.Failure(result.Error ?? $"Не удалось удалить позицию {item.Name}.", result.ErrorCode);
            }

            await _cache.DeleteItemAsync(item.Id, ct);
            deleted++;
        }

        return Result<int>.Success(deleted);
    }

    private async Task<Result<int>> DeleteInactiveCategoriesCoreAsync(ServerDirectoryContext context, IReadOnlyList<string> ids, CancellationToken ct)
    {
        var targets = await _cache.GetInactiveCategoriesAsync(ids, ct);
        var deleted = 0;
        foreach (var category in targets)
        {
            var result = await _catalogAdminClient.DeleteCategoryAsync(context.BaseUrl, context.UserToken, category.Id, context.SiteId, ct);
            if (!result.IsSuccess)
            {
                return Result<int>.Failure(result.Error ?? $"Не удалось удалить категорию {category.Name}.", result.ErrorCode);
            }

            await _cache.DeleteCategoryAsync(category.Id, ct);
            deleted++;
        }

        return Result<int>.Success(deleted);
    }

    private async Task<Result<int>> DeleteInactiveUnitsCoreAsync(ServerDirectoryContext context, IReadOnlyList<string> ids, CancellationToken ct)
    {
        var targets = await _cache.GetInactiveUnitsAsync(ids, ct);
        var deleted = 0;
        foreach (var unit in targets)
        {
            var result = await _catalogAdminClient.DeleteUnitAsync(context.BaseUrl, context.UserToken, unit.Id, context.SiteId, ct);
            if (!result.IsSuccess)
            {
                return Result<int>.Failure(result.Error ?? $"Не удалось удалить единицу измерения {unit.Name}.", result.ErrorCode);
            }

            await _cache.DeleteUnitAsync(unit.Id, ct);
            deleted++;
        }

        return Result<int>.Success(deleted);
    }

    private async Task<Result<ServerDirectoryContext>> GetServerContextAsync(bool requireMutation, CancellationToken ct)
    {
        var settings = await _settingsService.LoadAsync(ct);
        if (!settings.IsSuccess || settings.Value is null || string.IsNullOrWhiteSpace(settings.Value.SyncBaseUrl))
        {
            return Result<ServerDirectoryContext>.Failure(settings.Error ?? "Sync URL не настроен.", settings.ErrorCode ?? "directory_sync_url_missing");
        }

        var currentSession = _currentSessionService.CurrentSession;
        if (currentSession is null || currentSession.LocalUserId == Guid.Empty)
        {
            return Result<ServerDirectoryContext>.Failure("Нет активной локальной сессии.", "directory_session_missing");
        }

        var binding = await _localUserStore.GetBindingAsync(currentSession.LocalUserId, ct);
        if (!binding.IsSuccess || binding.Value is null || string.IsNullOrWhiteSpace(binding.Value.EncryptedSyncToken))
        {
            return Result<ServerDirectoryContext>.Failure(binding.Error ?? "У текущего пользователя не настроен sync token.", binding.ErrorCode ?? "directory_sync_token_missing");
        }

        var auth = await _authContextClient.GetAuthContextAsync(settings.Value.SyncBaseUrl, binding.Value.EncryptedSyncToken, ct);
        if (!auth.IsSuccess || auth.Value is null)
        {
            return Result<ServerDirectoryContext>.Failure(auth.Error ?? "Не удалось получить auth context для справочников.", auth.ErrorCode ?? "directory_auth_context_failed");
        }

        var role = auth.Value.Role?.Trim() ?? string.Empty;
        var canMutate = auth.Value.IsRoot || string.Equals(role, "chief_storekeeper", StringComparison.OrdinalIgnoreCase);
        var siteId = auth.Value.IsRoot ? null : auth.Value.DefaultSiteId;
        int? siteIdAsInt = int.TryParse(siteId, out var parsedSiteId) ? parsedSiteId : null;

        if (requireMutation && !canMutate)
        {
            return Result<ServerDirectoryContext>.Failure("Текущая роль не имеет прав на изменение справочников.", "directory_mutation_forbidden");
        }

        if (requireMutation && !auth.Value.IsRoot && string.IsNullOrWhiteSpace(siteId))
        {
            return Result<ServerDirectoryContext>.Failure("Для chief_storekeeper отсутствует action site id в auth/context.", "directory_site_context_missing");
        }

        return Result<ServerDirectoryContext>.Success(new ServerDirectoryContext(
            settings.Value.SyncBaseUrl,
            binding.Value.EncryptedSyncToken,
            siteId,
            siteIdAsInt,
            canMutate,
            auth.Value.IsRoot,
            role,
            auth.Value.DefaultSiteName));
    }

    private async Task<Result<DirectorySnapshot>> LoadAdminSnapshotAsync(ServerDirectoryContext context, CancellationToken ct)
    {
        var items = await LoadPagedAsync(page => _catalogAdminClient.GetItemsAsync(context.BaseUrl, context.UserToken, true, true, page, SyncPageSize, context.SiteId, ct));
        if (!items.IsSuccess || items.Value is null)
        {
            return Result<DirectorySnapshot>.Failure(items.Error ?? "Не удалось синхронизировать items через admin API.", items.ErrorCode);
        }

        var categories = await LoadPagedAsync(page => _catalogAdminClient.GetCategoriesAsync(context.BaseUrl, context.UserToken, true, true, page, SyncPageSize, context.SiteId, ct));
        if (!categories.IsSuccess || categories.Value is null)
        {
            return Result<DirectorySnapshot>.Failure(categories.Error ?? "Не удалось синхронизировать categories через admin API.", categories.ErrorCode);
        }

        var units = await LoadPagedAsync(page => _catalogAdminClient.GetUnitsAsync(context.BaseUrl, context.UserToken, true, true, page, SyncPageSize, context.SiteId, ct));
        if (!units.IsSuccess || units.Value is null)
        {
            return Result<DirectorySnapshot>.Failure(units.Error ?? "Не удалось синхронизировать units через admin API.", units.ErrorCode);
        }

        return Result<DirectorySnapshot>.Success(new DirectorySnapshot(items.Value.Select(Map).ToArray(), categories.Value.Select(Map).ToArray(), units.Value.Select(Map).ToArray(), "catalog-admin"));
    }

    private async Task<Result<DirectorySnapshot>> LoadReadOnlySnapshotAsync(ServerDirectoryContext context, CancellationToken ct)
    {
        var items = await LoadPagedAsync(page => _catalogReadClient.GetItemsAsync(context.BaseUrl, context.UserToken, string.Empty, null, page, SyncPageSize, context.SiteIdAsInt, ct));
        if (!items.IsSuccess || items.Value is null)
        {
            return Result<DirectorySnapshot>.Failure(items.Error ?? "Не удалось синхронизировать items через read API.", items.ErrorCode);
        }

        var categories = await LoadPagedAsync(page => _catalogReadClient.GetCategoriesAsync(context.BaseUrl, context.UserToken, string.Empty, null, page, SyncPageSize, context.SiteIdAsInt, ct));
        if (!categories.IsSuccess || categories.Value is null)
        {
            return Result<DirectorySnapshot>.Failure(categories.Error ?? "Не удалось синхронизировать categories через read API.", categories.ErrorCode);
        }

        var units = await _catalogReadClient.GetUnitsAsync(context.BaseUrl, context.UserToken, null, SyncPageSize, context.SiteIdAsInt, ct);
        if (!units.IsSuccess || units.Value is null)
        {
            return Result<DirectorySnapshot>.Failure(units.Error ?? "Не удалось синхронизировать units через read API.", units.ErrorCode);
        }

        return Result<DirectorySnapshot>.Success(new DirectorySnapshot(items.Value.Select(Map).ToArray(), categories.Value.Select(Map).ToArray(), units.Value.Select(Map).ToArray(), "catalog-read"));
    }

    private async Task<Result<IReadOnlyList<T>>> LoadPagedAsync<T>(Func<int, Task<Result<IReadOnlyList<T>>>> pageLoader)
    {
        var page = 1;
        var collected = new List<T>();
        while (true)
        {
            var chunk = await pageLoader(page);
            if (!chunk.IsSuccess || chunk.Value is null)
            {
                return Result<IReadOnlyList<T>>.Failure(chunk.Error ?? $"Не удалось загрузить страницу {page}.", chunk.ErrorCode);
            }

            collected.AddRange(chunk.Value);
            if (chunk.Value.Count < SyncPageSize)
            {
                break;
            }

            page++;
        }

        return Result<IReadOnlyList<T>>.Success(collected);
    }

    private async Task<Result<DirectoryCategory?>> ResolveCategoryAsync(string? categoryId, string? categoryName, CancellationToken ct, bool allowEmpty = true)
    {
        if (!string.IsNullOrWhiteSpace(categoryId))
        {
            var byId = await _cache.GetCategoryByIdAsync(categoryId.Trim(), ct);
            if (byId is not null)
            {
                return Result<DirectoryCategory?>.Success(byId);
            }
        }

        if (!string.IsNullOrWhiteSpace(categoryName))
        {
            var categories = await _cache.GetAllCategoriesAsync(null, ct);
            var byName = categories.FirstOrDefault(category => string.Equals(category.Name, categoryName.Trim(), StringComparison.OrdinalIgnoreCase));
            if (byName is not null)
            {
                return Result<DirectoryCategory?>.Success(byName);
            }

            return Result<DirectoryCategory?>.Failure($"Категория '{categoryName}' не найдена в локальном кэше.", "directory_category_resolution_failed");
        }

        return allowEmpty
            ? Result<DirectoryCategory?>.Success(null)
            : Result<DirectoryCategory?>.Failure("Категория обязательна.", "directory_category_required");
    }

    private async Task<Result<DirectoryUnit?>> ResolveUnitAsync(string? unitId, string? unitName, CancellationToken ct, bool required)
    {
        if (!string.IsNullOrWhiteSpace(unitId))
        {
            var byId = await _cache.GetUnitByIdAsync(unitId.Trim(), ct);
            if (byId is not null)
            {
                return Result<DirectoryUnit?>.Success(byId);
            }
        }

        if (!string.IsNullOrWhiteSpace(unitName))
        {
            var units = await _cache.GetAllUnitsAsync(null, ct);
            var byName = units.FirstOrDefault(unit => string.Equals(unit.Name, unitName.Trim(), StringComparison.OrdinalIgnoreCase) || string.Equals(unit.Symbol, unitName.Trim(), StringComparison.OrdinalIgnoreCase));
            if (byName is not null)
            {
                return Result<DirectoryUnit?>.Success(byName);
            }

            return Result<DirectoryUnit?>.Failure($"Единица '{unitName}' не найдена в локальном кэше.", "directory_unit_resolution_failed");
        }

        return required
            ? Result<DirectoryUnit?>.Failure("Единица измерения обязательна.", "directory_unit_required")
            : Result<DirectoryUnit?>.Success(null);
    }

    private async Task<DirectoryAuditDataBundle> BuildAuditBundleAsync(DirectoryRecommendationQuery query, CancellationToken ct)
    {
        var items = await _cache.GetAllItemsAsync(true, ct);
        var categories = await _cache.GetAllCategoriesAsync(true, ct);
        var units = await _cache.GetAllUnitsAsync(true, ct);

        if (!string.IsNullOrWhiteSpace(query.SearchHint))
        {
            var needle = query.SearchHint.Trim();
            items = items.Where(item => item.Name.Contains(needle, StringComparison.OrdinalIgnoreCase) || (item.Sku ?? string.Empty).Contains(needle, StringComparison.OrdinalIgnoreCase)).ToArray();
            categories = categories.Where(category => category.Name.Contains(needle, StringComparison.OrdinalIgnoreCase)).ToArray();
            units = units.Where(unit => unit.Name.Contains(needle, StringComparison.OrdinalIgnoreCase) || (unit.Symbol ?? string.Empty).Contains(needle, StringComparison.OrdinalIgnoreCase)).ToArray();
        }

        if (query.CategoryId.HasValue)
        {
            var categoryId = query.CategoryId.Value.ToString();
            items = items.Where(item => string.Equals(item.CategoryId, categoryId, StringComparison.OrdinalIgnoreCase)).ToArray();
            categories = categories.Where(category => string.Equals(category.Id, categoryId, StringComparison.OrdinalIgnoreCase) || string.Equals(category.ParentId, categoryId, StringComparison.OrdinalIgnoreCase)).ToArray();
        }

        return new DirectoryAuditDataBundle
        {
            AuthContext = BuildNormalizedAuthContext(),
            Items = items.Take(query.MaxItemsToInspect).Select(item => new NormalizedItemResult
            {
                Id = item.Id,
                Name = item.Name,
                Sku = item.Sku,
                CategoryName = item.CategoryName,
                UnitName = item.UnitName,
                IsActive = item.IsActive
            }).ToArray(),
            Categories = categories.Take(query.MaxItemsToInspect).Select(category => new NormalizedCategoryResult
            {
                Id = category.Id,
                Name = category.Name,
                ParentName = category.ParentName,
                IsActive = category.IsActive
            }).ToArray(),
            Units = units.Take(query.MaxItemsToInspect).Select(unit => new NormalizedUnitResult
            {
                Id = unit.Id,
                Name = unit.Name,
                Symbol = unit.Symbol,
                IsActive = unit.IsActive
            }).ToArray(),
            RawMetadata = new Dictionary<string, object?>
            {
                ["goal"] = query.UserGoal,
                ["search_hint"] = query.SearchHint,
                ["source"] = "persistent-cache"
            }
        };
    }

    private NormalizedAuthContextResult? BuildNormalizedAuthContext()
    {
        var session = _currentSessionService.CurrentSession;
        if (session is null)
        {
            return null;
        }

        return new NormalizedAuthContextResult
        {
            Username = session.Username,
            Role = session.Role ?? string.Empty,
            IsRoot = session.IsRoot,
            DefaultSiteName = session.SiteContextSummary,
            AvailableSiteNames = string.IsNullOrWhiteSpace(session.SiteContextSummary) ? Array.Empty<string>() : [session.SiteContextSummary]
        };
    }

    private async Task<Result<IReadOnlyList<ParsedCreateRow>>> ParseCreateRowsAsync(BatchProposal proposal, CancellationToken ct)
    {
        var rows = new List<ParsedCreateRow>();
        foreach (var row in proposal.DraftRows)
        {
            if (string.IsNullOrWhiteSpace(row))
            {
                continue;
            }

            var parts = SplitDraftRow(row);
            var preview = proposal.EntityType switch
            {
                DirectoryEntityType.Item => await BuildItemCreatePreviewAsync(parts, ct),
                DirectoryEntityType.Category => await BuildCategoryCreatePreviewAsync(parts, ct),
                DirectoryEntityType.Unit => await BuildUnitCreatePreviewAsync(parts),
                _ => new ParsedCreateRow(new BatchPreviewRow { EntityLabel = row, PlannedChange = "create", ValidationIssue = "Неизвестный тип сущности." })
            };
            rows.Add(preview);
        }

        return Result<IReadOnlyList<ParsedCreateRow>>.Success(rows);
    }

    private async Task<ParsedCreateRow> BuildItemCreatePreviewAsync(string[] parts, CancellationToken ct)
    {
        var name = parts.ElementAtOrDefault(0) ?? string.Empty;
        var categoryResolution = await ResolveCategoryAsync(null, parts.ElementAtOrDefault(2), ct, allowEmpty: true);
        var unitResolution = await ResolveUnitAsync(null, parts.ElementAtOrDefault(3), ct, required: true);
        return new ParsedCreateRow(new BatchPreviewRow
        {
            EntityLabel = name,
            PlannedChange = "create item",
            Warning = string.IsNullOrWhiteSpace(parts.ElementAtOrDefault(2)) ? "Позиция будет создана без категории." : null,
            ValidationIssue = string.IsNullOrWhiteSpace(name)
                ? "Для create item требуется имя в первой колонке."
                : (!categoryResolution.IsSuccess ? categoryResolution.Error : !unitResolution.IsSuccess ? unitResolution.Error : null)
        });
    }

    private async Task<ParsedCreateRow> BuildCategoryCreatePreviewAsync(string[] parts, CancellationToken ct)
    {
        var name = parts.ElementAtOrDefault(0) ?? string.Empty;
        var parentResolution = await ResolveCategoryAsync(null, parts.ElementAtOrDefault(1), ct, allowEmpty: true);
        return new ParsedCreateRow(new BatchPreviewRow
        {
            EntityLabel = name,
            PlannedChange = "create category",
            ValidationIssue = string.IsNullOrWhiteSpace(name)
                ? "Для create category требуется имя в первой колонке."
                : (!parentResolution.IsSuccess ? parentResolution.Error : null)
        });
    }

    private Task<ParsedCreateRow> BuildUnitCreatePreviewAsync(string[] parts)
    {
        var name = parts.ElementAtOrDefault(0) ?? string.Empty;
        var sortOrderValid = string.IsNullOrWhiteSpace(parts.ElementAtOrDefault(2)) || int.TryParse(parts.ElementAtOrDefault(2), out _);
        return Task.FromResult(new ParsedCreateRow(new BatchPreviewRow
        {
            EntityLabel = name,
            PlannedChange = "create unit",
            ValidationIssue = string.IsNullOrWhiteSpace(name)
                ? "Для create unit требуется имя в первой колонке."
                : !sortOrderValid ? "Sort order должен быть числом." : null
        }));
    }

    private async Task<BatchPreviewRow> BuildMutationPreviewRowAsync(BatchProposal proposal, string id, CancellationToken ct)
    {
        var state = proposal.EntityType switch
        {
            DirectoryEntityType.Item => await BuildItemMutationPreviewAsync(proposal, id, ct),
            DirectoryEntityType.Category => await BuildCategoryMutationPreviewAsync(proposal, id, ct),
            DirectoryEntityType.Unit => await BuildUnitMutationPreviewAsync(proposal, id, ct),
            _ => (id, (string?)null, "Неизвестный тип сущности.")
        };

        return new BatchPreviewRow
        {
            EntityId = id,
            EntityLabel = state.Item1,
            PlannedChange = proposal.PlannedAction.ToString(),
            Warning = state.Item2,
            ValidationIssue = state.Item3
        };
    }

    private async Task<(string, string?, string?)> BuildItemMutationPreviewAsync(BatchProposal proposal, string id, CancellationToken ct)
    {
        var item = await _cache.GetItemByIdAsync(id, ct);
        if (item is null)
        {
            return (id, null, "Позиция не найдена в локальном кэше.");
        }

        if (proposal.PlannedAction == BatchActionType.DeleteInactive && item.IsActive)
        {
            return (item.Name, null, "Нельзя удалить активную позицию.");
        }

        if (proposal.PlannedAction == BatchActionType.Update && proposal.FieldUpdates.Count == 0)
        {
            return (item.Name, null, "Для update не заданы field updates.");
        }

        if (proposal.PlannedAction == BatchActionType.Update && proposal.FieldUpdates.TryGetValue("unit_name", out var unitName) && !string.IsNullOrWhiteSpace(unitName))
        {
            var resolution = await ResolveUnitAsync(null, unitName, ct, required: true);
            if (!resolution.IsSuccess)
            {
                return (item.Name, null, resolution.Error);
            }
        }

        if (proposal.PlannedAction == BatchActionType.Update && proposal.FieldUpdates.TryGetValue("category_name", out var categoryName) && !string.IsNullOrWhiteSpace(categoryName))
        {
            var resolution = await ResolveCategoryAsync(null, categoryName, ct, allowEmpty: true);
            if (!resolution.IsSuccess)
            {
                return (item.Name, null, resolution.Error);
            }
        }

        return (item.Name, item.IsActive ? null : "Позиция уже неактивна.", null);
    }

    private async Task<(string, string?, string?)> BuildCategoryMutationPreviewAsync(BatchProposal proposal, string id, CancellationToken ct)
    {
        var category = await _cache.GetCategoryByIdAsync(id, ct);
        if (category is null)
        {
            return (id, null, "Категория не найдена в локальном кэше.");
        }

        if (proposal.PlannedAction == BatchActionType.DeleteInactive && category.IsActive)
        {
            return (category.Name, null, "Нельзя удалить активную категорию.");
        }

        if (proposal.PlannedAction is BatchActionType.Update or BatchActionType.Reparent)
        {
            var parentName = proposal.FieldUpdates.TryGetValue("parent_name", out var value) ? value : proposal.FieldUpdates.TryGetValue("parent_id", out var parentId) ? parentId : null;
            if (!string.IsNullOrWhiteSpace(parentName))
            {
                var resolution = await ResolveCategoryAsync(null, parentName, ct, allowEmpty: true);
                if (!resolution.IsSuccess)
                {
                    return (category.Name, null, resolution.Error);
                }

                if (string.Equals(resolution.Value?.Id, category.Id, StringComparison.OrdinalIgnoreCase))
                {
                    return (category.Name, null, "Категория не может быть родителем самой себе.");
                }
            }
        }

        return (category.Name, category.IsActive ? null : "Категория уже неактивна.", null);
    }

    private async Task<(string, string?, string?)> BuildUnitMutationPreviewAsync(BatchProposal proposal, string id, CancellationToken ct)
    {
        var unit = await _cache.GetUnitByIdAsync(id, ct);
        if (unit is null)
        {
            return (id, null, "Единица измерения не найдена в локальном кэше.");
        }

        if (proposal.PlannedAction == BatchActionType.DeleteInactive && unit.IsActive)
        {
            return (unit.Name, null, "Нельзя удалить активную единицу измерения.");
        }

        if (proposal.PlannedAction == BatchActionType.Update && proposal.FieldUpdates.TryGetValue("sort_order", out var sortOrder) && !string.IsNullOrWhiteSpace(sortOrder) && !int.TryParse(sortOrder, out _))
        {
            return (unit.Name, null, "Sort order должен быть числом.");
        }

        return (unit.Name, unit.IsActive ? null : "Единица уже неактивна.", null);
    }

    private static void ApplyItemFieldUpdates(DirectoryItem item, IReadOnlyDictionary<string, string?> fieldUpdates)
    {
        foreach (var pair in fieldUpdates)
        {
            switch (pair.Key.Trim().ToLowerInvariant())
            {
                case "name": item.Name = pair.Value ?? item.Name; break;
                case "sku": item.Sku = pair.Value; break;
                case "description": item.Description = pair.Value; break;
                case "category_name":
                case "category_id": item.CategoryId = null; item.CategoryName = pair.Value; break;
                case "unit_name":
                case "unit_id": item.UnitId = null; item.UnitName = pair.Value; break;
                case "is_active": if (bool.TryParse(pair.Value, out var isActive)) item.IsActive = isActive; break;
            }
        }
    }

    private static void ApplyCategoryFieldUpdates(DirectoryCategory category, IReadOnlyDictionary<string, string?> fieldUpdates)
    {
        foreach (var pair in fieldUpdates)
        {
            switch (pair.Key.Trim().ToLowerInvariant())
            {
                case "name": category.Name = pair.Value ?? category.Name; break;
                case "code": category.Code = pair.Value; break;
                case "parent_name":
                case "parent_id": category.ParentId = null; category.ParentName = pair.Value; break;
                case "sort_order": if (int.TryParse(pair.Value, out var sortOrder)) category.SortOrder = sortOrder; break;
                case "is_active": if (bool.TryParse(pair.Value, out var isActive)) category.IsActive = isActive; break;
            }
        }
    }

    private static void ApplyUnitFieldUpdates(DirectoryUnit unit, IReadOnlyDictionary<string, string?> fieldUpdates)
    {
        foreach (var pair in fieldUpdates)
        {
            switch (pair.Key.Trim().ToLowerInvariant())
            {
                case "name": unit.Name = pair.Value ?? unit.Name; break;
                case "symbol": unit.Symbol = pair.Value; break;
                case "sort_order": if (int.TryParse(pair.Value, out var sortOrder)) unit.SortOrder = sortOrder; break;
                case "is_active": if (bool.TryParse(pair.Value, out var isActive)) unit.IsActive = isActive; break;
            }
        }
    }

    private static DirectoryItem MergeItem(DirectoryItem? existing, DirectoryItem incoming) => new()
    {
        Id = NullIfWhiteSpace(incoming.Id) ?? existing?.Id ?? string.Empty,
        Name = NullIfWhiteSpace(incoming.Name) ?? existing?.Name ?? string.Empty,
        Sku = NullIfWhiteSpace(incoming.Sku) ?? existing?.Sku,
        Description = NullIfWhiteSpace(incoming.Description) ?? existing?.Description,
        CategoryId = NullIfWhiteSpace(incoming.CategoryId) ?? existing?.CategoryId,
        CategoryName = NullIfWhiteSpace(incoming.CategoryName) ?? existing?.CategoryName,
        UnitId = NullIfWhiteSpace(incoming.UnitId) ?? existing?.UnitId,
        UnitName = NullIfWhiteSpace(incoming.UnitName) ?? existing?.UnitName,
        IsActive = incoming.IsActive,
        IsDeleted = existing?.IsDeleted ?? incoming.IsDeleted
    };

    private static DirectoryCategory MergeCategory(DirectoryCategory? existing, DirectoryCategory incoming) => new()
    {
        Id = NullIfWhiteSpace(incoming.Id) ?? existing?.Id ?? string.Empty,
        Name = NullIfWhiteSpace(incoming.Name) ?? existing?.Name ?? string.Empty,
        Code = NullIfWhiteSpace(incoming.Code) ?? existing?.Code,
        ParentId = NullIfWhiteSpace(incoming.ParentId) ?? existing?.ParentId,
        ParentName = NullIfWhiteSpace(incoming.ParentName) ?? existing?.ParentName,
        SortOrder = incoming.SortOrder != 0 ? incoming.SortOrder : existing?.SortOrder ?? 0,
        IsActive = incoming.IsActive,
        IsDeleted = existing?.IsDeleted ?? incoming.IsDeleted
    };

    private static DirectoryUnit MergeUnit(DirectoryUnit? existing, DirectoryUnit incoming) => new()
    {
        Id = NullIfWhiteSpace(incoming.Id) ?? existing?.Id ?? string.Empty,
        Name = NullIfWhiteSpace(incoming.Name) ?? existing?.Name ?? string.Empty,
        Symbol = NullIfWhiteSpace(incoming.Symbol) ?? existing?.Symbol,
        SortOrder = incoming.SortOrder != 0 ? incoming.SortOrder : existing?.SortOrder ?? 0,
        IsActive = incoming.IsActive,
        IsDeleted = existing?.IsDeleted ?? incoming.IsDeleted
    };

    private static DirectoryItem Map(CatalogItemResponse response) => new()
    {
        Id = response.Id,
        Name = response.Name,
        Sku = response.Sku,
        Description = response.Description,
        CategoryId = response.CategoryId,
        CategoryName = response.CategoryName,
        UnitId = response.UnitId,
        UnitName = response.UnitName,
        IsActive = response.IsActive,
        IsDeleted = response.IsDeleted
    };

    private static DirectoryCategory Map(CategoryResponse response) => new()
    {
        Id = response.Id,
        Name = response.Name,
        Code = response.Code,
        ParentId = response.ParentId,
        ParentName = response.ParentName,
        SortOrder = response.SortOrder,
        IsActive = response.IsActive,
        IsDeleted = response.IsDeleted
    };

    private static DirectoryUnit Map(UnitResponse response) => new()
    {
        Id = response.Id,
        Name = response.Name,
        Symbol = response.Symbol,
        SortOrder = response.SortOrder,
        IsActive = response.IsActive,
        IsDeleted = response.IsDeleted
    };

    private static RecommendationItem MapFinding(Domain.AuditResults.DirectoryAuditFinding finding)
    {
        var type = finding.Type switch
        {
            Domain.Audit.DirectoryAuditFindingType.PossibleDuplicateCategory or Domain.Audit.DirectoryAuditFindingType.WeakCategoryStructure => DirectoryEntityType.Category,
            Domain.Audit.DirectoryAuditFindingType.PossibleDuplicateUnit => DirectoryEntityType.Unit,
            _ => DirectoryEntityType.Item
        };

        return new RecommendationItem
        {
            Id = finding.Id,
            ProblemType = finding.Type.ToString(),
            EntityType = type,
            CandidateEntityIds = finding.RelatedEntityIds,
            Title = finding.Title,
            Summary = finding.Description,
            Reason = string.Join(Environment.NewLine, finding.EvidenceLines),
            Confidence = finding.Confidence.ToString().ToLowerInvariant(),
            RecommendedAction = string.Join(" ", finding.Recommendations),
            ManualActionsAvailable = ["Открыть", "Добавить в batch", "Отклонить"],
            CanAddToBatch = finding.RelatedEntityIds.Count > 0
        };
    }

    private static WarehouseAIWorkstation.Domain.Sync.Recommendation ToRecommendationRecord(RecommendationItem item) => new()
    {
        Id = item.Id,
        Content = JsonSerializer.Serialize(item, RecommendationJson),
        Status = item.Status.ToString(),
        Source = "directory-workspace",
        CreatedAt = DateTime.UtcNow,
        ItemId = item.EntityType == DirectoryEntityType.Item ? item.CandidateEntityIds.FirstOrDefault() : null,
        CategoryId = item.EntityType == DirectoryEntityType.Category ? item.CandidateEntityIds.FirstOrDefault() : null,
        OperationContext = item.ProblemType
    };

    private static RecommendationItem FromRecommendationRecord(WarehouseAIWorkstation.Domain.Sync.Recommendation record)
    {
        RecommendationItem? parsed = null;
        try { parsed = JsonSerializer.Deserialize<RecommendationItem>(record.Content, RecommendationJson); } catch { }
        parsed ??= new RecommendationItem { Id = record.Id, Title = record.Content, Summary = record.OperationContext ?? string.Empty };
        parsed.Id = record.Id;
        if (Enum.TryParse<RecommendationStatus>(record.Status, true, out var status)) parsed.Status = status;
        return parsed;
    }

    private static DirectoryItem WithItemFlags(DirectoryItem item) { item.AiFlags = BuildFlags(string.IsNullOrWhiteSpace(item.CategoryName) ? "без категории" : null, string.IsNullOrWhiteSpace(item.UnitName) ? "без ед. изм." : null, string.IsNullOrWhiteSpace(item.Sku) || item.Sku.Length < 3 ? "подозрительный SKU" : null, !item.IsActive ? "неактивна" : null); return item; }
    private static DirectoryCategory WithCategoryFlags(DirectoryCategory category) { category.AiFlags = BuildFlags(category.Name.Length < 4 ? "слишком общее имя" : null, !category.IsActive ? "неактивна" : null); return category; }
    private static DirectoryUnit WithUnitFlags(DirectoryUnit unit) { unit.AiFlags = BuildFlags(string.IsNullOrWhiteSpace(unit.Symbol) ? "без символа" : null, !unit.IsActive ? "неактивна" : null); return unit; }
    private static IReadOnlyList<string> BuildFlags(params string?[] values) => values.Where(static value => !string.IsNullOrWhiteSpace(value)).Cast<string>().ToArray();
    private static string[] SplitDraftRow(string row) => row.Split('|', StringSplitOptions.TrimEntries);
    private static string? NullIfWhiteSpace(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static string BuildRecommendationSummary(DirectoryAuditDataBundle bundle, IReadOnlyList<RecommendationItem> items) => $"Найдено {items.Count} рекомендаций по справочникам. Items={bundle.Items.Count}, Categories={bundle.Categories.Count}, Units={bundle.Units.Count}.";

    private sealed record ServerDirectoryContext(string BaseUrl, string UserToken, string? SiteId, int? SiteIdAsInt, bool CanMutate, bool IsRoot, string Role, string? DefaultSiteName);
    private sealed record DirectorySnapshot(IReadOnlyList<DirectoryItem> Items, IReadOnlyList<DirectoryCategory> Categories, IReadOnlyList<DirectoryUnit> Units, string Source);
    private sealed record ParsedCreateRow(BatchPreviewRow PreviewRow);
}

