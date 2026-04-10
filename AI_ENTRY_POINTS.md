# AI Entry Points

## Application Entrypoints
This repository does not expose a server entrypoint. It is a WPF desktop application.

Primary startup files:
- `src/WarehouseAIWorkstation.App/App.xaml`
- `src/WarehouseAIWorkstation.App/App.xaml.cs`
- `src/WarehouseAIWorkstation.App/Bootstrap/HostingExtensions.cs`
- `src/WarehouseAIWorkstation.App/Bootstrap/ServiceCollectionExtensions.cs`
- `src/WarehouseAIWorkstation.App/Bootstrap/NavigationExtensions.cs`
- `src/WarehouseAIWorkstation.App/Bootstrap/WindowFactory.cs`
- `src/WarehouseAIWorkstation.App/ShellWindow.xaml`

## API Layer
No internal API/controller layer exists.

External API boundaries are implemented in:
- `src/WarehouseAIWorkstation.Integrations.Sync/Clients`
- `src/WarehouseAIWorkstation.Integrations.AI/Clients`

## Service Layer
Main application services live in:
- `src/WarehouseAIWorkstation.Application/Services`
- `src/WarehouseAIWorkstation.Application/Contracts`
- `src/WarehouseAIWorkstation.Application/Models`

Important service files:
- `SettingsService.cs`
- `DiagnosticsService.cs`
- `NavigationService.cs`
- `TimeContextService.cs`
- `TokenEstimatorService.cs`
- `AttachmentIntakeRouter.cs`
- `ModelProfileService.cs`
- `PromptContextBuilder.cs`
- `InMemoryChatSessionStore.cs`

## Repository / Data Layer
Local persistence:
- `src/WarehouseAIWorkstation.Infrastructure/Settings/JsonSettingsStore.cs`
- `src/WarehouseAIWorkstation.Infrastructure/Secrets/LocalProtectedSecretStore.cs`

External integrations:
- `src/WarehouseAIWorkstation.Integrations.Sync/Clients/SyncDiagnosticsClient.cs`
- `src/WarehouseAIWorkstation.Integrations.AI/Clients/OpenAiCompatibleDiagnosticsClient.cs`

Temporary state store:
- `src/WarehouseAIWorkstation.Application/Services/InMemoryChatSessionStore.cs`

## Models / Entities
Core model paths:
- `src/WarehouseAIWorkstation.Domain/Settings`
- `src/WarehouseAIWorkstation.Domain/Chat`
- `src/WarehouseAIWorkstation.Domain/Attachments`
- `src/WarehouseAIWorkstation.Domain/AI`
- `src/WarehouseAIWorkstation.Domain/Time`
- `src/WarehouseAIWorkstation.Application/Models`
- `src/WarehouseAIWorkstation.Shared/Results`

## Presentation Layer
Main WPF view model paths:
- `src/WarehouseAIWorkstation.Presentation/ViewModels/Shell`
- `src/WarehouseAIWorkstation.Presentation/ViewModels/Settings`
- `src/WarehouseAIWorkstation.Presentation/ViewModels/Diagnostics`
- `src/WarehouseAIWorkstation.Presentation/ViewModels/Chat`
- `src/WarehouseAIWorkstation.Presentation/ViewModels/Attachments`

Main view paths:
- `src/WarehouseAIWorkstation.Presentation/Views`

## Configuration
There is no checked-in `appsettings.json`.

Runtime configuration comes from:
- `%AppData%/WarehouseAIWorkstation/settings.json`
- `%AppData%/WarehouseAIWorkstation/secrets.dat`

## Tests
- `tests/WarehouseAIWorkstation.UnitTests`
- `tests/WarehouseAIWorkstation.IntegrationTests`

Current tests are minimal placeholders and mainly confirm solution/test wiring.

## Ignore for Architecture Work
- `WarehouseAIWorkstation/` top-level folder: old WPF template project not included in `WarehouseAIWorkstation.sln`
