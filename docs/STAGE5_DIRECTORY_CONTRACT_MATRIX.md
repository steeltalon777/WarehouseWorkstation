# STAGE5 Directory Contract Matrix

## Цель
Чётко определить состояние серверных контрактов для модуля справочников (Items, Categories, Units) после доработки Stage 5. Матрица разделяет:
- **Available now** – endpoints, которые уже существуют на сервере и используются клиентом в production.
- **Client fallback** – функциональность, которая сейчас реализована на клиенте локально (эмуляция, заглушки) из-за отсутствия серверного контракта.
- **Required future** – endpoints, которые должны быть добавлены на сервере, чтобы убрать client-side эмуляцию и обеспечить полноценную работу.

## Основа
Документ опирается на текущие client implementations (`ICatalogAdminClient`, `ICatalogReadClient`) и `SYNCSERVER_API_MAP.md`. Актуальность проверена по коду клиента на 2026-04-12.

---

## Матрица контрактов

### 1. Directory full sync

| Use case | Current server contract | Current client implementation | Gap / missing contract | Required future endpoint | Auth / headers / role constraints |
|----------|------------------------|-------------------------------|------------------------|--------------------------|-----------------------------------|
| Первоначальная загрузка всех справочников | `GET /api/v1/catalog/read/items` (пагинация) | `IDirectoryWorkspaceSyncService.RefreshAsync` → вызывает `ICatalogReadClient.GetAllItemsAsync` (последовательно страницами) | Нет единого endpoint для bulk-загрузки всех данных за один запрос | `GET /api/v1/catalog/read/directory-full?dataset=items,categories,units&compression=gzip` | `X-User-Token` (role: read or higher) |
| Инкрементальная синхронизация (delta) | Не реализовано | Клиент загружает всё каждый раз (full refresh) | Отсутствует endpoint для получения изменений с watermark | `GET /api/v1/catalog/sync/delta?since=2024-01-01T00:00:00Z&dataset=items` | `X-User-Token` (role: read or higher) |
| Проверка доступности сервера | `GET /health`, `GET /ready` | `ISyncDiagnosticsClient.CheckHealthAsync` | – | – | – |

### 2. CRUD (одиночные операции)

| Use case | Current server contract | Current client implementation | Gap / missing contract | Required future endpoint | Auth / headers / role constraints |
|----------|------------------------|-------------------------------|------------------------|--------------------------|-----------------------------------|
| Создание Item | `POST /api/v1/catalog/admin/items` | `IItemsDirectoryService.SaveItemAsync` → `ICatalogAdminClient.CreateItemAsync` | – | – | `X-User-Token` (role: `admin` or `root`) |
| Обновление Item | `PATCH /api/v1/catalog/admin/items/{id}` | `IItemsDirectoryService.SaveItemAsync` → `ICatalogAdminClient.UpdateItemAsync` | – | – | `X-User-Token` (role: `admin` or `root`) |
| Деактивация Item | `PATCH /api/v1/catalog/admin/items/{id}` (поле `is_active=false`) | `IItemsDirectoryService.DeactivateItemAsync` → `ICatalogAdminClient.UpdateItemAsync` с partial update | – | – | `X-User-Token` (role: `admin` or `root`) |
| Удаление Item (hard delete) | `DELETE /api/v1/catalog/admin/items/{id}` | Не используется (только deactivate) | – | – | `X-User-Token` (role: `admin` or `root`) |
| Создание Category | `POST /api/v1/catalog/admin/categories` | `ICategoriesDirectoryService.SaveCategoryAsync` → `ICatalogAdminClient.CreateCategoryAsync` | – | – | `X-User-Token` (role: `admin` or `root`) |
| Обновление Category | `PATCH /api/v1/catalog/admin/categories/{id}` | `ICategoriesDirectoryService.SaveCategoryAsync` → `ICatalogAdminClient.UpdateCategoryAsync` | – | – | `X-User-Token` (role: `admin` or `root`) |
| Создание Unit | `POST /api/v1/catalog/admin/units` | `IUnitsDirectoryService.SaveUnitAsync` → `ICatalogAdminClient.CreateUnitAsync` | – | – | `X-User-Token` (role: `admin` or `root`) |
| Обновление Unit | `PATCH /api/v1/catalog/admin/units/{id}` | `IUnitsDirectoryService.SaveUnitAsync` → `ICatalogAdminClient.UpdateUnitAsync` | – | – | `X-User-Token` (role: `admin` or `root`) |

### 3. Batch preview/apply

| Use case | Current server contract | Current client implementation | Gap / missing contract | Required future endpoint | Auth / headers / role constraints |
|----------|------------------------|-------------------------------|------------------------|--------------------------|-----------------------------------|
| Preview batch операций (валидация) | Не реализовано | `IBatchDirectoryService.BuildPreviewAsync` выполняет локальную валидацию на клиенте | Отсутствует серверный endpoint для preview | `POST /api/v1/catalog/admin/batch/preview` (тело: `BatchProposal`) | `X-User-Token` (role: `admin` or `root`) |
| Apply batch операций (create/update/deactivate/delete) | Не реализовано | `IBatchDirectoryService.ApplyAsync` эмулирует batch через последовательные вызовы одиночных endpoints | Нет атомарного batch endpoint | `POST /api/v1/catalog/admin/batch/apply` (тело: `BatchProposal`) | `X-User-Token` (role: `admin` or `root`) |
| Batch create (множественное создание) | Не реализовано | Клиент разбивает на отдельные `CreateItemAsync` | Нет bulk create endpoint | `POST /api/v1/catalog/admin/items/batch-create` | `X-User-Token` (role: `admin` or `root`) |
| Batch update (множественное обновление) | Не реализовано | Клиент разбивает на отдельные `UpdateItemAsync` | Нет bulk update endpoint | `PATCH /api/v1/catalog/admin/items/batch-update` | `X-User-Token` (role: `admin` or `root`) |
| Batch deactivate (множественная деактивация) | Не реализовано | Клиент разбивает на отдельные `UpdateItemAsync` с `is_active=false` | Нет bulk deactivate endpoint | `POST /api/v1/catalog/admin/items/batch-deactivate` | `X-User-Token` (role: `admin` or `root`) |
| Batch delete inactive (удаление неактивных) | Не реализовано | Клиент разбивает на отдельные `DeleteItemAsync` (если endpoint есть) | Нет bulk delete inactive endpoint | `DELETE /api/v1/catalog/admin/items/batch-delete-inactive` | `X-User-Token` (role: `admin` or `root`) |

### 4. Delete inactive

| Use case | Current server contract | Current client implementation | Gap / missing contract | Required future endpoint | Auth / headers / role constraints |
|----------|------------------------|-------------------------------|------------------------|--------------------------|-----------------------------------|
| Удаление неактивных записей (одна) | `DELETE /api/v1/catalog/admin/items/{id}` (требует проверки is_active на клиенте) | `IItemsDirectoryService.DeleteInactiveItemsAsync` сначала проверяет is_active локально, затем вызывает delete | Сервер не проверяет, что запись неактивна | `DELETE /api/v1/catalog/admin/items/{id}?require_inactive=true` | `X-User-Token` (role: `admin` or `root`) |
| Удаление неактивных записей (множественное) | Не реализовано | Клиент вызывает delete для каждого ID | Нет bulk delete с фильтром по is_active | `DELETE /api/v1/catalog/admin/items?inactive=true&site_id=...` | `X-User-Token` (role: `admin` or `root`) |

### 5. Tree workspace

| Use case | Current server contract | Current client implementation | Gap / missing contract | Required future endpoint | Auth / headers / role constraints |
|----------|------------------------|-------------------------------|------------------------|--------------------------|-----------------------------------|
| Получение дерева категорий с подсчётом items | `GET /api/v1/catalog/read/categories` + `GET /api/v1/catalog/read/items?category_id=...` (клиент собирает локально) | `TreePageViewModel` строит дерево из flat-списков категорий и items | Нет endpoint, возвращающего готовое дерево с подсчётом дочерних элементов | `GET /api/v1/catalog/read/categories/tree?root_id=...&include_counts=true` | `X-User-Token` (role: read or higher) |
| Поиск по дереву (категории + items) | `GET /api/v1/catalog/read/items?search=...` + `GET /api/v1/catalog/read/categories?search=...` | Клиент фильтрует локально после загрузки всех данных | Нет единого endpoint поиска по всему дереву | `GET /api/v1/catalog/read/directory-search?q=...` | `X-User-Token` (role: read or higher) |

### 6. Recommendations (AI audit)

| Use case | Current server contract | Current client implementation | Gap / missing contract | Required future endpoint | Auth / headers / role constraints |
|----------|------------------------|-------------------------------|------------------------|--------------------------|-----------------------------------|
| Запуск AI-аудита справочников | Не реализовано (аудит выполняется клиентом через локальный AI) | `IRecommendationService.AnalyzeAsync` использует локальный AI provider | Нет серверного endpoint для запуска аудита | `POST /api/v1/catalog/ai/audit` (тело: `DirectoryRecommendationQuery`) | `X-User-Token` (role: `admin` or `root`), AI quota |
| Получение кэшированных рекомендаций | Не реализовано (рекомендации хранятся локально) | `IRecommendationService.GetCurrentAsync` читает из локального хранилища | Нет серверного хранилища рекомендаций | `GET /api/v1/catalog/ai/recommendations` | `X-User-Token` (role: `read` or higher) |
| Обновление статуса рекомендации (accept/reject) | Не реализовано | `IRecommendationService.SetStatusAsync` обновляет локальный статус | Нет синхронизации статусов с сервером | `PATCH /api/v1/catalog/ai/recommendations/{id}/status` | `X-User-Token` (role: `admin` or `root`) |

---

## Сводка по состояниям

### Available now (используется в Stage 5)
- Все одиночные CRUD endpoints (create, update, deactivate) для Items, Categories, Units.
- Чтение справочников с пагинацией и фильтрами.
- Проверка здоровья сервера (`/health`, `/ready`).

### Client fallback (эмуляция на клиенте)
- Batch операции (preview, apply) – эмулируются последовательными вызовами.
- Удаление неактивных записей – клиент проверяет is_active перед delete.
- Построение дерева категорий – клиент собирает из flat-списков.
- AI рекомендации – полностью локальные (аудит, хранение, статусы).

### Required future (для устранения эмуляции)
1. **Batch endpoints** – preview, apply, bulk create/update/deactivate/delete.
2. **Delete inactive с проверкой на сервере** – параметр `require_inactive`.
3. **Tree endpoint** – готовое дерево с подсчётами.
4. **Directory search** – единый поиск по всем сущностям.
5. **AI audit endpoints** – серверный аудит и хранение рекомендаций.
6. **Sync delta** – инкрементальная синхронизация.

---

## Рекомендации по внедрению

### Приоритет 1 (критично для production)
- Batch preview/apply – без них batch операции не атомарны и медленны.
- Delete inactive с серверной проверкой – гарантия целостности.

### Приоритет 2 (улучшение UX)
- Tree endpoint – снизит нагрузку на клиент и ускорит отображение.
- Directory search – улучшит поиск по справочникам.

### Приоритет 3 (расширенные возможности)
- AI audit endpoints – позволит централизовать анализ и рекомендации.
- Sync delta – уменьшит трафик при частых обновлениях.

---

## Примечания
- Все новые endpoints должны быть задокументированы в `SYNCSERVER_API_MAP.md`.
- Обратная совместимость: старые endpoints остаются до миграции всех клиентов.
- Авторизация: admin endpoints требуют `X-User-Token` с ролью `admin` или `root`. Read endpoints требуют `X-User-Token` с ролью `read` или выше.
- Пагинация: batch endpoints могут поддерживать `limit`/`offset` для больших объёмов.

---
*Дата создания: 2026-04-12*  
*Версия: 2.0 (Stage 5)*  
*Статус: для согласования с backend-командой*