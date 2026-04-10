using WarehouseAIWorkstation.Domain.Models;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Application.Services;

public sealed class StubChatSessionService : IChatSessionService
{
    public Task<IReadOnlyList<ChatSessionSummary>> GetRecentSessionsAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<ChatSessionSummary>>(
        [
            new("sess-001", "Р Р°Р·Р±РѕСЂ СЂР°СЃС…РѕР¶РґРµРЅРёР№ РїРѕ РѕСЃС‚Р°С‚РєР°Рј", DateTimeOffset.Now.AddMinutes(-25)),
            new("sess-002", "РџСЂРѕРІРµСЂРєР° РґСѓР±Р»РµР№ РІ РЅРѕРјРµРЅРєР»Р°С‚СѓСЂРµ", DateTimeOffset.Now.AddHours(-3))
        ]);
}

public sealed class StubAttachmentWorkflowService : IAttachmentWorkflowService
{
    public Task<IReadOnlyList<AttachmentInfo>> GetAttachmentsAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<AttachmentInfo>>(
        [
            new("a-1", "invoice-041.pdf", "pdf", 140_000, DateTimeOffset.Now.AddHours(-5), "Р“РѕС‚РѕРІРѕ"),
            new("a-2", "photo-rack-12.jpg", "jpg", 2_400_000, DateTimeOffset.Now.AddHours(-2), "Р’ РѕС‡РµСЂРµРґРё")
        ]);
}

public sealed class StubEvidenceWorkflowService : IEvidenceWorkflowService
{
    public Task<Result> RefreshEvidenceAsync(CancellationToken cancellationToken = default) => Task.FromResult(Result.Success());
}

public sealed class StubRecommendationWorkflowService : IRecommendationWorkflowService
{
    public Task<IReadOnlyList<RecommendationInfo>> GetRecommendationsAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<RecommendationInfo>>(
        [
            new("r-1", "Р’РѕР·РјРѕР¶РЅС‹Р№ РґСѓР±Р»СЊ: РљР°Р±РµР»СЊ HDMI 2Рј", "warning", 0.82, "РќР°Р·РІР°РЅРёРµ Рё РµРґРёРЅРёС†Р° СЃРѕРІРїР°РґР°СЋС‚"),
            new("r-2", "РћС‚СЃСѓС‚СЃС‚РІСѓРµС‚ РєР°С‚РµРіРѕСЂРёСЏ РґР»СЏ РїРѕР·РёС†РёРё P-412", "error", 0.91, "РќРµ РЅР°Р№РґРµРЅ РјР°РїРїРёРЅРі category")
        ]);
}

public sealed class StubToolExecutionHistoryService : IToolExecutionHistoryService
{
    public Task<IReadOnlyList<ToolLogEntry>> GetToolRunsAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<ToolLogEntry>>(
        [
            new(DateTimeOffset.Now.AddMinutes(-12), "sess-001", "search_items", "gpt-4.1", "/catalog/search/items", "OK", 347, "РќР°Р№РґРµРЅРѕ 8 СЃРѕРІРїР°РґРµРЅРёР№"),
            new(DateTimeOffset.Now.AddMinutes(-8), "sess-001", "detect_missing_categories", "gpt-4.1", "/ai/tools/detect_missing_categories", "OK", 521, "РџСЂРѕР±Р»РµРј: 2")
        ]);

    public Task AddToolRunAsync(ToolLogEntry entry, CancellationToken cancellationToken = default) => Task.CompletedTask;
}


