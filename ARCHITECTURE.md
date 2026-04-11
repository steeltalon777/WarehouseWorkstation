# Architecture

## System Overview
Warehouse AI Workstation is a desktop application for AI-assisted warehouse analysis.

It is not a web server. The repository contains a WPF client that:
- manages settings and secrets locally
- validates connectivity to external systems
- documents and consumes SyncServer contracts for directory, operation, balance, and report workflows
- prepares chat sessions, prompt context, model profile metadata, and attachment intake state
- is designed to evolve into a tool-gated AI workstation

## High-Level Architecture
Current runtime flow:

User
-> WPF Shell / Presentation
-> Application Services
-> Infrastructure Stores and Integration Clients
-> Local AppData and External APIs

Mapped to classical layered terms:
- Client: WPF UI
- API / application boundary: ViewModels and service contracts
- Service layer: `WarehouseAIWorkstation.Application`
- Repository / data layer: `WarehouseAIWorkstation.Infrastructure` and explicit integration clients
- Database: not present yet; local storage is JSON + DPAPI, not a database

## Application Layers
### App bootstrap layer
Project: `src/WarehouseAIWorkstation.App`

Responsibilities:
- WPF startup
- host creation via `Microsoft.Extensions.Hosting`
- DI registration
- shell window creation
- status bar initialization

Key files:
- `App.xaml.cs`
- `Bootstrap/HostingExtensions.cs`
- `Bootstrap/ServiceCollectionExtensions.cs`
- `Bootstrap/NavigationExtensions.cs`
- `ShellWindow.xaml`

### Presentation layer
Project: `src/WarehouseAIWorkstation.Presentation`

Responsibilities:
- views and view models
- page-level UI state
- shell navigation
- binding helpers and converters
- status bar and notification center

Rules:
- no direct `HttpClient`
- no direct settings file persistence
- no direct secret storage
- no low-level parsing logic

### Application layer
Project: `src/WarehouseAIWorkstation.Application`

Responsibilities:
- orchestration contracts and services
- settings and diagnostics workflows
- navigation service
- chat foundation services
- in-memory chat/session store
- validators

Current major services:
- `SettingsService`
- `DiagnosticsService`
- `NavigationService`
- `TimeContextService`
- `TokenEstimatorService`
- `AttachmentIntakeRouter`
- `ModelProfileService`
- `PromptContextBuilder`
- `InMemoryChatSessionStore`

### Infrastructure layer
Project: `src/WarehouseAIWorkstation.Infrastructure`

Responsibilities:
- local settings persistence
- local protected secret storage
- shared JSON serialization defaults

Current stores:
- `JsonSettingsStore`
- `LocalProtectedSecretStore`

### Integration layer
Projects:
- `src/WarehouseAIWorkstation.Integrations.Sync`
- `src/WarehouseAIWorkstation.Integrations.AI`

Responsibilities:
- typed HTTP clients for external systems
- response DTOs / result models
- transport-level error handling

Current clients:
- `SyncDiagnosticsClient`
- `AuthContextClient`
- `CatalogReadClient`
- `DeviceTokenValidator`
- `OpenAiCompatibleDiagnosticsClient`

### Domain and shared models
Projects:
- `src/WarehouseAIWorkstation.Domain`
- `src/WarehouseAIWorkstation.Shared`

Responsibilities:
- settings models
- chat/session/message/attachment models
- AI model profile and token estimate models
- page state enums
- generic `Result` wrappers

## Data Model
Core local models:
- `AppSettings`: non-secret runtime configuration.
- `SecretSettings`: secret values loaded separately from settings.
- `ChatSession`: chat metadata, mode, context counters.
- `ChatMessage`: session-scoped messages with estimated token usage.
- `ChatAttachment`: file metadata, intake mode, processing status.
- `ModelProfile`: model identity + capabilities.
- `TimeContext`: formatted local time and prompt block.
- `TokenEstimate`: approximate token usage and warning levels.
- `DiagnosticsSummary`: aggregated Sync and AI diagnostics results.

Storage model today:
- `settings.json`: non-secret settings in `%AppData%/WarehouseAIWorkstation`
- `secrets.dat`: DPAPI-protected secrets in `%AppData%/WarehouseAIWorkstation`
- chat state: in-memory only via `InMemoryChatSessionStore`

## Data Flow
### Settings flow
Settings page
-> `SettingsPageViewModel`
-> `ISettingsService`
-> `ISettingsStore` + `ISecretStore`
-> `%AppData%` files

### Diagnostics flow
Diagnostics page
-> `DiagnosticsPageViewModel`
-> `IDiagnosticsService`
-> typed integration clients
-> SyncServer / AI provider

### Chat foundation flow
Chat page
-> `ChatWorkspaceViewModel`
-> time/token/profile/context services + in-memory session store
-> derived context snapshot and request model

## Architectural Principles
- `src/` projects define the active architecture; ignore the top-level legacy WPF template folder.
- UI stays thin. Business/workflow logic belongs in `Application`.
- Local storage is not the source of truth for warehouse data.
- Secrets are stored separately from settings.
- External HTTP calls go only through integration clients.
- SyncServer access should default to least privilege and read-mostly user roles.
- Failures are expressed with `Result` / `Result<T>` rather than unhandled exceptions crossing layer boundaries.
- Current chat implementation prepares context but does not send live model requests yet.

## External Integrations
### SyncServer
Current typed-client coverage:
- `GET /api/v1/health`
- `GET /api/v1/ready`
- `GET /api/v1/auth/context`
- `GET /api/v1/catalog/read/*`
- `GET /api/v1/catalog/units`
- `GET /api/v1/catalog/sites`
- `POST /api/v1/ping`

Documented target workstation scope:
- directories / catalog browse
- operations
- balances
- reports

Authorization posture:
- prefer `observer` for AI and site-scoped users
- use `storekeeper` only when a human actually needs operation drafting
- keep `chief_storekeeper` and `root` outside routine workstation usage
- keep device-token flows separate from user-token flows

Reference docs:
- `docs/SYNCSERVER_API_MAP.md`
- `docs/WORKSTATION_AUTHORIZATION_RULES.md`

### AI provider
Current diagnostics endpoint:
- `GET /v1/models` for OpenAI-compatible providers

### Local OS integration
- Windows DPAPI for secret protection
- `%AppData%` for local persisted settings/secrets

## Future Architecture
Planned but not implemented yet:
- `IAiConversationService`
- request/response chat orchestration
- prompt injection using prepared context snapshots
- tool registry and tool execution workflows
- OCR and document parsing pipeline
- persistent chat history store
- richer attachment processing and evidence extraction
