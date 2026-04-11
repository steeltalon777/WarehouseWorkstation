# Warehouse AI Workstation

## Project Overview
Warehouse AI Workstation is a desktop AI workstation for warehouse analysis and read-heavy work with warehouse directories, operations, and balances.

It is a .NET 8 WPF application that combines:
- a shell-based desktop UI
- application services for settings, diagnostics, navigation, and chat foundation
- local infrastructure for settings and secret storage
- integration clients for SyncServer and an OpenAI-compatible AI provider

Current repository focus:
- shell and navigation
- settings and diagnostics
- chat/session foundation
- attachment intake routing
- SyncServer contract documentation for workstation authorization and endpoint usage
- architecture for later AI orchestration

Not implemented yet:
- live AI conversation requests
- tool calling
- OCR and document parsing
- persistent chat history database

## Architecture Overview
High-level flow in the current solution:

User -> WPF Shell -> Presentation ViewModels -> Application Services -> Infrastructure / Integration Clients -> Local AppData or External APIs

Main external dependencies:
- SyncServer diagnostics endpoints
- OpenAI-compatible provider diagnostics endpoint
- local `%AppData%/WarehouseAIWorkstation` storage

## Tech Stack
- .NET 8
- WPF
- MVVM via CommunityToolkit.Mvvm
- Microsoft.Extensions.Hosting
- Microsoft.Extensions.DependencyInjection
- FluentValidation
- Serilog
- HttpClient / Microsoft.Extensions.Http
- System.Text.Json
- Windows DPAPI via `ProtectedData`
- xUnit for tests

## Project Structure
```text
WarehouseAIWorkstation.sln
src/
  WarehouseAIWorkstation.App/
  WarehouseAIWorkstation.Presentation/
  WarehouseAIWorkstation.Application/
  WarehouseAIWorkstation.Domain/
  WarehouseAIWorkstation.Infrastructure/
  WarehouseAIWorkstation.Integrations.Sync/
  WarehouseAIWorkstation.Integrations.AI/
  WarehouseAIWorkstation.Shared/
tests/
  WarehouseAIWorkstation.UnitTests/
  WarehouseAIWorkstation.IntegrationTests/
docs/
  adr/
```

Notes:
- Canonical solution code lives under `src/` and `tests/`.
- The top-level `WarehouseAIWorkstation/` folder is a legacy template artifact and is not part of the active solution.

## Installation / Setup
Prerequisites:
- Windows
- .NET SDK 8

Restore and build:
```powershell
dotnet restore WarehouseAIWorkstation.sln
dotnet build WarehouseAIWorkstation.sln
```

Run tests:
```powershell
dotnet test WarehouseAIWorkstation.sln
```

## Running the Project
Run the desktop app:
```powershell
dotnet run --project src/WarehouseAIWorkstation.App/WarehouseAIWorkstation.App.csproj
```

At runtime, settings and secrets are stored under:
- `%AppData%/WarehouseAIWorkstation/settings.json`
- `%AppData%/WarehouseAIWorkstation/secrets.dat`

## Main Modules
- `WarehouseAIWorkstation.App`: WPF startup, host bootstrap, DI registration, shell window creation.
- `WarehouseAIWorkstation.Presentation`: Views, ViewModels, converters, UI resources, shell layout.
- `WarehouseAIWorkstation.Application`: service contracts, orchestration services, validators, in-memory chat/session store, prompt/context builders.
- `WarehouseAIWorkstation.Domain`: core models for settings, chat, attachments, model profiles, token estimates, and page states.
- `WarehouseAIWorkstation.Infrastructure`: local settings persistence and protected secret storage.
- `WarehouseAIWorkstation.Integrations.Sync`: SyncServer diagnostics client and DTOs.
- `WarehouseAIWorkstation.Integrations.AI`: OpenAI-compatible diagnostics client and DTOs.
- `WarehouseAIWorkstation.Shared`: generic `Result` models and common helpers.

## API Overview
There is no internal HTTP API in this repository.

The application talks to external systems only through typed integration clients.

Current SyncServer typed-client coverage:
- `/api/v1/health`
- `/api/v1/ready`
- `/api/v1/auth/context`
- `/api/v1/catalog/read/*`
- `/api/v1/catalog/units`
- `/api/v1/catalog/sites`
- `/api/v1/ping` for device-token validation

Target workstation SyncServer scope documented in this repo:
- directories / catalog browse
- operations
- balances
- reports

Reference docs:
- `docs/SYNCSERVER_API_MAP.md`
- `docs/WORKSTATION_AUTHORIZATION_RULES.md`

## Useful Starting Points
- App startup: `src/WarehouseAIWorkstation.App/App.xaml.cs`
- DI bootstrap: `src/WarehouseAIWorkstation.App/Bootstrap/ServiceCollectionExtensions.cs`
- Shell window: `src/WarehouseAIWorkstation.App/ShellWindow.xaml`
- Navigation service: `src/WarehouseAIWorkstation.Application/Services/NavigationService.cs`
- Settings service: `src/WarehouseAIWorkstation.Application/Services/SettingsService.cs`
- Diagnostics service: `src/WarehouseAIWorkstation.Application/Services/DiagnosticsService.cs`
- Chat foundation: `src/WarehouseAIWorkstation.Presentation/ViewModels/Chat/ChatWorkspaceViewModel.cs`

## Related Docs
- `ARCHITECTURE.md`
- `INDEX.md`
- `AI_CONTEXT.md`
- `AI_ENTRY_POINTS.md`
- `MEMORY.md`
- `docs/SYNCSERVER_API_MAP.md`
- `docs/WORKSTATION_AUTHORIZATION_RULES.md`
- `docs/adr/`
