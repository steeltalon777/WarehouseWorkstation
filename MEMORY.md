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

## API Design
There is no internal API.

External API access rules:
- SyncServer access goes through `SyncDiagnosticsClient`.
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

## Known Pitfalls
- The repo contains a top-level `WarehouseAIWorkstation/` legacy template project; ignore it.
- `src/WarehouseAIWorkstation.Application/Class1.cs` is a leftover template artifact and not part of the intended architecture.
- Several pages still rely on stub workflow services for demo data.
- Tests are present but minimal.
- Some UI strings are currently in rough state; architecture docs should follow solution structure, not localized labels.

## Future Architecture
Expected next steps:
- add `IAiConversationService`
- implement live AI request/response orchestration
- inject prepared system/runtime context into conversation turns
- add tool execution workflows
- add OCR/document parsing pipeline
- replace in-memory chat state with real persistence when requirements stabilize
