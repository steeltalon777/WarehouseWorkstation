# ADR-0001: Multi-project layered solution

## Status
Accepted

## Context
The repository is a desktop workstation with multiple concerns: WPF UI, application workflows, local persistence, external integrations, and core domain models.

A single project would mix these responsibilities and make both human maintenance and AI-assisted navigation harder.

## Decision
Use a multi-project solution with explicit roles:
- `App`
- `Presentation`
- `Application`
- `Domain`
- `Infrastructure`
- `Integrations.Sync`
- `Integrations.AI`
- `Shared`
- separate `tests/` projects

## Consequences

Pros:
- Clear architectural boundaries.
- Easier DI registration and dependency direction.
- Easier for AI tools to identify where logic belongs.
- Lower risk of UI, persistence, and transport logic mixing.

Cons:
- More projects and references to manage.
- Some coordination overhead for small changes.

## Alternatives Considered

### Option 1
Single WPF project with folders only.

Why not chosen:
- Too easy to mix UI, orchestration, and persistence concerns.

### Option 2
Feature folders inside fewer projects.

Why not chosen:
- Current codebase already benefits from explicit layer-level separation across projects.
