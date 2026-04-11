# SyncServer API Map

Practical technical map of how `WarehouseAIWorkstation` should talk to SyncServer.

Use this file when you need:
- real endpoint paths
- real headers
- auth expectations
- request / response shape overview
- workstation-specific usage notes
- current implementation status in this repo

This repository currently contains only the desktop client. It does not contain the SyncServer backend.

## Workstation Scope

Target business scope for this workstation:
- directories / catalog browsing
- operations review and, by exception, operation drafting
- balances and reports

Default client posture:
- least privilege
- read-mostly access
- site users should normally receive read-only access
- AI identity must stay read-only

## Base

- Base prefix: `/api/v1`
- OpenAPI docs: `/api/docs`
- OpenAPI JSON: `/api/openapi.json`

## Client Secret Mapping

`WarehouseAIWorkstation` already stores three Sync-related secrets:

| Local secret | Header | Recommended use |
|---|---|---|
| `HumanUserToken` | `X-User-Token` | interactive human session |
| `AiSyncUserToken` | `X-User-Token` | dedicated AI read-only identity |
| `AiSyncDeviceToken` | `X-Device-Token` | device sync diagnostics / future sync flows |

Recommended policy:
- `HumanUserToken` may represent a real employee session
- `AiSyncUserToken` should be a separate non-human service identity
- `AiSyncDeviceToken` should be configured only when device-token flows are actually needed

## Real Headers

### User auth

- `X-User-Token: <uuid>`

Used by:
- `/auth/*`
- `/admin/*`
- `/catalog/*`
- `/catalog/admin/*`
- `/operations/*`
- `/balances/*`
- `/reports/*`
- `/recipients/*`

### Device auth

- `X-Device-Token: <uuid>`

Used by:
- `/ping`
- `/push`
- `/pull`

### Optional auth context headers

- `X-Device-Id: <device_id>`
  - optional on `/auth/me`, `/auth/context`, `/auth/sync-user`
- `X-Site-Id: <site_id>`
  - required for `chief_storekeeper` on `/catalog/admin/*` as action context

### Common request header

- `Content-Type: application/json`

## Auth Modes

| Mode | Real Header(s) | Where Used |
|---|---|---|
| User token | `X-User-Token` | primary app/admin/catalog/operations/balances/reports/recipients |
| Device token | `X-Device-Token` | sync routes and optional auth context |

## Endpoint Groups

### Auth API

| Method | Path | Auth | Request | Response |
|---|---|---|---|---|
| `POST` | `/auth/sync-user` | root `X-User-Token` | user payload: `id`, `username`, `email`, `full_name`, `is_active`, `is_root=false`, `role`, `default_site_id` | `{status, user, synced_by}` with `user.user_token` |
| `GET` | `/auth/me` | `X-User-Token` | no body | `{user, device}` |
| `GET` | `/auth/sites` | `X-User-Token` | no body | `{is_root, available_sites}` |
| `GET` | `/auth/context` | `X-User-Token` | no body | `{user, role, is_root, default_site, available_sites, permissions_summary, device}` |

Notes:
- `sync-user` is root-only.
- `sync-user` cannot create or update root users.
- `auth/me` does not return `user_token`.

### Admin API

| Method | Path | Auth | Request | Response |
|---|---|---|---|---|
| `GET` | `/admin/roles` | `X-User-Token` | no body | `list[str]` |
| `GET` | `/admin/sites` | `X-User-Token` | query: `is_active`, `search`, `page`, `page_size` | `{sites, total_count, page, page_size}` |
| `POST` | `/admin/sites` | `X-User-Token` | `{code, name, is_active, description}` | `SiteResponse` |
| `PATCH` | `/admin/sites/{site_id}` | `X-User-Token` | partial site payload | `SiteResponse` |
| `GET` | `/admin/users` | root `X-User-Token` | query: `is_active`, `is_root`, `role`, `search`, `page`, `page_size` | `{users, total_count, page, page_size}` |
| `GET` | `/admin/users/{user_id}` | root `X-User-Token` | no body | `UserResponse` |
| `POST` | `/admin/users` | root `X-User-Token` | `UserCreate` | `UserResponse` |
| `PATCH` | `/admin/users/{user_id}` | root `X-User-Token` | `UserUpdate` | `UserResponse` |
| `DELETE` | `/admin/users/{user_id}` | root `X-User-Token` | no body | `UserResponse` (soft-deactivated) |
| `GET` | `/admin/users/{user_id}/sync-state` | root `X-User-Token` | no body | `{user, scopes}` with `user.user_token` |
| `PUT` | `/admin/users/{user_id}/scopes` | root `X-User-Token` | `{scopes:[{site_id, can_view, can_operate, can_manage_catalog}]}` | `list[UserAccessScopeResponse]` |
| `POST` | `/admin/users/{user_id}/rotate-token` | root `X-User-Token` | no body | `{user_id, username, user_token, generated_at}` |
| `GET` | `/admin/access/scopes` | root `X-User-Token` | query: `user_id`, `site_id`, `is_active`, `limit`, `offset` | `list[UserAccessScopeResponse]` |
| `POST` | `/admin/access/scopes` | root `X-User-Token` | `UserAccessScopeCreate` | `UserAccessScopeResponse` |
| `PATCH` | `/admin/access/scopes/{scope_id}` | root `X-User-Token` | `UserAccessScopeUpdate` | `UserAccessScopeResponse` |
| `GET` | `/admin/devices` | `X-User-Token` | query: `site_id`, `is_active`, `search`, `page`, `page_size` | `{devices, total_count, page, page_size}` |
| `POST` | `/admin/devices` | `X-User-Token` | `DeviceCreate` | `DeviceResponse` |
| `PATCH` | `/admin/devices/{device_id}` | `X-User-Token` | `DeviceUpdate` | `DeviceResponse` |
| `POST` | `/admin/devices/{device_id}/rotate-token` | `X-User-Token` | no body | `{device_id, device_token, generated_at}` |

### Catalog Read API

| Method | Path | Auth | Request | Response |
|---|---|---|---|---|
| `GET` | `/catalog/items` | `X-User-Token` | query: `updated_after`, `limit`, `site_id` | `{items, server_time, next_updated_after}` |
| `GET` | `/catalog/categories` | `X-User-Token` | query: `updated_after`, `limit`, `site_id` | `{categories, server_time, next_updated_after}` |
| `GET` | `/catalog/categories/tree` | `X-User-Token` | query: `site_id` | `list[CategoryTreeNode]` |
| `GET` | `/catalog/units` | `X-User-Token` | query: `updated_after`, `limit`, `site_id` | `{units, server_time, next_updated_after}` |
| `GET` | `/catalog/sites` | `X-User-Token` | query: `is_active` | `{sites, server_time}` |
| `GET` | `/catalog/read/items` | `X-User-Token` | query: `search`, `category_id`, `page`, `page_size`, `site_id` | `{items, total_count, page, page_size}` |
| `GET` | `/catalog/read/categories` | `X-User-Token` | query: `search`, `parent_id`, `page`, `page_size`, `include`, `items_preview_limit`, `site_id` | `{categories, total_count, page, page_size}` |
| `GET` | `/catalog/read/categories/{category_id}/items` | `X-User-Token` | query: `search`, `page`, `page_size`, `site_id` | `{items, total_count, page, page_size}` |
| `GET` | `/catalog/read/categories/{category_id}/children` | `X-User-Token` | query: `page`, `page_size`, `include`, `items_preview_limit`, `site_id` | `{categories, total_count, page, page_size}` |
| `GET` | `/catalog/read/categories/{category_id}/parent-chain` | `X-User-Token` | query: `site_id` | `{category_id, parent_chain_summary}` |

Notes:
- `site_id` on catalog read is currently an access-context check, not a true data partition for items/categories/units.
- `root` and `chief_storekeeper` have global business read access across all sites.
- `storekeeper` and `observer` read only within assigned scopes.
- `/catalog/read/*` is the browse/read-model layer intended for UI usage.
- `/catalog/items|categories|units` remain sync-style incremental feeds.
- `include` on category browse endpoints supports `parent`, `parent_chain_summary`, `items_preview`; default is all three.
- `items_preview_limit` defaults to `5` and is capped at `20`.
- Browse/read-model endpoints return only active categories/items/units.

### Catalog Admin API

| Method | Path | Auth | Request | Response |
|---|---|---|---|---|
| `POST` | `/catalog/admin/units` | `X-User-Token` | `{name, symbol, sort_order, is_active}` | `UnitResponse` |
| `PATCH` | `/catalog/admin/units/{unit_id}` | `X-User-Token` | partial unit payload | `UnitResponse` |
| `GET` | `/catalog/admin/units/{unit_id}` | `X-User-Token` | no body | `UnitResponse` |
| `DELETE` | `/catalog/admin/units/{unit_id}` | `X-User-Token` | no body | `204 No Content` (soft delete) |
| `GET` | `/catalog/admin/units` | `X-User-Token` | query: `include_inactive`, `include_deleted`, `page`, `page_size` | `{items, total_count, page, page_size}` |
| `POST` | `/catalog/admin/categories` | `X-User-Token` | `{name, code, parent_id, sort_order, is_active}` | `CategoryResponse` |
| `PATCH` | `/catalog/admin/categories/{category_id}` | `X-User-Token` | partial category payload | `CategoryResponse` |
| `GET` | `/catalog/admin/categories/{category_id}` | `X-User-Token` | no body | `CategoryResponse` |
| `DELETE` | `/catalog/admin/categories/{category_id}` | `X-User-Token` | no body | `204 No Content` (soft delete) |
| `GET` | `/catalog/admin/categories` | `X-User-Token` | query: `include_inactive`, `include_deleted`, `page`, `page_size` | `{items, total_count, page, page_size}` |
| `POST` | `/catalog/admin/items` | `X-User-Token` | `{sku, name, category_id?, unit_id, description, is_active}` | `ItemResponse` |
| `PATCH` | `/catalog/admin/items/{item_id}` | `X-User-Token` | partial item payload; `category_id: null` -> `__UNCATEGORIZED__` | `ItemResponse` |
| `GET` | `/catalog/admin/items/{item_id}` | `X-User-Token` | no body | `ItemResponse` |
| `DELETE` | `/catalog/admin/items/{item_id}` | `X-User-Token` | no body | `204 No Content` (soft delete) |
| `GET` | `/catalog/admin/items` | `X-User-Token` | query: `include_inactive`, `include_deleted`, `page`, `page_size` | `{items, total_count, page, page_size}` |

Notes:
- `root` may call these without `X-Site-Id`.
- `chief_storekeeper` must send `X-Site-Id` as action context.
- `storekeeper` and `observer` cannot mutate catalog.
- Missing, `null`, unknown, or inactive `category_id` resolves to system category `__UNCATEGORIZED__`.
- `DELETE` performs archive delete with `deleted_at` and `deleted_by_user_id`.
- Server blocks deletion of categories, units, or items when business constraints would be violated.

### Operations API

| Method | Path | Auth | Request | Response |
|---|---|---|---|---|
| `GET` | `/operations` | `X-User-Token` | query: `site_id`, `type`, `status`, `created_by_user_id`, `created_after`, `created_before`, `updated_after`, `updated_before`, `search`, `page`, `page_size` | `{items, total_count, page, page_size}` |
| `GET` | `/operations/{operation_id}` | `X-User-Token` | no body | `OperationResponse` |
| `POST` | `/operations` | `X-User-Token` | `OperationCreate` | `OperationResponse` |
| `PATCH` | `/operations/{operation_id}` | `X-User-Token` | `OperationUpdate` | `OperationResponse` |
| `POST` | `/operations/{operation_id}/submit` | `X-User-Token` | `{submit: true}` | `OperationResponse` |
| `POST` | `/operations/{operation_id}/cancel` | `X-User-Token` | `{cancel: true, reason}` | `OperationResponse` |

Notes:
- Read roles: `root`, `chief_storekeeper`, `storekeeper`, `observer`
- Write roles: `root`, `chief_storekeeper`, `storekeeper`
- MOVE requires both `source_site_id` and `destination_site_id`
- Supported types: `RECEIVE`, `EXPENSE`, `WRITE_OFF`, `MOVE`, `ADJUSTMENT`, `ISSUE`, `ISSUE_RETURN`
- `ADJUSTMENT` accepts signed `qty`; other operation types require positive `qty`
- `ISSUE` and `ISSUE_RETURN` are accepted by the API, but submit/rollback currently returns `501 Not Implemented`
- `storekeeper` may update only own draft operations
- only `chief_storekeeper` and `root` may submit operations

### Balances API

| Method | Path | Auth | Request | Response |
|---|---|---|---|---|
| `GET` | `/balances` | `X-User-Token` | query: `site_id`, `item_id`, `category_id`, `search`, `only_positive`, `page`, `page_size` | `{items, total_count, page, page_size}` |
| `GET` | `/balances/by-site` | `X-User-Token` | query: `site_id`, `only_positive`, `page`, `page_size` | `{items, total_count, page, page_size}` |
| `GET` | `/balances/summary` | `X-User-Token` | no body | `{accessible_sites_count, summary}` |

Notes:
- Read roles: `root`, `chief_storekeeper`, `storekeeper`, `observer`
- `chief_storekeeper` sees balances across all sites
- `storekeeper` and `observer` see balances only for accessible sites
- `/balances` returns UI-ready rows with labels, not only raw `(site_id, item_id, qty)`

### Reports API

| Method | Path | Auth | Request | Response |
|---|---|---|---|---|
| `GET` | `/reports/item-movement` | `X-User-Token` | query: `site_id`, `item_id`, `category_id`, `search`, `date_from`, `date_to`, `page`, `page_size` | `{items, total_count, page, page_size, date_from, date_to}` |
| `GET` | `/reports/stock-summary` | `X-User-Token` | query: `site_id`, `category_id`, `search`, `only_positive`, `page`, `page_size` | `{items, total_count, page, page_size}` |

Notes:
- Read roles: `root`, `chief_storekeeper`, `storekeeper`, `observer`
- Reports inherit the same site-visibility rules as `/balances`
- `/reports/item-movement` uses `effective_at`, with fallback to `created_at`
- `/reports/stock-summary` returns current balance aggregates grouped by site

### Device Sync API

| Method | Path | Auth | Request | Response |
|---|---|---|---|---|
| `POST` | `/ping` | `X-Device-Token` | `{site_id, device_id, last_server_seq, outbox_count, client_time}` | `{server_seq_upto, backoff_seconds}` |
| `POST` | `/push` | `X-Device-Token` | `{site_id, device_id, batch_id, events:[...]}` | `{accepted, duplicates, rejected, server_seq_upto?}` |
| `POST` | `/pull` | `X-Device-Token` | `{site_id, device_id, since_seq, limit}` | `{events, next_since_seq, server_seq_upto}` |

### Recipients API

| Method | Path | Auth | Request | Response |
|---|---|---|---|---|
| `POST` | `/recipients` | `X-User-Token` | `{display_name, recipient_type, personnel_no}` | `RecipientResponse` |
| `GET` | `/recipients/{recipient_id}` | `X-User-Token` | no body | `RecipientResponse` |
| `PATCH` | `/recipients/{recipient_id}` | `X-User-Token` | partial recipient payload | `RecipientResponse` |
| `DELETE` | `/recipients/{recipient_id}` | `X-User-Token` | no body | `204 No Content` (soft delete) |
| `GET` | `/recipients` | `X-User-Token` | query: `search`, `recipient_type`, `is_active`, `include_deleted`, `page`, `page_size` | `{items, total_count, page, page_size}` |
| `POST` | `/recipients/merge` | `X-User-Token` | `{source_id, target_id}` | `RecipientResponse` |

### Health API

| Method | Path | Auth | Request | Response |
|---|---|---|---|---|
| `GET` | `/health` | none | no body | health payload |
| `GET` | `/ready` | none | no body | readiness payload |

## Real Auth Rules

- `root` = global authority
- `chief_storekeeper` = global business supervisor across all sites
- `storekeeper` = operational user
- `observer` = read-only user
- device routes do not use user roles; they use registered device token

## Workstation Implementation Status

This section is about the desktop client in this repository, not about the backend.

### Typed clients implemented now

- `GET /api/v1/health`
- `GET /api/v1/ready`
- `GET /api/v1/auth/context`
- `GET /api/v1/auth/sites`
- `GET /api/v1/catalog/read/items`
- `GET /api/v1/catalog/read/categories`
- `GET /api/v1/catalog/read/categories/{category_id}/items`
- `GET /api/v1/catalog/read/categories/{category_id}/children`
- `GET /api/v1/catalog/read/categories/{category_id}/parent-chain`
- `GET /api/v1/catalog/units`
- `GET /api/v1/catalog/sites`
- `POST /api/v1/ping` for device-token validation
- `POST /api/v1/bootstrap/sync` (client ready, server endpoint pending)

### Documented target scope, but not yet implemented as workstation typed clients

- `/admin/*`
- `/catalog/admin/*`
- `/operations/*`
- `/balances*`
- `/reports/*`
- `/recipients/*`
- `/push`
- `/pull`

### Live smoke test results (2026-04-11, final)

Tested against `http://127.0.0.1:8000` with root token and live server.

| Endpoint | Status | Notes |
|---|---|---|
| `GET /health` | ✅ 200 | `{"status":"ok"}` |
| `GET /ready` | ✅ 200 | `{"status":"ready","db":1}` |
| `GET /auth/context` | ✅ 200 | root, is_root=true, default_site=Могоча (id=3) |
| `GET /auth/sites` | ✅ 200 | 3 sites: Угдан, Акша, Могоча |
| `GET /catalog/read/items` | ✅ 200 | Returns items with category_name, unit_symbol |
| `GET /catalog/read/categories` | ✅ 200 | Returns nested categories with parent_chain |
| `GET /catalog/units` | ✅ 200 | Returns units (шт, м, уп, ...) |
| `GET /catalog/sites` | ✅ 200 | Returns sites with permissions |
| `POST /bootstrap/sync` | ✅ 200 | Works with `{"site_id":0,"device_id":0}` + root token + device token |
| `POST /ping` | ✅ 200 | Works with real device_id; 403 with zeros (expected) |

### Bootstrap sync contract (verified)

**Request:** `POST /api/v1/bootstrap/sync`
- Headers: `X-User-Token: <root_token>`, `X-Device-Token: <device_token>`
- Body: `{"site_id":0,"device_id":0}` (server determines device from token)

**Response (200):**
```json
{
  "server_time": "2026-04-11T13:30:33.707243+00:00",
  "protocol_version": "1.0",
  "is_root": true,
  "root_user": {
    "id": "b1355640-...",
    "username": "root",
    "email": "root@local",
    "full_name": "System Root",
    "is_active": true,
    "is_root": true,
    "role": "root"
  },
  "root_role": "root",
  "device_id": 1,
  "device_registered": true,
  "message": "bootstrap complete",
  "bootstrap_data": {
    "available_sites": [
      {"site_id": 1, "code": "1", "name": "Угдан", "is_active": true},
      {"site_id": 2, "code": "2", "name": "Акша", "is_active": true},
      {"site_id": 3, "code": "3", "name": "Могоча", "is_active": true}
    ],
    "protocol_version": "1.0",
    "settings": {
      "max_tool_calls_per_request": 8,
      "max_pages_to_read": 25,
      "default_context_window_tokens": 128000
    }
  }
}
```

### Client-side fixes applied

1. **`DeviceTokenValidator`** — changed `site_id`/`device_id` from `null` (string) to `0` (int) to match server schema.
2. **`BootstrapSyncClient`** — sends `{"site_id":0,"device_id":0}` with both tokens; parses nested `root_user` object and string `protocol_version`.
3. **`BootstrapSyncResponse`** — updated to match real server format: `root_user` as object, `protocol_version` as string `"1.0"`, `device_id` as int, full `bootstrap_data` with `available_sites` and `settings`.

## Integration Notes

- Prefer `/catalog/read/*` for UI browse/search.
- Treat `/catalog/items|categories|units` as sync feeds, not primary UI browse endpoints.
- `site_id` on catalog read currently acts as an access-context check, not hard partitioning.
- `operations`, `balances`, and `reports` fit the workstation scope, but should still respect the read-mostly policy from [WORKSTATION_AUTHORIZATION_RULES.md](./WORKSTATION_AUTHORIZATION_RULES.md).
- This repo should not assume that documented server routes are already implemented in the workstation client.
