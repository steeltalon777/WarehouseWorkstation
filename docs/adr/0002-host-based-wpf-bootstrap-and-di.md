# ADR-0002: Host-based WPF bootstrap and DI

## Status
Accepted

## Context
The application needs service registration, typed HTTP clients, view model composition, and logging.

Traditional manual WPF bootstrap makes service wiring harder to scale as more workflows are added.

## Decision
Use `Microsoft.Extensions.Hosting` and standard DI as the application bootstrap mechanism.

The active bootstrap path is:
- `App.xaml.cs`
- `HostingExtensions`
- `ServiceCollectionExtensions`
- `NavigationExtensions`
- `WindowFactory`

## Consequences

Pros:
- Consistent service registration.
- Simple typed `HttpClient` registration.
- Clean app startup path.
- Easier future expansion for orchestration services.

Cons:
- More infrastructure than a minimal WPF app.
- Startup flow is spread across several files instead of one.

## Alternatives Considered

### Option 1
Manual construction of all services and view models in `App.xaml.cs`.

Why not chosen:
- Becomes brittle as the number of services grows.

### Option 2
Static service locator without host builder.

Why not chosen:
- Hides dependencies and weakens architectural clarity.
