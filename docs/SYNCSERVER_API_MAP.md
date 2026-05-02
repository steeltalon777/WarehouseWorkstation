# SyncServer API Map

> Reference document: maps available SyncServer HTTP contracts used by WarehouseAIWorkstation.
> Created during Phase 1 cleanup — content to be populated from actual SyncServer endpoints.

## Status: REFERENCE NEEDED

This document is a placeholder. The actual SyncServer API map should describe:

1. Base URL configuration (`SyncServer:BaseUrl`)
2. Authentication headers (`X-User-Token`, `X-Device-Token`)
3. Available endpoints by module:
   - Diagnostics: `POST /api/v1/ping`
   - Auth context: `GET /api/v1/auth/context`
   - Catalog read: `GET /api/v1/catalog/items`, `/categories`, `/units`
   - Catalog admin: `POST /api/v1/catalog/items`, `PUT`, `PATCH`, `DELETE`
   - Device validation: `POST /api/v1/device/validate`
   - Bootstrap sync: `GET /api/v1/bootstrap/snapshot`
4. Request/response shape examples
5. Error codes and handling

## Referenced by

The following files reference this document and should be updated once content is populated:

- `README.md`
- `ARCHITECTURE.md`
- `MEMORY.md`
- `INDEX.md`
- `WORKSTATION_AUTHORIZATION_RULES.md`
- `docs/STAGE5_DIRECTORY_CONTRACT_MATRIX.md`
