# Index

## Project Overview
Warehouse AI Workstation is a .NET 8 WPF desktop application for AI-assisted warehouse analysis through SyncServer and an external AI provider.

## Architecture Overview
Active solution architecture:
- App bootstrap
- Presentation (WPF + MVVM)
- Application services
- Infrastructure stores
- Integration clients
- Domain and shared models

## Tech Stack
- .NET 8
- WPF
- CommunityToolkit.Mvvm
- Microsoft.Extensions.Hosting / DI
- FluentValidation
- Serilog
- HttpClient
- System.Text.Json
- Windows DPAPI
- xUnit

## Application Structure
- `src/WarehouseAIWorkstation.App`
- `src/WarehouseAIWorkstation.Presentation`
- `src/WarehouseAIWorkstation.Application`
- `src/WarehouseAIWorkstation.Domain`
- `src/WarehouseAIWorkstation.Infrastructure`
- `src/WarehouseAIWorkstation.Integrations.Sync`
- `src/WarehouseAIWorkstation.Integrations.AI`
- `src/WarehouseAIWorkstation.Shared`
- `tests/`

Ignore:
- top-level `WarehouseAIWorkstation/` legacy template folder; it is not part of the solution.

## Main Modules
- Shell and navigation
- Settings and secret storage
- Diagnostics
- Chat/session foundation
- Attachment intake routing
- Recommendations, evidence, tool log placeholder pages

## Entry Points
- `src/WarehouseAIWorkstation.App/App.xaml.cs`
- `src/WarehouseAIWorkstation.App/Bootstrap/HostingExtensions.cs`
- `src/WarehouseAIWorkstation.App/Bootstrap/ServiceCollectionExtensions.cs`
- `src/WarehouseAIWorkstation.App/ShellWindow.xaml`

## Important Models
- `AppSettings`
- `SecretSettings`
- `ChatSession`
- `ChatMessage`
- `ChatAttachment`
- `ModelProfile`
- `TimeContext`
- `TokenEstimate`
- `DiagnosticsSummary`
- `ConversationTurnRequest`
- `ConversationTurnResult`

## Important Services
- `SettingsService`
- `DiagnosticsService`
- `NavigationService`
- `TimeContextService`
- `TokenEstimatorService`
- `AttachmentIntakeRouter`
- `ModelProfileService`
- `PromptContextBuilder`
- `InMemoryChatSessionStore`
- `SyncDiagnosticsClient`
- `AuthContextClient`
- `CatalogReadClient`
- `DeviceTokenValidator`
- `OpenAiCompatibleDiagnosticsClient`

## Future Modules
- `IAiConversationService`
- chat orchestration
- tool execution gateway
- document parsing / OCR
- persistent chat history

## Architecture Decisions
- `docs/adr/0001-multi-project-layered-solution.md`
- `docs/adr/0002-host-based-wpf-bootstrap-and-di.md`
- `docs/adr/0003-settings-and-secrets-separated.md`
- `docs/adr/0004-external-integrations-through-typed-clients.md`
- `docs/adr/0005-conversation-foundation-before-live-chat.md`

## Stage Docs
- `docs/STAGE1_REPORT.md`
- `docs/STAGE2_BOOTSTRAP_ROOT_SETUP_TZ.md`

## SyncServer Contract Docs
- `docs/SYNCSERVER_API_MAP.md`
- `docs/WORKSTATION_AUTHORIZATION_RULES.md`

Notes:
- target workstation scope is directories, operations, balances, and reports
- default authorization model is least-privilege and read-mostly
- site users should normally be read-only
