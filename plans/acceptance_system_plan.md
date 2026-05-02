# План реализации системы приёмки и репозитория непринятых активов

## Контекст
Требуется реализовать механизм приёмки (RECEIVE и MOVE операции) и полный CRUD для операций с приёмкой. Система включает регистры ожидающих приёмки активов (PendingAcceptanceBalance) и непринятых активов (LostAssetBalance), а также UI для работы с ними.

## Архитектурные решения
- Используется существующая архитектура WPF-приложения с прямым вызовом сервисов из ViewModels.
- Веб-API эндпоинты, описанные в ТЗ, являются целевыми, но не требуют реализации в клиентском приложении.
- Новые сущности будут храниться в той же SQLite базе, используя существующую инфраструктуру репозиториев и миграций.
- Логика приёмки интегрируется с существующими балансами (Balance) и операциями (OperationHistoryEntry).

## Принятые решения (по уточнению)
1. **Синхронизация pending/lost assets** — регистры будут синхронизироваться с сервером (SyncServer) аналогично балансам. Нужно определить формат синхронизации и добавить соответствующие поля (например, `LastSyncedAt`).
2. **Таблица Operations** — создаём отдельную таблицу `Operations` для операций приёмки (RECEIVE, MOVE) с поддержкой строк, статусов и acceptance_required. Существующая таблица `OperationsHistory` остаётся как журнал аудита.
3. **Права доступа** — используем существующие роли (например, кладовщик может принимать, менеджер создавать). Детали уточнятся при реализации.
4. **Аудит действий** — требуется отдельная таблица аудита для операций приёмки и разрешений lost assets (например, `AcceptanceAuditLog`). Либо расширить `OperationsHistory` для записи действий.

## Этапы реализации

### 1. Расширение доменной модели (Domain)

**Сущности:**
- `Operation` (заменяет или расширяет OperationHistoryEntry) — возможно, оставляем существующую сущность как журнал, а для операций приёмки создаем отдельную сущность `AcceptanceOperation`.
- `OperationLine` — строка операции с полями: Id, OperationId, ItemId, Qty, AcceptedQty, LostQty, Status (draft, submitted, accepted).
- `PendingAcceptanceBalance` — ожидающие приёмки активы: OperationLineId, DestinationSiteId, SourceSiteId (optional), ItemId, Qty, UpdatedAt.
- `LostAssetBalance` — непринятые активы: OperationLineId, SiteId, SourceSiteId (optional), ItemId, Qty, UpdatedAt.

**Enums:**
- `OperationType` (Receive, Move, Issue, IssueReturn, WriteOff, Inventory) — расширить существующий enum.
- `OperationStatus` (Draft, Submitted, Accepted, Cancelled).
- `LostAssetResolutionAction` (ReturnToSource, WriteOff, FoundToDestination).

**Контракты (интерфейсы репозиториев):**
- `IOperationRepository` — CRUD для операций и строк.
- `IPendingAcceptanceBalanceRepository`
- `ILostAssetBalanceRepository`

### 2. Миграции базы данных (Infrastructure)

Создать новую миграцию (например, `AcceptanceSchemaMigration`) с SQL скриптами для создания таблиц:
- `Operations` (если нужно отдельная таблица) или расширить `OperationsHistory`.
- `OperationLines`
- `PendingAcceptanceBalances`
- `LostAssetBalances`

Добавить внешние ключи на существующие таблицы `DirectoryItems` (ItemId) и `Sites` (SiteId).

### 3. Репозитории (Infrastructure)

Реализовать в папке `Repositories`:
- `SqliteOperationRepository`
- `SqliteOperationLineRepository`
- `SqlitePendingAcceptanceBalanceRepository`
- `SqliteLostAssetBalanceRepository`

Унаследовать от `RepositoryBase`.

### 4. Сервисы приёмки (Application)

**Основные сервисы:**
- `AcceptanceOperationService` — создание операций RECEIVE/MOVE, подтверждение (submit), приёмка строк (accept lines), отмена.
- `LostAssetService` — получение списка непринятых активов с фильтрацией, разрешение (resolve).
- `BalanceUpdateService` — обновление балансов складов при приёмке и разрешении.

**Интеграция с существующими сервисами:**
- Расширить `OperationService` для поддержки новых типов операций (или создать новый сервис).
- Обновить `BalanceService` для учета изменений балансов через pending/lost.

### 5. UI Layer (Presentation)

**Новые ViewModels:**
- `AcceptanceOperationsPageViewModel` — создание и просмотр операций приёмки (RECEIVE/MOVE).
- `PendingAcceptancePageViewModel` — список операций, ожидающих приёмки, с возможностью приёмки строк.
- `LostAssetsPageViewModel` — список непринятых активов с фильтрами и действиями разрешения.
- `LostAssetDetailViewModel` — детали и форма разрешения.

**Новые страницы XAML:**
- `AcceptanceOperationsPage.xaml`
- `PendingAcceptancePage.xaml`
- `LostAssetsPage.xaml`
- `LostAssetDetailPage.xaml` (можно как диалог).

**Интеграция с навигацией:**
Добавить пункты меню в главное окно.

### 6. Бизнес-логика и валидация

**Правила:**
- Операции RECEIVE и MOVE имеют `acceptance_required = true`.
- Подтверждение операции (submit) создает записи в PendingAcceptanceBalance.
- При приёмке строк указываются accepted_qty и lost_qty, сумма должна равняться qty строки.
- Принятое количество добавляется в баланс целевого склада.
- Непринятое количество создает запись в LostAssetBalance.
- Разрешение lost asset возможно тремя способами с проверками:
  - `return_to_source` только для MOVE операций (есть source_site_id).
  - `found_to_destination` требует указания destination_site_id, отличного от текущего и исходного.
  - `write_off` списывает товар без перемещения.

**Транзакционность:** Все изменения балансов и регистров выполняются в транзакциях.

### 7. Синхронизация с сервером

Вопрос: нужно ли синхронизировать pending/lost assets с SyncServer?
Предположение: эти регистры являются промежуточными состояниями и должны оставаться локальными. Однако, если требуется аудит на сервере, может потребоваться синхронизация. Требует уточнения.

### 8. Тестирование

Написать unit-тесты для новых сервисов и репозиториев в проекте `WarehouseAIWorkstation.UnitTests`:
- `AcceptanceOperationServiceTests`
- `LostAssetServiceTests`
- `PendingAcceptanceBalanceRepositoryTests`

Интеграционные тесты с базой данных.

## Вопросы для уточнения

1. **Синхронизация pending/lost assets** — нужно ли отправлять их на сервер? Если да, то в каком формате?
2. **Интеграция с существующей таблицей OperationsHistory** — расширять ее или создать отдельную таблицу `Operations`?
3. **Права доступа** — какие роли могут создавать операции, подтверждать, принимать, разрешать lost assets? Нужно ли добавить новые разрешения?
4. **UI/UX детали** — нужны ли дополнительные фильтры, экспорт отчетов, уведомления?
5. **Аудит действий** — нужно ли записывать историю изменений (кто, когда, что сделал) для операций приёмки и разрешений?

## Оценка объема работ (без временных оценок)

- Доменный слой: 4 новые сущности, enums, контракты.
- Инфраструктура: 4 репозитория, миграция.
- Сервисы: 3 основных сервиса, интеграция с балансами.
- UI: 4 ViewModels, 4 страницы XAML, навигация.
- Тесты: 3-4 тестовых класса.

## Следующие шаги

После согласования плана приступить к реализации в режиме Code.

## Диаграмма потоков данных

```mermaid
graph TD
    A[Создание операции RECEIVE/MOVE] --> B[Статус Draft]
    B --> C[Подтверждение операции Submit]
    C --> D[Создание PendingAcceptanceBalance]
    D --> E[Ожидание приёмки]
    E --> F[Приёмка строк AcceptLines]
    F --> G{Есть lost_qty?}
    G -->|Да| H[Создание LostAssetBalance]
    G -->|Нет| I[Завершение]
    H --> J[Разрешение Lost Asset]
    J --> K[ReturnToSource / WriteOff / FoundToDestination]
    K --> L[Обновление балансов]
```

## Риски

- Сложность интеграции с существующей системой балансов (возможны конфликты).
- Необходимость обратной совместимости с текущими операциями (move, write_off, inventory).
- Увеличение времени выполнения операций из-за транзакций.

## Заключение

План обеспечивает поэтапную реализацию системы приёмки с соблюдением архитектурных принципов проекта. После уточнения вопросов можно приступать к разработке.