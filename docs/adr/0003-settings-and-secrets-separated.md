# ADR-0003: Settings and secrets separated

## Status
Accepted

## Context
The application needs runtime configuration plus sensitive credentials for Sync and AI access.

Storing everything in one plain JSON file would expose secrets and blur configuration boundaries.

## Decision
Separate regular settings from secrets:
- `AppSettings` persisted as JSON in `%AppData%/WarehouseAIWorkstation/settings.json`
- secrets persisted separately through `ISecretStore` in `%AppData%/WarehouseAIWorkstation/secrets.dat`
- Windows DPAPI is used for secret protection

## Consequences

Pros:
- Better separation of concerns.
- Secrets are not stored inside the plain settings file.
- Settings remain human-readable.
- UI and services can treat secrets differently from non-secrets.

Cons:
- Two storage paths instead of one.
- Platform assumption: current secret protection targets Windows.

## Alternatives Considered

### Option 1
Store secrets directly in `settings.json`.

Why not chosen:
- Weak security and poor separation.

### Option 2
Introduce a full enterprise secret manager now.

Why not chosen:
- Not necessary at current application stage.
