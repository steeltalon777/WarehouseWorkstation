using Microsoft.Extensions.Logging;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Domain.Audit;
using WarehouseAIWorkstation.Domain.AuditResults;
using WarehouseAIWorkstation.Domain.Directory;
using WarehouseAIWorkstation.Domain.ToolResults;
using WarehouseAIWorkstation.Domain.Tools;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Application.Services;

public sealed class DirectoryWorkspaceService : IItemsDirectoryService, ICategoriesDirectoryService, IUnitsDirectoryService, IBatchDirectoryService, IRecommendationService
{
    private readonly IToolExecutor _tools;
    private readonly IDirectoryAuditService _audit;
    private readonly ILogger<DirectoryWorkspaceService> _logger;
    private readonly SemaphoreSlim _sync = new(1, 1);
    private bool _loaded;
    private readonly List<DirectoryItem> _items = [];
    private readonly List<DirectoryCategory> _categories = [];
    private readonly List<DirectoryUnit> _units = [];
    private readonly List<RecommendationItem> _recommendations = [];

    public DirectoryWorkspaceService(IToolExecutor tools, IDirectoryAuditService audit, ILogger<DirectoryWorkspaceService> logger)
    {
        _tools = tools;
        _audit = audit;
        _logger = logger;
    }

    public async Task<Result<IReadOnlyList<DirectoryItem>>> GetItemsAsync(string? searchName, string? searchSku, string? categoryId, bool? isActive, int page, int pageSize, CancellationToken ct = default)
    {
        await EnsureLoadedAsync(ct);
        return await QueryAsync(_items, page, pageSize, ct, item =>
            (string.IsNullOrWhiteSpace(searchName) || item.Name.Contains(searchName, StringComparison.OrdinalIgnoreCase)) &&
            (string.IsNullOrWhiteSpace(searchSku) || (item.Sku ?? string.Empty).Contains(searchSku, StringComparison.OrdinalIgnoreCase)) &&
            (string.IsNullOrWhiteSpace(categoryId) || string.Equals(item.CategoryId, categoryId, StringComparison.OrdinalIgnoreCase)) &&
            (!isActive.HasValue || item.IsActive == isActive.Value),
            item => item.Name,
            Clone);
    }

    public async Task<Result<DirectoryItem>> SaveItemAsync(DirectoryItem item, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(item.Name))
        {
            return Result<DirectoryItem>.Failure("Название ТМЦ обязательно.", "directory_item_name_required");
        }

        await EnsureLoadedAsync(ct);
        await _sync.WaitAsync(ct);
        try
        {
            var entity = _items.FirstOrDefault(x => x.Id.Equals(item.Id, StringComparison.OrdinalIgnoreCase));
            if (entity is null)
            {
                entity = Clone(item);
                entity.Id = string.IsNullOrWhiteSpace(entity.Id) ? $"item_{Guid.NewGuid():N}" : entity.Id;
                _items.Add(entity);
            }
            else
            {
                entity.Name = item.Name.Trim();
                entity.Sku = item.Sku?.Trim();
                entity.CategoryId = item.CategoryId;
                entity.CategoryName = ResolveCategoryName(item.CategoryId) ?? item.CategoryName;
                entity.UnitId = item.UnitId;
                entity.UnitName = ResolveUnitName(item.UnitId) ?? item.UnitName;
                entity.IsActive = item.IsActive;
            }

            entity.AiFlags = BuildItemFlags(entity);
            return Result<DirectoryItem>.Success(Clone(entity));
        }
        finally { _sync.Release(); }
    }

    public Task<Result> DeactivateItemAsync(string itemId, CancellationToken ct = default) => SetActiveAsync(_items, itemId, false, "ТМЦ не найдена.", "directory_item_not_found", ct);
    public Task<Result<int>> DeleteInactiveItemsAsync(IReadOnlyList<string> itemIds, CancellationToken ct = default) => DeleteInactiveAsync(_items, itemIds, ct);

    public async Task<Result<IReadOnlyList<DirectoryCategory>>> GetCategoriesAsync(string? search, string? parentId, bool? isActive, int page, int pageSize, CancellationToken ct = default)
    {
        await EnsureLoadedAsync(ct);
        return await QueryAsync(_categories, page, pageSize, ct, category =>
            (string.IsNullOrWhiteSpace(search) || category.Name.Contains(search, StringComparison.OrdinalIgnoreCase)) &&
            (string.IsNullOrWhiteSpace(parentId) || string.Equals(category.ParentId, parentId, StringComparison.OrdinalIgnoreCase)) &&
            (!isActive.HasValue || category.IsActive == isActive.Value),
            category => category.Name,
            Clone);
    }

    public async Task<Result<DirectoryCategory>> SaveCategoryAsync(DirectoryCategory category, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(category.Name))
        {
            return Result<DirectoryCategory>.Failure("Название категории обязательно.", "directory_category_name_required");
        }

        await EnsureLoadedAsync(ct);
        await _sync.WaitAsync(ct);
        try
        {
            var entity = _categories.FirstOrDefault(x => x.Id.Equals(category.Id, StringComparison.OrdinalIgnoreCase));
            if (entity is null)
            {
                entity = Clone(category);
                entity.Id = string.IsNullOrWhiteSpace(entity.Id) ? $"cat_{Guid.NewGuid():N}" : entity.Id;
                _categories.Add(entity);
            }
            else
            {
                entity.Name = category.Name.Trim();
                entity.ParentId = category.ParentId;
                entity.ParentName = ResolveCategoryName(category.ParentId);
                entity.IsActive = category.IsActive;
            }

            entity.AiFlags = BuildCategoryFlags(entity);
            return Result<DirectoryCategory>.Success(Clone(entity));
        }
        finally { _sync.Release(); }
    }

    public Task<Result> DeactivateCategoryAsync(string categoryId, CancellationToken ct = default) => SetActiveAsync(_categories, categoryId, false, "Категория не найдена.", "directory_category_not_found", ct);
    public Task<Result<int>> DeleteInactiveCategoriesAsync(IReadOnlyList<string> categoryIds, CancellationToken ct = default) => DeleteInactiveAsync(_categories, categoryIds, ct);

    public async Task<Result<IReadOnlyList<DirectoryUnit>>> GetUnitsAsync(string? searchName, string? searchSymbol, bool? isActive, int page, int pageSize, CancellationToken ct = default)
    {
        await EnsureLoadedAsync(ct);
        return await QueryAsync(_units, page, pageSize, ct, unit =>
            (string.IsNullOrWhiteSpace(searchName) || unit.Name.Contains(searchName, StringComparison.OrdinalIgnoreCase)) &&
            (string.IsNullOrWhiteSpace(searchSymbol) || (unit.Symbol ?? string.Empty).Contains(searchSymbol, StringComparison.OrdinalIgnoreCase)) &&
            (!isActive.HasValue || unit.IsActive == isActive.Value),
            unit => unit.Name,
            Clone);
    }

    public async Task<Result<DirectoryUnit>> SaveUnitAsync(DirectoryUnit unit, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(unit.Name))
        {
            return Result<DirectoryUnit>.Failure("Название единицы обязательно.", "directory_unit_name_required");
        }

        await EnsureLoadedAsync(ct);
        await _sync.WaitAsync(ct);
        try
        {
            var entity = _units.FirstOrDefault(x => x.Id.Equals(unit.Id, StringComparison.OrdinalIgnoreCase));
            if (entity is null)
            {
                entity = Clone(unit);
                entity.Id = string.IsNullOrWhiteSpace(entity.Id) ? $"unit_{Guid.NewGuid():N}" : entity.Id;
                _units.Add(entity);
            }
            else
            {
                entity.Name = unit.Name.Trim();
                entity.Symbol = unit.Symbol?.Trim();
                entity.SortOrder = unit.SortOrder;
                entity.IsActive = unit.IsActive;
            }

            entity.AiFlags = BuildUnitFlags(entity);
            return Result<DirectoryUnit>.Success(Clone(entity));
        }
        finally { _sync.Release(); }
    }

    public Task<Result> DeactivateUnitAsync(string unitId, CancellationToken ct = default) => SetActiveAsync(_units, unitId, false, "Единица не найдена.", "directory_unit_not_found", ct);
    public Task<Result<int>> DeleteInactiveUnitsAsync(IReadOnlyList<string> unitIds, CancellationToken ct = default) => DeleteInactiveAsync(_units, unitIds, ct);

    public async Task<Result<BatchProposal>> BuildPreviewAsync(BatchProposal proposal, CancellationToken ct = default)
    {
        await EnsureLoadedAsync(ct);
        var issues = proposal.PlannedAction == BatchActionType.DeleteInactive
            ? proposal.SelectedEntityIds.Where(id => IsActive(proposal.EntityType, id)).Select(id => $"Нельзя удалить активную сущность: {id}.").ToArray()
            : Array.Empty<string>();

        return Result<BatchProposal>.Success(new BatchProposal
        {
            Id = proposal.Id,
            EntityType = proposal.EntityType,
            PlannedAction = proposal.PlannedAction,
            SelectedEntityIds = proposal.SelectedEntityIds.Distinct(StringComparer.OrdinalIgnoreCase).ToArray(),
            FieldUpdates = proposal.FieldUpdates,
            PreviewRows = proposal.SelectedEntityIds.Select(id => new BatchPreviewRow { EntityId = id, EntityLabel = id, PlannedChange = proposal.PlannedAction.ToString() }).ToArray(),
            Warnings = proposal.SelectedEntityIds.Count == 0 ? ["Выборка пуста."] : Array.Empty<string>(),
            ValidationIssues = issues,
            CreatedAt = proposal.CreatedAt,
            Source = proposal.Source
        });
    }

    public async Task<Result<BatchProposal>> ApplyAsync(BatchProposal proposal, CancellationToken ct = default)
    {
        var preview = await BuildPreviewAsync(proposal, ct);
        if (!preview.IsSuccess || preview.Value is null)
        {
            return Result<BatchProposal>.Failure(preview.Error ?? "Не удалось построить preview.", preview.ErrorCode);
        }

        if (preview.Value.ValidationIssues.Count > 0)
        {
            return Result<BatchProposal>.Failure("Batch содержит ошибки валидации.", "directory_batch_validation_failed");
        }

        await _sync.WaitAsync(ct);
        try
        {
            foreach (var id in preview.Value.SelectedEntityIds)
            {
                ApplySingle(preview.Value, id);
            }

            return preview;
        }
        finally { _sync.Release(); }
    }

    public async Task<Result<RecommendationSet>> AnalyzeAsync(DirectoryRecommendationQuery query, CancellationToken ct = default)
    {
        var result = await _audit.RunAuditAsync(new DirectoryAuditRequest
        {
            SessionId = Guid.NewGuid(),
            UserGoal = query.UserGoal,
            SearchHint = query.SearchHint,
            CategoryId = query.CategoryId,
            MaxItemsToInspect = query.MaxItemsToInspect,
            IncludeItems = query.IncludeItems,
            IncludeCategories = query.IncludeCategories,
            IncludeUnits = query.IncludeUnits
        }, ct);
        if (!result.IsSuccess || result.Value is null)
        {
            return Result<RecommendationSet>.Failure(result.Error ?? "Аудит не вернул findings.", result.ErrorCode);
        }

        var items = result.Value.Findings.Select(MapFinding).ToArray();
        await _sync.WaitAsync(ct);
        try { _recommendations.Clear(); _recommendations.AddRange(items); }
        finally { _sync.Release(); }

        return Result<RecommendationSet>.Success(new RecommendationSet { Summary = result.Value.Summary, Items = items });
    }

    public async Task<Result<RecommendationItem>> SetStatusAsync(string recommendationId, RecommendationStatus status, CancellationToken ct = default)
    {
        await _sync.WaitAsync(ct);
        try
        {
            var entity = _recommendations.FirstOrDefault(x => x.Id.Equals(recommendationId, StringComparison.OrdinalIgnoreCase));
            if (entity is null) return Result<RecommendationItem>.Failure("Рекомендация не найдена.", "directory_recommendation_not_found");
            entity.Status = status;
            return Result<RecommendationItem>.Success(Clone(entity));
        }
        finally { _sync.Release(); }
    }

    public async Task<Result<BatchProposal>> AddToBatchAsync(IReadOnlyList<string> recommendationIds, CancellationToken ct = default)
    {
        await _sync.WaitAsync(ct);
        try
        {
            var selected = _recommendations.Where(x => recommendationIds.Contains(x.Id, StringComparer.OrdinalIgnoreCase)).ToArray();
            if (selected.Length == 0) return Result<BatchProposal>.Failure("Нет рекомендаций для batch.", "directory_recommendation_batch_empty");
            foreach (var entry in selected) entry.Status = RecommendationStatus.Batched;
            return Result<BatchProposal>.Success(new BatchProposal
            {
                EntityType = selected.GroupBy(x => x.EntityType).OrderByDescending(x => x.Count()).First().Key,
                PlannedAction = BatchActionType.Deactivate,
                SelectedEntityIds = selected.SelectMany(x => x.CandidateEntityIds).Distinct(StringComparer.OrdinalIgnoreCase).ToArray(),
                Source = "ai"
            });
        }
        finally { _sync.Release(); }
    }

    public async Task<Result<IReadOnlyList<RecommendationItem>>> GetCurrentAsync(CancellationToken ct = default)
    {
        await _sync.WaitAsync(ct);
        try { return Result<IReadOnlyList<RecommendationItem>>.Success(_recommendations.Select(Clone).ToArray()); }
        finally { _sync.Release(); }
    }

    private async Task EnsureLoadedAsync(CancellationToken ct)
    {
        if (_loaded) return;
        await _sync.WaitAsync(ct);
        try
        {
            if (_loaded) return;
            _logger.LogInformation("Preloading directory workspace from read-only tools.");
            await LoadToolsAsync("search_items", "а", data => _items.AddRange(data.Cast<NormalizedItemResult>().Select(MapItem)));
            await LoadToolsAsync("search_categories", "а", data => _categories.AddRange(data.Cast<NormalizedCategoryResult>().Select(MapCategory)));
            await LoadToolsAsync("list_units", null, data => _units.AddRange(data.Cast<NormalizedUnitResult>().Select(MapUnit)));
            _items.RemoveAll(x => string.IsNullOrWhiteSpace(x.Id));
            _categories.RemoveAll(x => string.IsNullOrWhiteSpace(x.Id));
            _units.RemoveAll(x => string.IsNullOrWhiteSpace(x.Id));
            _loaded = true;
        }
        finally { _sync.Release(); }
    }

    private async Task LoadToolsAsync(string toolName, string? search, Action<IReadOnlyList<object>> apply)
    {
        var args = new Dictionary<string, object?> { ["page"] = 1, ["page_size"] = 300, ["limit"] = 300 };
        if (!string.IsNullOrWhiteSpace(search)) args["search"] = search;
        var result = await _tools.ExecuteAsync(new ToolInvocationRequest { ToolName = toolName, Arguments = args, RequestedAt = DateTime.UtcNow });
        if (!result.IsSuccess || result.Value?.Data is not System.Collections.IEnumerable enumerable) return;
        apply(enumerable.Cast<object>().ToArray());
    }

    private Task<Result<IReadOnlyList<TOut>>> QueryAsync<TOut>(IReadOnlyList<TOut> source, int page, int pageSize, CancellationToken ct, Func<TOut, bool> where, Func<TOut, string> orderBy, Func<TOut, TOut> clone)
    {
        return Task.FromResult(Result<IReadOnlyList<TOut>>.Success(source.Where(where).OrderBy(orderBy, StringComparer.CurrentCultureIgnoreCase).Skip(Math.Max(page - 1, 0) * Math.Max(pageSize, 1)).Take(Math.Max(pageSize, 1)).Select(clone).ToArray()));
    }

    private async Task<Result> SetActiveAsync<T>(ICollection<T> source, string id, bool value, string error, string code, CancellationToken ct) where T : class
    {
        await EnsureLoadedAsync(ct);
        await _sync.WaitAsync(ct);
        try
        {
            switch (source)
            {
                case ICollection<DirectoryItem> items:
                    var item = items.FirstOrDefault(x => x.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
                    if (item is null) return Result.Failure(error, code);
                    item.IsActive = value; item.AiFlags = BuildItemFlags(item); return Result.Success();
                case ICollection<DirectoryCategory> categories:
                    var category = categories.FirstOrDefault(x => x.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
                    if (category is null) return Result.Failure(error, code);
                    category.IsActive = value; category.AiFlags = BuildCategoryFlags(category); return Result.Success();
                case ICollection<DirectoryUnit> units:
                    var unit = units.FirstOrDefault(x => x.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
                    if (unit is null) return Result.Failure(error, code);
                    unit.IsActive = value; unit.AiFlags = BuildUnitFlags(unit); return Result.Success();
                default:
                    return Result.Success();
            }
        }
        finally { _sync.Release(); }
    }

    private async Task<Result<int>> DeleteInactiveAsync<T>(ICollection<T> source, IReadOnlyList<string> ids, CancellationToken ct) where T : class
    {
        await EnsureLoadedAsync(ct);
        await _sync.WaitAsync(ct);
        try
        {
            var set = ids.Count == 0 ? null : ids.ToHashSet(StringComparer.OrdinalIgnoreCase);
            return source switch
            {
                ICollection<DirectoryItem> items => Result<int>.Success(items.RemoveAll(x => !x.IsActive && (set is null || set.Contains(x.Id)))),
                ICollection<DirectoryCategory> categories => Result<int>.Success(categories.RemoveAll(x => !x.IsActive && (set is null || set.Contains(x.Id)))),
                ICollection<DirectoryUnit> units => Result<int>.Success(units.RemoveAll(x => !x.IsActive && (set is null || set.Contains(x.Id)))),
                _ => Result<int>.Success(0)
            };
        }
        finally { _sync.Release(); }
    }

    private void ApplySingle(BatchProposal proposal, string id)
    {
        switch (proposal.EntityType)
        {
            case DirectoryEntityType.Item:
                var item = _items.FirstOrDefault(x => x.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
                if (item is null) return;
                if (proposal.PlannedAction == BatchActionType.Deactivate) item.IsActive = false;
                if (proposal.PlannedAction == BatchActionType.DeleteInactive && !item.IsActive) _items.Remove(item);
                if (proposal.PlannedAction == BatchActionType.Update)
                {
                    if (proposal.FieldUpdates.TryGetValue("category_id", out var c)) { item.CategoryId = c; item.CategoryName = ResolveCategoryName(c); }
                    if (proposal.FieldUpdates.TryGetValue("unit_id", out var u)) { item.UnitId = u; item.UnitName = ResolveUnitName(u); }
                }
                item.AiFlags = BuildItemFlags(item);
                return;
            case DirectoryEntityType.Category:
                var category = _categories.FirstOrDefault(x => x.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
                if (category is null) return;
                if (proposal.PlannedAction == BatchActionType.Deactivate) category.IsActive = false;
                if (proposal.PlannedAction == BatchActionType.DeleteInactive && !category.IsActive) _categories.Remove(category);
                if (proposal.PlannedAction == BatchActionType.Reparent && proposal.FieldUpdates.TryGetValue("parent_id", out var p)) { category.ParentId = p; category.ParentName = ResolveCategoryName(p); }
                category.AiFlags = BuildCategoryFlags(category);
                return;
            case DirectoryEntityType.Unit:
                var unit = _units.FirstOrDefault(x => x.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
                if (unit is null) return;
                if (proposal.PlannedAction == BatchActionType.Deactivate) unit.IsActive = false;
                if (proposal.PlannedAction == BatchActionType.DeleteInactive && !unit.IsActive) _units.Remove(unit);
                if (proposal.PlannedAction == BatchActionType.Normalize) { unit.Name = unit.Name.Trim(); unit.Symbol = unit.Symbol?.Trim().ToLowerInvariant(); }
                unit.AiFlags = BuildUnitFlags(unit);
                return;
        }
    }

    private bool IsActive(DirectoryEntityType type, string id) => type switch
    {
        DirectoryEntityType.Item => _items.FirstOrDefault(x => x.Id.Equals(id, StringComparison.OrdinalIgnoreCase))?.IsActive ?? false,
        DirectoryEntityType.Category => _categories.FirstOrDefault(x => x.Id.Equals(id, StringComparison.OrdinalIgnoreCase))?.IsActive ?? false,
        DirectoryEntityType.Unit => _units.FirstOrDefault(x => x.Id.Equals(id, StringComparison.OrdinalIgnoreCase))?.IsActive ?? false,
        _ => false
    };

    private string? ResolveCategoryName(string? categoryId) => string.IsNullOrWhiteSpace(categoryId) ? null : _categories.FirstOrDefault(x => x.Id.Equals(categoryId, StringComparison.OrdinalIgnoreCase))?.Name;
    private string? ResolveUnitName(string? unitId) => string.IsNullOrWhiteSpace(unitId) ? null : _units.FirstOrDefault(x => x.Id.Equals(unitId, StringComparison.OrdinalIgnoreCase))?.Name;

    private static DirectoryItem MapItem(NormalizedItemResult x) => new() { Id = x.Id, Name = x.Name, Sku = x.Sku, CategoryName = x.CategoryName, UnitName = x.UnitName, IsActive = x.IsActive, AiFlags = BuildItemFlags(x) };
    private static DirectoryCategory MapCategory(NormalizedCategoryResult x) => new() { Id = x.Id, Name = x.Name, ParentName = x.ParentName, IsActive = x.IsActive, AiFlags = BuildCategoryFlags(x) };
    private static DirectoryUnit MapUnit(NormalizedUnitResult x) => new() { Id = x.Id, Name = x.Name, Symbol = x.Symbol, IsActive = x.IsActive, AiFlags = BuildUnitFlags(x) };

    private static RecommendationItem MapFinding(DirectoryAuditFinding finding)
    {
        var type = finding.Type switch
        {
            Domain.Audit.DirectoryAuditFindingType.PossibleDuplicateCategory or Domain.Audit.DirectoryAuditFindingType.WeakCategoryStructure => DirectoryEntityType.Category,
            Domain.Audit.DirectoryAuditFindingType.PossibleDuplicateUnit => DirectoryEntityType.Unit,
            _ => DirectoryEntityType.Item
        };

        return new RecommendationItem
        {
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

    private static IReadOnlyList<string> BuildItemFlags(NormalizedItemResult item) => BuildItemFlags(new DirectoryItem { Name = item.Name, Sku = item.Sku, CategoryName = item.CategoryName, IsActive = item.IsActive });
    private static IReadOnlyList<string> BuildCategoryFlags(NormalizedCategoryResult category) => BuildCategoryFlags(new DirectoryCategory { Name = category.Name, IsActive = category.IsActive });
    private static IReadOnlyList<string> BuildUnitFlags(NormalizedUnitResult unit) => BuildUnitFlags(new DirectoryUnit { Name = unit.Name, Symbol = unit.Symbol, IsActive = unit.IsActive });
    private static IReadOnlyList<string> BuildItemFlags(DirectoryItem item) => BuildFlags((string.IsNullOrWhiteSpace(item.CategoryName) ? "без категории" : null), (string.IsNullOrWhiteSpace(item.Sku) || item.Sku.Length < 3 ? "подозрительный sku" : null), (!item.IsActive ? "неактивна" : null));
    private static IReadOnlyList<string> BuildCategoryFlags(DirectoryCategory category) => BuildFlags((category.Name.Length < 4 ? "слишком общее имя" : null), (!category.IsActive ? "неактивна" : null));
    private static IReadOnlyList<string> BuildUnitFlags(DirectoryUnit unit) => BuildFlags((string.IsNullOrWhiteSpace(unit.Symbol) ? "без символа" : null), (!unit.IsActive ? "неактивна" : null));
    private static IReadOnlyList<string> BuildFlags(params string?[] flags) => flags.Where(x => !string.IsNullOrWhiteSpace(x)).Cast<string>().ToArray();

    private static DirectoryItem Clone(DirectoryItem x) => new() { Id = x.Id, Name = x.Name, Sku = x.Sku, CategoryId = x.CategoryId, CategoryName = x.CategoryName, UnitId = x.UnitId, UnitName = x.UnitName, IsActive = x.IsActive, AiFlags = x.AiFlags.ToArray() };
    private static DirectoryCategory Clone(DirectoryCategory x) => new() { Id = x.Id, Name = x.Name, ParentId = x.ParentId, ParentName = x.ParentName, IsActive = x.IsActive, AiFlags = x.AiFlags.ToArray() };
    private static DirectoryUnit Clone(DirectoryUnit x) => new() { Id = x.Id, Name = x.Name, Symbol = x.Symbol, SortOrder = x.SortOrder, IsActive = x.IsActive, AiFlags = x.AiFlags.ToArray() };
    private static RecommendationItem Clone(RecommendationItem x) => new() { Id = x.Id, ProblemType = x.ProblemType, EntityType = x.EntityType, CandidateEntityIds = x.CandidateEntityIds.ToArray(), Title = x.Title, Summary = x.Summary, Reason = x.Reason, Confidence = x.Confidence, RecommendedAction = x.RecommendedAction, ManualActionsAvailable = x.ManualActionsAvailable.ToArray(), CanAddToBatch = x.CanAddToBatch, Status = x.Status };
}

file static class DirectoryCollectionExtensions
{
    public static int RemoveAll<T>(this ICollection<T> source, Func<T, bool> predicate)
    {
        if (source is List<T> list) return list.RemoveAll(new Predicate<T>(predicate));
        var entries = source.Where(predicate).ToArray();
        foreach (var entry in entries) source.Remove(entry);
        return entries.Length;
    }
}
