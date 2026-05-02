# Memory

## System Architecture
Warehouse AI Workstation uses a multi-project desktop architecture:
- WPF shell and page navigation in `App` + `Presentation`
- orchestration services in `Application`
- core models in `Domain`
- local persistence in `Infrastructure`
- remote diagnostics integrations in `Integrations.*`
- generic result wrappers in `Shared`

## Core Entities
Primary settings/configuration entities:
- `AppSettings`
- `SecretSettings`
- `AppSecretNames`
- `BootstrapConfig`

Primary chat entities:
- `ChatSession`
- `ChatMessage`
- `ChatAttachment`
- `ChatWorkspaceState`

Primary AI/context entities:
- `ModelProfile`
- `ModelCapabilities`
- `TimeContext`
- `TokenEstimate`
- `ConversationTurnRequest`
- `ConversationTurnResult`
- `ConversationContextSnapshot`
- `AiExecutionSession`, `AiEvidence`, `AiRecommendation`, `AiRequestDraft`, `AiToolLogEntry`

Primary directory entities:
- `Item`, `Category`, `Unit`
- `DirectoryBatchChange`, `DirectoryBatchPreview`

Primary operations/balances/document entities:
- `OperationHistoryEntry`
- `BalanceRow`
- `PrintedDocument`, `PrintSnapshot`

Primary diagnostics entities:
- `SyncCheckResult`
- `SyncAuthIdentityResult`
- `AiProviderCheckResult`
- `DiagnosticsSummary`

## Data Model Decisions
- Non-secret settings are stored separately from secrets.
- Secrets use Windows DPAPI and are not placed into `settings.json`.
- Chat/session state is currently in-memory, not persisted.
- Token usage is approximate, not provider-accurate.
- Attachment intake stores classification metadata but not parsed content yet.
- SQLite used for persistent business cache (balances, operations, documents, AI sessions).
- Printed document HTML is stored in SQLite for preview; PDF is generated on demand via QuestPDF.

## API Design
There is no internal API.

External API access rules:
- SyncServer access goes through typed client classes.
- SyncServer auth/catalog contracts are documented in `docs/SYNCSERVER_API_MAP.md`.
- Workstation authorization policy is documented in `docs/WORKSTATION_AUTHORIZATION_RULES.md`.
- AI provider diagnostics go through `OpenAiCompatibleDiagnosticsClient`.
- Application services consume typed clients and return `Result` objects.

## Business Rules
- SyncServer is the warehouse source of truth.
- Local app storage exists only for client settings, secrets, and temporary client state.
- Workstation Sync access should default to read-only / least-privilege roles.
- Presentation must stay free of transport and storage concerns.
- Chat orchestration is not live yet; current code prepares session state and prompt context only.
- AI execution is explicit-run only, with approval guard and navigation block during active runs.

## Known Pitfalls (current as of Phase 4)
- `BalanceService.RefreshBalancesFromSyncAsync` is a stub — no SyncServer balance API exists yet.
- `DocumentPrintService.ParseOperationFromDocument` fetches from repo but may return placeholder if not found.
- Chat streaming messages don't render in UI during streaming (added to `ChatMessages` but Dispatcher timing).
- No stale-cleanup mechanism exists for old evidence/recommendations/request drafts.
- No CI/CD pipeline in place (GitHub Actions workflow created but not tested).
- Live AI conversation, tool calling, OCR, and persistent chat history remain unimplemented per ADR-0005.

## Test Status (Phase 4)
- **117 tests passing**: 105 unit + 9 integration + 3 UI (FlaUI)
- **3 UI smoke tests**: app launches, login window appears, close button works
- WPF smoke gate (view creation validation) not yet implemented
- Full acceptance scenarios from `STAGE7_ACCEPTANCE_SCENARIOS.md` not yet automated

## Future Architecture
Expected next steps:
- add `IAiConversationService` live implementation
- implement live AI request/response orchestration
- inject prepared system/runtime context into conversation turns
- add tool execution workflows
- add OCR/document parsing pipeline
- replace in-memory chat state with real persistence when requirements stabilize
