using WarehouseAIWorkstation.Domain.AI;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Application.Contracts;

/// <summary>
/// Contract for AI approval guard — blocks any mutate-like transition
/// without explicit user confirmation. Stage 6 — FR-11.
/// </summary>
public interface IAiApprovalGuardService
{
    /// <summary>
    /// Checks if a request draft can be applied (mutate).
    /// Returns a guard result with approval requirements.
    /// </summary>
    Task<Result<AiGuardResult>> CheckDraftApplyAsync(Guid draftId, CancellationToken ct = default);

    /// <summary>
    /// Approves a request draft for apply (user explicitly confirmed).
    /// </summary>
    Task<Result<bool>> ApproveDraftAsync(Guid draftId, CancellationToken ct = default);

    /// <summary>
    /// Rejects a request draft (user explicitly rejected).
    /// </summary>
    Task<Result<bool>> RejectDraftAsync(Guid draftId, CancellationToken ct = default);

    /// <summary>
    /// Records a guard-blocked attempt in diagnostics.
    /// </summary>
    Task<Result<bool>> RecordBlockedAttemptAsync(string reason, CancellationToken ct = default);

    /// <summary>
    /// Gets the guard-blocked attempts count for diagnostics.
    /// </summary>
    Task<Result<int>> GetBlockedAttemptsCountAsync(CancellationToken ct = default);
}

/// <summary>
/// Result of an approval guard check.
/// </summary>
public sealed class AiGuardResult
{
    /// <summary>
    /// Whether the action is allowed to proceed.
    /// </summary>
    public bool IsAllowed { get; set; }

    /// <summary>
    /// What will be done if approved.
    /// </summary>
    public string ActionDescription { get; set; } = string.Empty;

    /// <summary>
    /// Why this action is being proposed.
    /// </summary>
    public string Reason { get; set; } = string.Empty;

    /// <summary>
    /// Evidence IDs supporting this action.
    /// </summary>
    public IReadOnlyList<Guid> EvidenceIds { get; set; } = Array.Empty<Guid>();

    /// <summary>
    /// Risk assessment text.
    /// </summary>
    public string RiskAssessment { get; set; } = string.Empty;

    /// <summary>
    /// Whether the user has the required role to approve this action.
    /// </summary>
    public bool HasRequiredRole { get; set; } = true;

    /// <summary>
    /// Error message if the guard check itself failed.
    /// </summary>
    public string? ErrorMessage { get; set; }
}
