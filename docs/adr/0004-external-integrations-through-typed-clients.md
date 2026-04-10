# ADR-0004: External integrations through typed clients

## Status
Accepted

## Context
The application integrates with SyncServer and an OpenAI-compatible provider.

If HTTP calls are spread across view models or random services, the repository becomes harder to reason about and harder to evolve safely.

## Decision
All external HTTP interactions go through typed integration clients registered in DI:
- `ISyncDiagnosticsClient` / `SyncDiagnosticsClient`
- `IAiProviderDiagnosticsClient` / `OpenAiCompatibleDiagnosticsClient`

Application services orchestrate these clients and expose `Result`-based outcomes upward.

## Consequences

Pros:
- Clear transport boundary.
- No `HttpClient` in presentation code.
- Easier retry/error policy evolution later.
- Better testability and AI-assisted navigation.

Cons:
- More DTO/result models.
- Another layer between UI and remote APIs.

## Alternatives Considered

### Option 1
Call remote endpoints directly from view models.

Why not chosen:
- Violates separation of concerns.

### Option 2
Hide all integrations inside one generic gateway early.

Why not chosen:
- Current repository only needs a small, explicit client set.
