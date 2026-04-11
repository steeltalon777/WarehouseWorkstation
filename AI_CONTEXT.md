# AI Context

## System Architecture
This repository is a desktop client, not a backend service.

Canonical layer flow:
- `App` bootstraps host and shell
- `Presentation` contains WPF views and MVVM view models
- `Application` contains orchestration logic and service contracts
- `Infrastructure` contains local persistence implementations
- `Integrations.*` contain typed HTTP clients for external systems
- `Domain` and `Shared` contain core models and generic result types

## Backend Rules
There is no internal backend/API in this repo.

Treat `Application` as the service layer for all workflow logic.

Put logic here:
- settings orchestration
- diagnostics orchestration
- token estimation
- time context generation
- model profile selection
- attachment intake classification
- chat/session orchestration

Do not put workflow logic here:
- `Presentation`
- `App/Bootstrap`
- integration clients

## Database Rules
There is no database in the current implementation.

Current persistence:
- non-secret settings: JSON file in `%AppData%`
- secrets: DPAPI-protected file in `%AppData%`
- chat/session state: in-memory store only

Rules:
- do not treat local storage as source of truth for warehouse data
- do not store secrets inside `settings.json`
- do not add domain warehouse persistence to local storage unless explicitly designed

## Layered Architecture
### API
No internal HTTP API exists.

Closest boundary:
- WPF shell and view models
- external integration clients for remote APIs

### Services
`src/WarehouseAIWorkstation.Application`

This is the main orchestration layer. Prefer adding new business/workflow services here.

### Repositories / Data
Current data-access responsibilities are split:
- `Infrastructure`: local settings and secrets
- `Integrations.*`: external HTTP clients
- `InMemoryChatSessionStore`: temporary chat state storage

### Models
- `Domain`: application models, enums, settings, chat entities
- `Shared`: `Result` wrappers and reusable primitives

## Client Rules
Current clients in the repo:
- WPF human client (`Presentation` + `App`)
- SyncServer typed client (`Integrations.Sync`)
- OpenAI-compatible diagnostics client (`Integrations.AI`)

Rules:
- `Presentation` must not create `HttpClient`
- `Presentation` must not do file persistence or low-level parsing
- all external calls must go through registered services and typed clients
- SyncServer role usage should stay least-privilege and read-mostly; see `docs/SYNCSERVER_API_MAP.md` and `docs/WORKSTATION_AUTHORIZATION_RULES.md`

## Architecture Constraints
- Active code is under `src/` and `tests/`; ignore the legacy top-level `WarehouseAIWorkstation/` folder.
- Keep secrets and regular settings separate.
- Keep UI thin.
- Keep transport code out of view models.
- Use `Result` / `Result<T>` for service and client outcomes.
- SyncServer remains the source of truth for warehouse data.
- Current chat layer prepares context only; live conversation sending is intentionally missing.
- Some application pages still use stub data services; do not mistake them for final business logic.
