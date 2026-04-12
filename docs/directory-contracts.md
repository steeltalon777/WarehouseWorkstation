# Матрица серверных контрактов для модуля справочников

## Цель
Определить endpoints API, необходимые для production-grade работы со справочниками (Items, Categories, Units) в клиенте WarehouseAIWorkstation.

## Текущие контракты (существующие)
На основе анализа кода клиентов `CatalogAdminClient` и `CatalogReadClient`:

### Admin endpoints (требуют прав администратора)
- `GET /api/v1/catalog/admin/items` – список ТМЦ (с фильтрами include_inactive, include_deleted)
- `POST /api/v1/catalog/admin/items` – создание одной ТМЦ
- `PATCH /api/v1/catalog/admin/items/{id}` – обновление одной ТМЦ
- `DELETE /api/v1/catalog/admin/items/{id}` – удаление одной ТМЦ
- Аналогично для `/categories` и `/units`

### Read endpoints (доступны для чтения)
- `GET /api/v1/catalog/read/items` – поиск ТМЦ (search, category_id, site_id)
- `GET /api/v1/catalog/read/categories` – список категорий
- `GET /api/v1/catalog/read/categories/{id}/children` – дочерние категории
- `GET /api/v1/catalog/read/categories/{id}/parent-chain` – цепочка родителей
- `GET /api/v1/catalog/units` – список единиц измерения (updated_after, limit)
- `GET /api/v1/catalog/sites` – список сайтов

## Недостающие контракты (требуемые для этапа 5)

### 1. Batch операции
Все batch endpoints должны принимать массив операций и возвращать агрегированный результат (успехи/ошибки).

#### 1.1 Batch create
- **Метод**: `POST /api/v1/catalog/admin/items/batch-create`
- **Тело**: массив объектов `CatalogItemUpsertRequest`
- **Ответ**: массив объектов `CatalogItemResponse` (соответствующий порядку запроса) + поле `errors` для неудачных

#### 1.2 Batch update
- **Метод**: `PATCH /api/v1/catalog/admin/items/batch-update`
- **Тело**: массив объектов `{ id: string, ...CatalogItemUpsertRequest }`
- **Ответ**: массив объектов `CatalogItemResponse`

#### 1.3 Batch deactivate
- **Метод**: `POST /api/v1/catalog/admin/items/batch-deactivate`
- **Тело**: массив ID строк
- **Ответ**: `{ deactivated: number, failed: Array<{ id, error }> }`

#### 1.4 Batch delete inactive
- **Метод**: `DELETE /api/v1/catalog/admin/items/batch-delete-inactive`
- **Тело**: массив ID строк (проверка, что они неактивны)
- **Ответ**: `{ deleted: number, failed: Array<{ id, error }> }`

Аналогичные endpoints для `/categories` и `/units`.

### 2. Preview/Validation endpoint
Позволяет проверить корректность batch-операции перед применением, получить список предупреждений и ошибок.

- **Метод**: `POST /api/v1/catalog/admin/items/preview`
- **Тело**: объект `BatchProposal` (как определено в клиенте) + тип операции (create/update/deactivate/delete)
- **Ответ**: объект `BatchPreviewResult` с полями:
  - `valid: boolean`
  - `previewRows: Array<BatchPreviewRow>`
  - `warnings: string[]`
  - `validationIssues: string[]`
  - `estimatedAffected: number`

### 3. Delete inactive (расширенный)
Отдельный endpoint для удаления неактивных записей с возможностью фильтрации.

- **Метод**: `DELETE /api/v1/catalog/admin/items?inactive=true&site_id=...`
- **Ответ**: `{ deleted: number }`

### 4. Full sync (инкрементальная синхронизация)
Получение изменений с момента последней синхронизации.

- **Метод**: `GET /api/v1/catalog/sync?since=2024-01-01T00:00:00Z&dataset=items|categories|units`
- **Ответ**: объект `SyncDelta` с полями:
  - `new: Array<Item>`
  - `updated: Array<Item>`
  - `deleted: Array<{ id, deletedAt }>`
  - `watermark: string` (новая метка времени)

Или альтернативно: `POST /api/v1/catalog/sync/pull` с телом `{ since: string, dataset: string }`.

### 5. Tree workspace endpoints
Для древовидного отображения категорий:

- `GET /api/v1/catalog/read/categories/tree?root_id=...` – возвращает дерево категорий с вложенностью.

## Рекомендации по реализации

1. **Обратная совместимость**: новые endpoints не должны ломать существующие.
2. **Авторизация**: все admin endpoints требуют user token с правами администратора.
3. **Пагинация**: batch endpoints могут поддерживать пагинацию, если количество операций велико.
4. **Идемпотентность**: batch update и delete должны быть идемпотентными (повторный запрос с теми же данными не должен менять результат).
5. **Валидация**: сервер должен проверять корректность данных (например, существование category_id, unit_id) и возвращать детальные ошибки.

## Следующие шаги
1. Согласовать контракты с backend-командой.
2. Реализовать клиентские методы в `ICatalogAdminClient`/`ICatalogReadClient`.
3. Обновить `DirectoryWorkspaceService` для использования новых endpoints (особенно batch и preview).
4. Протестировать с mock-сервером или реальным backend.

---
*Дата создания: 2026-04-12*
*Версия: 1.0*