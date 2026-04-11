# Workstation Authorization Rules

Recommended authorization policy for `WarehouseAIWorkstation`.

This file translates the SyncServer role model into a practical workstation policy.

## Goal

The workstation is intended for:
- directory browsing and analysis
- operations review
- balances and reports

Default security posture:
- least privilege
- read-mostly access
- no routine use of root identities
- no AI write access

## Role Model

Backend roles:
- `root` = global authority
- `chief_storekeeper` = global business supervisor
- `storekeeper` = operational user
- `observer` = read-only user

## Identity Types Used by This Client

### Human session

Local secret:
- `HumanUserToken`

Header:
- `X-User-Token`

Purpose:
- interactive human session in the desktop client

### AI Sync user

Local secret:
- `AiSyncUserToken`

Header:
- `X-User-Token`

Purpose:
- dedicated non-human identity for AI-assisted read tools and diagnostics

### Device identity

Local secret:
- `AiSyncDeviceToken`

Header:
- `X-Device-Token`

Purpose:
- device-token diagnostics and future device sync flows

## Recommended Default Policy

### 1. AI identity must be read-only

Recommended role:
- `observer`

Why:
- the workstation AI should inspect data, summarize, and suggest actions
- it must not create users, rotate tokens, change catalog data, submit operations, or mutate balances

Recommended scope flags for AI user:
- `can_view = true`
- `can_operate = false`
- `can_manage_catalog = false`

### 2. Site users should normally be read-only

Recommended role for ordinary site users:
- `observer`

Default scope flags:
- `can_view = true`
- `can_operate = false`
- `can_manage_catalog = false`

Exception policy:
- grant broader rights only when there is a specific business process that requires it
- prefer granting rights to a small set of named users, not all site users

### 3. `storekeeper` is an exception role, not the default

Use `storekeeper` only when a real human user must:
- create draft operations
- edit own drafts
- work with operational flows beyond read-only browsing

Do not use `storekeeper` for:
- AI user accounts
- routine browse-only workplace accounts

### 4. `chief_storekeeper` should stay supervisory

Use `chief_storekeeper` only for:
- supervisors who really need cross-site visibility
- exceptional catalog or operation approval scenarios

Do not use `chief_storekeeper` as the default workstation role.

### 5. `root` is bootstrap/admin only

Use `root` only for:
- user bootstrap
- access-scope administration
- token rotation
- emergency administration

Do not use `root` for day-to-day workstation usage.

## Endpoint Policy by Identity

| Endpoint group | Human session | AI Sync user | Device token |
|---|---|---|---|
| `/auth/me`, `/auth/sites`, `/auth/context` | allowed | allowed | not applicable |
| `/catalog/read/*`, `/catalog/sites`, `/catalog/units` | allowed | allowed | not applicable |
| `/operations` read | allowed | allowed only if needed for read analysis | not applicable |
| `/operations` write / submit / cancel | by exception, human only | forbidden | not applicable |
| `/balances*` | allowed | allowed | not applicable |
| `/reports/*` | allowed | allowed | not applicable |
| `/catalog/admin/*` | by exception for supervisors only | forbidden | not applicable |
| `/admin/*` | bootstrap/admin only | forbidden | not applicable |
| `/recipients/*` read | allowed if business flow needs it | allowed only if analysis requires it | not applicable |
| `/recipients/*` write | by exception, human only | forbidden | not applicable |
| `/ping`, `/push`, `/pull` | not applicable | not applicable | allowed only for device-token scenarios |

## Role Matrix by Business Area

| Business area | `observer` | `storekeeper` | `chief_storekeeper` | `root` | Workstation recommendation |
|---|---|---|---|---|---|
| Auth context / site discovery | read | read | read | full | enabled |
| Directory browse | read | read | read | full | enabled |
| Directory admin | no | no | yes | yes | disabled by default |
| Operations read | read | read | read | read | planned / allowed |
| Operations draft create/update | no | own drafts | broad | broad | human-only by exception |
| Operations submit | no | no | yes | yes | keep out of AI path |
| Balances | read | read | read | read | enabled |
| Reports | read | read | read | read | enabled |
| User / scope / token admin | no | no | limited or none by server policy | yes | admin-only |

## Site-Scope Rules

For site-scoped users, the safe default is:
- only explicit site assignments
- no global business role unless justified
- read-only scopes first

Recommended scope template for ordinary workstation users:

```json
{
  "site_id": 123,
  "can_view": true,
  "can_operate": false,
  "can_manage_catalog": false
}
```

Recommended scope template for an exceptional human operator:

```json
{
  "site_id": 123,
  "can_view": true,
  "can_operate": true,
  "can_manage_catalog": false
}
```

Avoid this for workstation defaults:

```json
{
  "site_id": 123,
  "can_view": true,
  "can_operate": true,
  "can_manage_catalog": true
}
```

## How This Should Affect the UI

Recommended UI behavior for this repository:
- directory, balance, and report screens should be safe for read-only identities
- operation creation or mutation should be hidden, feature-flagged, or explicitly gated
- catalog admin features should stay out of default AI and site-user flows
- admin endpoints should not be exposed in the normal workstation shell

## Rules for Stored Secrets

### `HumanUserToken`

Recommended:
- real employee token
- usually `observer`
- `storekeeper` only if that person truly needs operational drafting

### `AiSyncUserToken`

Required policy:
- dedicated non-human account
- `observer`
- no admin rights
- no catalog management
- no operation submission

### `AiSyncDeviceToken`

Recommended:
- configure only when device-token sync flows are used
- do not treat it as a substitute for `X-User-Token`

## Hard Rules for This Project

- AI must not use `root`.
- AI must not use `chief_storekeeper`.
- AI must not call `/admin/*`.
- AI must not call `/catalog/admin/*`.
- AI must not submit or cancel operations.
- Site users should default to read-only visibility.
- Any future write-capable tool must be added only with explicit product approval and a separate authorization review.

## Related Docs

- [SyncServer API Map](./SYNCSERVER_API_MAP.md)
- `README.md`
- `ARCHITECTURE.md`
