# Migration Analysis: WarehouseAIWorkstation → Rust Core

## Purpose

Verify the feasibility and scope of migrating WarehouseAIWorkstation from its own SQLite + HTTP infrastructure to the Rust `Warehouse_client_core` via FFI, while preserving AI functionality intact.

## Executive Summary

**Decision: Migration is feasible and recommended.** Only 4 of 41 ViewModels (10%), 7 of 49 services (14%), and 21 of ~200 source files (10%) are directly coupled to the warehouse domain layer that must be replaced. AI services have zero transitive dependency on warehouse SQLite repositories. The Shell, Chat, AI Workspace, Settings, Diagnostics, and 31+ other ViewModels remain untouched.

---

## 1. Affected ViewModels (4 of 41 = 9.8%)

### Directly depend on warehouse domain repositories/services:

| # | ViewModel | Warehouse Deps | Action |
|---|-----------|---------------|--------|
| 1 | `DirectoryWorkspaceViewModel` + 5 children (`ItemsPageViewModel`, `CategoriesPageViewModel`, `UnitsPageViewModel`, `TreePageViewModel`, `BatchWorkspaceViewModel`) | `IDirectoryWorkspaceRepository`, `IItemsDirectoryService`, `ICategoriesDirectoryService`, `IUnitsDirectoryService`, `IBatchDirectoryService`, `IDirectoryWorkspaceSyncService` | Replace with Core catalog facade |
| 2 | `BalancesPageViewModel` | `BalanceService` → `IBalanceRepository` | Replace with Core balances facade |
| 3 | `OperationsPageViewModel` | `OperationService` → `IOperationHistoryRepository` | Replace with Core operations facade |
| 4 | `DocumentsPrintPageViewModel` | `DocumentPrintService` → `IPrintedDocumentRepository` + `IOperationHistoryRepository` | Replace with Core documents facade |

### Indirectly touched (1 additional):

| # | ViewModel | Warehouse Deps | Action |
|---|-----------|---------------|--------|
| 5 | `LogsDiagnosticsViewModel` | `IOperationHistoryRepository` (for operation count display) | Replace with Core sync status query |

### NOT affected (36 of 41 = 87.8%):

Shell, StatusBar, NotificationCenter, Navigation, Dashboard, Chat (5 VMs), AI (2 VMs), Settings (4 VMs), Login, Bootstrap (2 VMs), Attachments, Evidence, Recommendations, ToolLog, Diagnostics, Todo — **zero warehouse domain dependencies**.

---

## 2. Affected Services (7 of 49 = 14.3%)

### Services to REPLACE entirely:

| Service | Lines | Reason |
|---------|-------|--------|
| `DirectoryWorkspaceService` | ~1429 | Full catalog cache + admin operations. Core handles catalog locally. |
| `RefreshOrchestrator` | ~400 | Dataset refresh orchestrator. Core sync engine replaces. |
| `SyncStateService` | ~200 | Sync metadata tracking. Core manages sync state natively. |

### Services to ADAPT (keep logic, replace repository backend):

| Service | Lines | Current Repo | New Backend |
|---------|-------|-------------|-------------|
| `BalanceService` | ~300 | `IBalanceRepository` (SQLite) | Core `list_balances()`, `get_balance_summary()` |
| `OperationService` | ~300 | `IOperationHistoryRepository` (SQLite) | Core `list_operations()`, `get_operation()` |
| `DocumentPrintService` | ~400 | `IPrintedDocumentRepository` + `IOperationHistoryRepository` (SQLite) | Core `list_documents()`, `get_document()`, `render_document()` |
| `ReadOnlyDirectoryToolService` | ~200 | `ICatalogReadClient` (HTTP) | Core `search_items()`, `search_categories()`, etc. (local, no HTTP) |

### Services that STAY unchanged (42 of 49 = 85.7%):

All AI services (18), infrastructure services (17), UI services (2), and stubs (1).

---

## 3. AI Services: Zero Transitive Warehouse SQLite Dependency

All 18 AI services were checked for transitive dependencies on the 6 warehouse repository interfaces. **None found.**

The only indirect touch is:

```
DirectoryAuditService → ToolExecutor → ReadOnlyDirectoryToolService → ICatalogReadClient (HTTP)
```

This path goes through SyncServer HTTP APIs (`/api/v1/catalog/read/*`), **not** through local SQLite repositories. When `ReadOnlyDirectoryToolService` is migrated to Core facade, this path becomes a local Core call instead of an HTTP call — faster, no breaking change.

| AI Service | Warehouse SQLite Repos Used | Warehouse HTTP Clients Used |
|-----------|---------------------------|---------------------------|
| `AiConversationService` | ❌ None | ❌ None |
| `AiExecutionControlService` | ❌ None | ❌ None |
| `AiApprovalGuardService` | ❌ None | ❌ None |
| `AiDiagnosticsService` | ❌ None | ❌ None |
| `AiToolLogService` | ❌ None | ❌ None |
| `AiModelCatalogService` | ❌ None | ❌ None |
| `AiRecommendationService` | ❌ None | ❌ None |
| `AiRequestDraftService` | ❌ None | ❌ None |
| `DirectoryAuditService` | ❌ None | ❌ None (through ToolExecutor) |
| `ToolExecutor` | ❌ None | ❌ None (delegates to ReadOnlyDirectoryToolService) |
| `ReadOnlyDirectoryToolService` | ❌ None | ✅ `ICatalogReadClient`, `IAuthContextClient` |
| `ConversationRequestBuilder` | ❌ None | ❌ None |
| `PromptContextBuilder` | ❌ None | ❌ None |
| `TimeContextService` | ❌ None | ❌ None |
| `TokenEstimatorService` | ❌ None | ❌ None |
| `ModelProfileService` | ❌ None | ❌ None |
| `AttachmentIntakeRouter` | ❌ None | ❌ None |
| `AttachmentSummaryService` | ❌ None | ❌ None |

---

## 4. Files Using Warehouse Repository Interfaces (21 of ~200 = 10.5%)

Complete inventory of every `.cs` file referencing `IDirectoryWorkspaceRepository`, `IDirectoryRepository`, `IBalanceRepository`, `IOperationHistoryRepository`, `ISiteRepository`, or `IPrintedDocumentRepository`:

### Source files (21):

| # | File | Interfaces Used | Fate |
|---|------|----------------|------|
| 1 | `App/Bootstrap/ServiceCollectionExtensions.cs` | All 6 | Edit: replace DI registrations |
| 2 | `Services/BalanceService.cs` | `IBalanceRepository` | Adapt: repo → Core adapter |
| 3 | `Services/DirectoryWorkspaceService.cs` | `IDirectoryWorkspaceRepository` | **Remove entirely** |
| 4 | `Services/DocumentPrintService.cs` | `IPrintedDocumentRepository`, `IOperationHistoryRepository` | Adapt: repos → Core adapters |
| 5 | `Services/OperationService.cs` | `IOperationHistoryRepository` | Adapt: repo → Core adapter |
| 6 | `Services/RefreshOrchestrator.cs` | `IDirectoryRepository`, `ISiteRepository`, `IBalanceRepository`, `IOperationHistoryRepository` | **Remove entirely** |
| 7-12 | `Domain/Contracts/IBalanceRepository.cs` ... `ISiteRepository.cs` | Interface definitions | **Remove** (6 files) |
| 13-18 | `Infrastructure/Storage/Repositories/SqliteBalanceRepository.cs` ... `SqliteSiteRepository.cs` | SQLite implementations | **Remove** (6 files) |
| 19 | `ViewModels/Directory/TreePageViewModel.cs` | `IDirectoryWorkspaceRepository` | Adapt: call Core facade |
| 20 | `ViewModels/Documents/DocumentsPrintPageViewModel.cs` | `IOperationHistoryRepository` | Adapt: call Core facade |
| 21 | `ViewModels/Settings/LogsDiagnosticsViewModel.cs` | `IOperationHistoryRepository` | Adapt: call Core facade |

### Test files (8):

| # | File | Fate |
|---|------|------|
| 22 | `DirectoryWorkspaceServiceTests.cs` | Remove (service removed) |
| 23 | `BalanceServiceTests.cs` | Adapt |
| 24 | `DocumentPrintServiceTests.cs` | Adapt |
| 25 | `OperationServiceTests.cs` | Adapt |
| 26 | `RefreshOrchestratorTests.cs` | Remove |
| 27 | `BalancesPageViewModelTests.cs` | Adapt |
| 28 | `DocumentsPrintPageViewModelTests.cs` | Adapt |
| 29 | `OperationsPageViewModelTests.cs` | Adapt |

---

## 5. SQLite Tables: KEEP vs DISCARD

### KEEP (16 tables) — AI, identity, system:

`_SchemaVersion`, `_MigrationHistory`, `LocalUsers`, `LocalUserBindings`, `SyncMetadata` (rescoped to Core), `BootstrapSyncSnapshot`, `ChatSessions`, `ChatMessages`, `ChatAttachments`, `AiEvidence`, `AiRecommendations`, `AiRequestDrafts`, `AiToolLog`, `AiExecutionSessions`, `AiExecutionBudgetSnapshots`, `AiDiagnosticsSnapshots`

### DISCARD (10 tables) — now in Rust Core:

`Recommendations`, `RequestDrafts`, `ToolLog`, `OperationsHistory`, `DirectoryItems`, `Sites`, `Balances`, `DirectoryWorkspaceItems`, `DirectoryWorkspaceCategories`, `DirectoryWorkspaceUnits`

### BORDERLINE (2 tables) — Architecture Decision Required:

`PrintedDocuments`, `PrintSnapshots` — contain warehouse document data but also WPF-specific print metadata. Recommendation: keep in WPF SQLite for now, reference Core document IDs as loose foreign keys (no FK constraint).

---

## 6. Integrations.Sync Project — REMOVED Entirely

18 files removed:
- 8 HTTP clients: `CatalogReadClient`, `CatalogAdminClient`, `AuthContextClient`, `BootstrapSyncClient`, `SyncDiagnosticsClient`, `DeviceTokenValidator`, `CatalogJsonMapper`
- 9 DTO models: `AuthContextResponse`, `BootstrapSyncResponse`, `CatalogItemResponse`, `CategoryResponse`, `UnitResponse`, `CatalogItemUpsertRequest`, `CatalogCategoryUpsertRequest`, `CatalogUnitUpsertRequest`, `BatchRequests`
- 1 serialization helper: `JsonDefaults`

The `BootstrapSyncClient` and `AuthContextClient` are used by `BootstrapOrchestrationService` — this service may need to stay temporarily or be rewritten to use Core bootstrap.

---

## 7. Dependency Graph — Before vs After

### Before (current):

```
WPF ViewModels
    ↓
Application Services (BalanceService, OperationService, etc.)
    ↓
Domain Repository Interfaces (IBalanceRepository, etc.)
    ↓
Infrastructure: SQLite Repositories + HTTP Clients
    ↓
SQLite DB + SyncServer HTTP
```

### After (target):

```
WPF ViewModels (unchanged UI)
    ↓
Application Services (adapted: BalanceService, OperationService, etc.)
    ↓
Core Facade Adapters (new: implement IBalanceRepository via Core FFI)
    ↓
Rust Core FFI (warehouse_ffi.dll)
    ↓
Rust Core SQLite + SyncServer HTTP (managed by Core, invisible to WPF)
```

```
AI Services (unchanged)
    ↓
ToolExecutor (unchanged)
    ↓
ReadOnlyDirectoryToolService (adapted: Core facade instead of HTTP)
    ↓
Rust Core FFI → local catalog data
```

---

## 8. Migration Risk Assessment

| Risk | Severity | Mitigation |
|------|----------|------------|
| Breaking AI functionality during warehouse layer swap | **Low** — AI has zero transitive SQLite warehouse deps | AI services untouched; only ReadOnlyDirectoryToolService adapter needed |
| FFI stability (memory leaks, crashes) | **Medium** — native interop risk | WPF_BINDINGS.md provides SafeHandle pattern; Desktop as test polygon first |
| Two parallel domain layers coexisting | **High** — architectural corruption | **Hard rule:** old service/repo/table deleted in same PR as Core adapter added |
| DI registration complexity | **Low** — single file to edit | `ServiceCollectionExtensions.cs` — one file, explicit registrations |
| Test regression | **Medium** — 8 test files adapt/remove | Adapt tests to use Core facade mocks; remove tests for removed services |

---

## 9. Recommended Migration Order (Layers)

| Layer | What | Risk | Effort |
|-------|------|------|--------|
| **0. Core FFI Wrapper** | New C# project wrapping `warehouse_ffi.dll` with SafeHandle, error mapping, IDisposable | Low | 2-3 days |
| **1. Bootstrap + Auth** | Replace `BootstrapOrchestrationService`, `AuthContextRefreshService` with Core bootstrap/refresh_identity | Low | 2-3 days |
| **2. Directory (Catalog)** | Replace `DirectoryWorkspaceService` + 6 ViewModels with Core catalog facade. Remove 3 SQLite tables. | Medium | 3-5 days |
| **3. Balances** | Replace `BalanceService` → Core balances facade. Remove 1 SQLite table. | Low | 1-2 days |
| **4. Operations** | Replace `OperationService` → Core operations facade. Remove 1 SQLite table. | Low | 1-2 days |
| **5. Documents** | Replace `DocumentPrintService` → Core documents facade. Keep PrintedDocuments tables. | Medium | 2-3 days |
| **6. Sync Engine** | Remove `RefreshOrchestrator`, `SyncStateService`. Core sync engine handles all. | Low | 1 day |
| **7. Cleanup** | Remove `Integrations.Sync` project, old migrations, old SQLite tables. | Low | 1-2 days |

**Total estimated: 12-20 days** for a single developer, vs **months** to write 13+ WPF screens from scratch for a new Desktop client.

---

## 10. Decision Gate

**Proceed with migration if ALL are true:**

- [x] Fewer than 25% of ViewModels affected — **TRUE** (4/41 = 9.8%)
- [x] AI services have zero or trivial warehouse domain coupling — **TRUE** (only ReadOnlyDirectoryToolService needs adapter)
- [x] Rust Core FFI DLL compiles and tests pass — **TRUE** (40/40 tests pass, release DLL built)
- [x] Clear KEEP/DISCARD boundary for SQLite tables — **TRUE** (16 keep, 10 discard, 2 borderline)
- [ ] Real stand smoke test of Core against SyncServer passes — **PENDING** (stand availability needed)

---

## Appendix A: Complete File Inventory

### Files to REMOVE (29 files):

**Integrations.Sync project (18 files):**
- `Clients/CatalogReadClient.cs`, `Clients/CatalogAdminClient.cs`, `Clients/AuthContextClient.cs`, `Clients/BootstrapSyncClient.cs`, `Clients/SyncDiagnosticsClient.cs`, `Clients/DeviceTokenValidator.cs`, `Clients/CatalogJsonMapper.cs`
- `Models/AuthContextResponse.cs`, `Models/BootstrapSyncResponse.cs`, `Models/BootstrapSyncResult.cs`, `Models/CatalogItemResponse.cs`, `Models/CategoryResponse.cs`, `Models/UnitResponse.cs`, `Models/CatalogItemUpsertRequest.cs`, `Models/CatalogCategoryUpsertRequest.cs`, `Models/CatalogUnitUpsertRequest.cs`, `Models/BatchRequests.cs`
- `Serialization/JsonDefaults.cs`

**Domain contracts (6 files):**
- `Contracts/IBalanceRepository.cs`, `Contracts/IDirectoryRepository.cs`, `Contracts/IDirectoryWorkspaceRepository.cs`, `Contracts/IOperationHistoryRepository.cs`, `Contracts/IPrintedDocumentRepository.cs`, `Contracts/ISiteRepository.cs`

**Infrastructure SQLite repositories (6 files):**
- `Repositories/SqliteBalanceRepository.cs`, `Repositories/SqliteDirectoryRepository.cs`, `Repositories/SqliteDirectoryWorkspaceRepository.cs`, `Repositories/SqliteOperationHistoryRepository.cs`, `Repositories/SqlitePrintedDocumentRepository.cs`, `Repositories/SqliteSiteRepository.cs`

**Services to remove (3 files):**
- `Services/DirectoryWorkspaceService.cs`, `Services/RefreshOrchestrator.cs`, `Services/SyncStateService.cs`

(Note: the `Services/` files count toward service removal; repository interfaces and implementations are separate.)

### Files to ADAPT (7 files):

- `Services/BalanceService.cs` — swap `IBalanceRepository` → Core facade
- `Services/OperationService.cs` — swap `IOperationHistoryRepository` → Core facade
- `Services/DocumentPrintService.cs` — swap repos → Core facade
- `Services/ReadOnlyDirectoryToolService.cs` — swap HTTP clients → Core facade
- `ViewModels/Directory/TreePageViewModel.cs` — swap repo → Core facade
- `ViewModels/Documents/DocumentsPrintPageViewModel.cs` — swap repo → Core facade
- `ViewModels/Settings/LogsDiagnosticsViewModel.cs` — swap repo → Core facade

### Files to CREATE (2-3 files):

- `Core.Interop/CoreHandle.cs` — C# SafeHandle wrapper for `warehouse_ffi.dll`
- `Core.Interop/CoreErrorDto.cs` — error struct mapping
- `Adapters/CoreBalanceRepositoryAdapter.cs` (or similar) — adapter implementing `IBalanceRepository` via Core FFI

### All other ~170 source files: UNCHANGED.
