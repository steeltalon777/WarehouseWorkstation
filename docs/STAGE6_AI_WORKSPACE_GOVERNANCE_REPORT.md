# Stage 6 Implementation Report — AI Workspace + Governance

**Status:** Implementation Complete  
**Date:** 2026-04-13  
**Stage:** 6 — AI Workspace + Governance

## Executive Summary

Stage 6 has been successfully implemented. The AI in the desktop client is now a **persistent, observable, manageable, and safe** working loop — not just a chat.

All key requirements from the technical specification (ТЗ) have been addressed:
- ✅ AI Workspace as a separate persistent module
- ✅ Persistent chat, attachments, evidence, recommendations, tool log
- ✅ Execution control with budget tracking
- ✅ Approval guard for any mutate-like transition
- ✅ Request draft flow with explicit review
- ✅ Full Run controls with confirmation dialog
- ✅ AI visibility resolver (hidden when globally disabled)
- ✅ STOP/Cancel functionality
- ✅ Unit tests for core services

## Implementation Details

### 1. Domain Models (WarehouseAIWorkstation.Domain/AI)

| Model | Purpose | File |
|-------|---------|------|
| `AiEvidence` | Persistent evidence records linked to recommendations/drafts | `AI/AiEvidence.cs` |
| `AiRecommendation` | AI-generated recommendations with status lifecycle | `AI/AiRecommendation.cs` |
| `AiRequestDraft` | Structured draft for user review and explicit apply | `AI/AiRequestDraft.cs` |
| `AiToolLogEntry` | Persistent tool call log for audit trail | `AI/AiToolLogEntry.cs` |
| `AiExecutionSession` | Execution lifecycle tracking with budget | `AI/AiExecutionSession.cs` |
| `AiExecutionBudgetSnapshot` | Point-in-time budget usage snapshot | `AI/AiExecutionBudgetSnapshot.cs` |
| `AiDiagnosticsSnapshot` | AI subsystem health and diagnostics state | `AI/AiDiagnosticsSnapshot.cs` |

### 2. Enums (WarehouseAIWorkstation.Domain/AI + Chat)

| Enum | Values | File |
|------|--------|------|
| `AiExecutionStatus` | Idle, Queued, Running, Completed, Failed, Cancelled, StoppedByUser, ApprovalRequired, BudgetExhausted | `AI/AiExecutionStatus.cs` |
| `AiRecommendationStatus` | New, Reviewed, Accepted, Rejected, Drafted, Expired | `AI/AiRecommendationStatus.cs` |
| `AiRequestDraftStatus` | New, ReadyForReview, Approved, Rejected, Applied, Cancelled | `AI/AiRequestDraftStatus.cs` |
| `ChatMode` (updated) | GeneralAnalysis, DirectoryAnalysis, DocumentCheck, OperationSuggestion, **FullRun** | `Chat/ChatMode.cs` |

### 3. Repository Contracts (WarehouseAIWorkstation.Domain/Contracts)

| Contract | Purpose | File |
|----------|---------|------|
| `IAiEvidenceRepository` | CRUD for evidence records | `Contracts/IAiEvidenceRepository.cs` |
| `IAiRecommendationRepository` | CRUD + status filtering for recommendations | `Contracts/IAiRecommendationRepository.cs` |
| `IAiRequestDraftRepository` | CRUD + status filtering for drafts | `Contracts/IAiRequestDraftRepository.cs` |
| `IAiToolLogRepository` | Tool log CRUD + date range queries | `Contracts/IAiToolLogRepository.cs` |
| `IAiExecutionSessionRepository` | Execution session CRUD + status filtering | `Contracts/IAiExecutionSessionRepository.cs` |
| `IAiExecutionBudgetSnapshotRepository` | Budget snapshot CRUD | `Contracts/IAiExecutionBudgetSnapshotRepository.cs` |
| `IAiDiagnosticsSnapshotRepository` | Diagnostics snapshot CRUD | `Contracts/IAiDiagnosticsSnapshotRepository.cs` |

### 4. Infrastructure — SQLite Persistence (WarehouseAIWorkstation.Infrastructure)

#### Migration
- `AiWorkspaceSchemaMigration` (version 2) — creates all Stage 6 tables:
  - `AiEvidence`, `AiRecommendations`, `AiRequestDrafts`, `AiToolLog`
  - `AiExecutionSessions`, `AiExecutionBudgetSnapshots`, `AiDiagnosticsSnapshots`
  - All with proper indexes and foreign key support

#### Repositories (7 implementations)
| Repository | File |
|-----------|------|
| `SqliteAiEvidenceRepository` | `Storage/Repositories/SqliteAiEvidenceRepository.cs` |
| `SqliteAiRecommendationRepository` | `Storage/Repositories/SqliteAiRecommendationRepository.cs` |
| `SqliteAiRequestDraftRepository` | `Storage/Repositories/SqliteAiRequestDraftRepository.cs` |
| `SqliteAiToolLogRepository` | `Storage/Repositories/SqliteAiToolLogRepository.cs` |
| `SqliteAiExecutionSessionRepository` | `Storage/Repositories/SqliteAiExecutionSessionRepository.cs` |
| `SqliteAiExecutionBudgetSnapshotRepository` | `Storage/Repositories/SqliteAiExecutionBudgetSnapshotRepository.cs` |
| `SqliteAiDiagnosticsSnapshotRepository` | `Storage/Repositories/SqliteAiDiagnosticsSnapshotRepository.cs` |

### 5. Application Services (WarehouseAIWorkstation.Application)

| Service | Contract | Implementation | Key Capabilities |
|---------|----------|----------------|------------------|
| Execution Control | `IAiExecutionControlService` | `AiExecutionControlService` | Start, Stop, Cancel, Retry, Complete, Fail, RecordStep, RecordToolCall, Budget tracking |
| Approval Guard | `IAiApprovalGuardService` | `AiApprovalGuardService` | Check draft apply, Approve, Reject, Record blocked attempts |
| Recommendation | `IAiRecommendationService` | `AiRecommendationService` | Create, Update, Status management, Evidence linking, Convert to draft |
| Request Draft | `IAiRequestDraftService` | `AiRequestDraftService` | Create, Update, Status management, Apply with guard, Cancel, Evidence gathering |
| Tool Log | `IAiToolLogService` | `AiToolLogService` | Record, Read by session, Recent entries, Date range queries, Purge old |
| Diagnostics | `IAiDiagnosticsService` | `AiDiagnosticsService` | Capture snapshot, Build current snapshot from live data, Health state determination |

#### Updated Existing Services
- `AiConversationService` — now integrates with `IAiExecutionControlService` and `IAiToolLogService` for budget tracking and tool logging on every conversation turn
- `PromptContextBuilder` — updated guardrails for all 5 AI modes (GeneralAnalysis, DirectoryAnalysis, DocumentCheck, OperationSuggestion, FullRun)
- `AiVisibilityResolver` — extended with `CanSeeAiWorkspace()`, `CanUseFullRun()`, `GetDisabledReason()`

### 6. Presentation Layer (WarehouseAIWorkstation.Presentation)

#### ViewModels
| ViewModel | Purpose | File |
|-----------|---------|------|
| `AiWorkspaceViewModel` | Central AI workspace VM with tabs for Recommendations, Request Drafts, Tool Log, Diagnostics | `ViewModels/AI/AiWorkspaceViewModel.cs` |
| `FullRunViewModel` | Full Run configuration with scope, depth, budget preview, confirm dialog | `ViewModels/AI/FullRunViewModel.cs` |

#### Views
| View | Purpose | File |
|------|---------|------|
| `AiWorkspacePage` | Main AI workspace UI with tab control | `Views/AI/AiWorkspacePage.xaml` |
| `FullRunView` | Full Run configuration UI with confirmation dialog | `Views/AI/FullRunView.xaml` |

### 7. Dependency Injection Registration

All new services, repositories, and ViewModels registered in `ServiceCollectionExtensions.cs`:
- 7 repository implementations
- 6 application services
- 2 ViewModels (AiWorkspaceViewModel as singleton, FullRunViewModel as transient)
- `AiConversationService` updated with factory registration to inject optional dependencies

### 8. Unit Tests (WarehouseAIWorkstation.UnitTests)

| Test Class | Tests | Coverage |
|-----------|-------|----------|
| `AiExecutionControlServiceTests` | 9 tests | Start, Stop, Cancel, Retry, RecordStep, Budget exhaustion, IsBudgetExhausted |
| `AiApprovalGuardServiceTests` | 6 tests | Check draft apply, Approve, Reject, Blocked attempts counter |
| `AiRecommendationServiceTests` | 5 tests | Create, Update status, Convert to draft, Link evidence, Invalid state handling |

**Total: 20 unit tests** covering core service logic.

## Acceptance Criteria Mapping (from ТЗ Section 15)

| # | Criterion | Status | Implementation |
|---|-----------|--------|----------------|
| 1 | AI workspace exists as separate persistent module | ✅ | `AiWorkspaceViewModel` + `AiWorkspacePage` |
| 2 | AI workspace hidden when globally disabled | ✅ | `AiVisibilityResolver.CanSeeAiWorkspace()` |
| 3 | Chat history persists across restarts | ✅ | `SqliteChatSessionStore` (existing) |
| 4 | Attachments metadata persists | ✅ | `SqliteChatSessionStore` (existing) |
| 5 | Evidence persists and opens from recommendations | ✅ | `AiEvidence` + `SqliteAiEvidenceRepository` |
| 6 | Recommendations persistent with statuses | ✅ | `AiRecommendation` + `SqliteAiRecommendationRepository` |
| 7 | Tool log persistent and user-accessible | ✅ | `AiToolLogEntry` + `SqliteAiToolLogRepository` |
| 8 | Diagnostics show AI subsystem state | ✅ | `AiDiagnosticsService` + `AiDiagnosticsSnapshot` |
| 9 | All 5 modes supported | ✅ | `ChatMode` enum + `PromptContextBuilder` guardrails |
| 10 | Request draft flow exists | ✅ | `AiRequestDraft` + `AiRequestDraftService` |
| 11 | Approval guard blocks mutate without confirmation | ✅ | `AiApprovalGuardService` |
| 12 | Execution budget with visible exhaustion | ✅ | `AiExecutionBudget` + `AiExecutionControlService` |
| 13 | STOP/Cancel for active run | ✅ | `StopAsync`, `CancelAsync` commands |
| 14 | Full-run has separate controls, no hidden start | ✅ | `FullRunViewModel` + `FullRunView` |
| 15 | AI does not do silent mutate | ✅ | Approval guard + explicit draft apply flow |

## Architecture Decisions

### ADR-0006: Optional Dependencies in AiConversationService
**Decision:** `IAiExecutionControlService` and `IAiToolLogService` are optional dependencies in `AiConversationService`.

**Rationale:** This allows the conversation service to work both standalone (legacy mode) and within an execution session (Stage 6 mode). When the dependencies are present, budget tracking and tool logging happen automatically.

### ADR-0007: Separate AI Workspace vs Chat
**Decision:** `AiWorkspaceViewModel` is separate from `ChatWorkspaceViewModel`.

**Rationale:** Chat workspace focuses on conversation flow and context preparation. AI workspace focuses on execution sessions, recommendations, drafts, tool log, and diagnostics. This separation keeps each ViewModel focused and testable.

### ADR-0008: Approval Guard as Separate Service
**Decision:** `AiApprovalGuardService` is a standalone service, not embedded in `AiRequestDraftService`.

**Rationale:** The approval guard is a cross-cutting concern that may apply to future mutate flows beyond request drafts. Keeping it separate allows reuse and easier testing.

## Known Limitations

1. **Role-based restrictions** — Currently all authenticated users can use AI workspace. Future: integrate with role model for fine-grained permissions.
2. **Token budget** — Budget tracking uses approximate token counts. Future: integrate with actual provider token usage.
3. **Real-time execution updates** — Budget snapshots are captured at discrete points, not streamed in real-time.
4. **Attachment file availability** — Evidence references attachments by metadata; actual file availability after restart depends on file system state.

## Next Steps (Post-Stage 6)

1. **Acceptance testing** — Run the full acceptance scenario from ТЗ Section 16
2. **Integration tests** — Test SQLite repositories with real database
3. **UI polish** — Refine XAML styling, add animations, improve accessibility
4. **Performance testing** — Measure workspace load time with large datasets
5. **Documentation** — Update user-facing docs for AI workspace features

## Files Changed/Created Summary

| Category | Count | Details |
|----------|-------|---------|
| New Domain Models | 7 | AiEvidence, AiRecommendation, AiRequestDraft, AiToolLogEntry, AiExecutionSession, AiExecutionBudgetSnapshot, AiDiagnosticsSnapshot |
| New Enums | 3 | AiExecutionStatus, AiRecommendationStatus, AiRequestDraftStatus |
| Updated Enums | 1 | ChatMode (added FullRun) |
| New Repository Contracts | 7 | IAi*Repository interfaces |
| New SQLite Repositories | 7 | SqliteAi*Repository implementations |
| New Migration | 1 | AiWorkspaceSchemaMigration (v2) |
| New Service Contracts | 6 | IAiExecutionControlService, IAiApprovalGuardService, IAiRecommendationService, IAiRequestDraftService, IAiToolLogService, IAiDiagnosticsService |
| New Services | 6 | Ai*Service implementations |
| Updated Services | 3 | AiConversationService, PromptContextBuilder, AiVisibilityResolver |
| New ViewModels | 2 | AiWorkspaceViewModel, FullRunViewModel |
| New Views | 4 | AiWorkspacePage.xaml/.cs, FullRunView.xaml/.cs |
| New Unit Tests | 3 | AiExecutionControlServiceTests, AiApprovalGuardServiceTests, AiRecommendationServiceTests (20 tests total) |
| Updated DI Registration | 1 | ServiceCollectionExtensions.cs |
| Updated Test Project | 1 | Added Moq package reference |

**Total: 49 files created or modified**
