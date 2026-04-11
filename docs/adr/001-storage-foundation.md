# ADR-001: Storage Foundation Architecture

**Статус:** Принят  
**Дата:** 2026-04-11  
**Этап:** 1 — Stabilization + Storage Foundation

## Контекст

Приложение Warehouse AI Workstation на текущий момент использует два механизма хранения:
- `settings.json` — глобальные несекретные настройки (AppData)
- `secrets.dat` — секреты, защищённые через DPAPI (AppData)

Все бизнес-данные (сессии чата, сообщения, история tools, данные справочников) хранятся только в памяти (in-memory) и теряются при перезапуске.

Для внедрения persistent cache, bootstrap flow, local users и business-модулей требуется единый слой постоянного хранения с версионированием и миграциями.

## Решение

### 1. Целевая архитектура хранения

| Класс данных | Текущее хранилище | Целевое хранилище |
|---|---|---|
| Глобальные настройки | `settings.json` | Остаётся `settings.json` |
| Секреты | `secrets.dat` (DPAPI) | Остаётся `secrets.dat` (DPAPI) |
| Business cache | In-memory | **SQLite** (versioned, с миграциями) |
| Runtime session | In-memory | Остаётся in-memory (временные данные) |
| Schema version | Отсутствует | **SQLite** (таблица `_SchemaVersion`) |
| Migration history | Отсутствует | **SQLite** (таблица `_MigrationHistory`) |

### 2. Принципы разделения

1. **Settings** — только app-level конфигурация, не бизнес-данные.
2. **Secrets** — только чувствительные данные (токены, ключи), защищённые DPAPI.
3. **SQLite** — версионированный кэш бизнес-данных, справочников, сессий.
4. **In-memory** — runtime session context, временные вычисления.

### 3. Версионирование схемы

- SQLite база содержит таблицу `_SchemaVersion` с одной строкой — текущей версией схемы.
- При старте клиент сравнивает ожидаемую версию (`TargetVersion`) с фактической.
- Поведение зависит от состояния:
  - `NotInitialized` → создание схемы с нуля
  - `Ready` → нормальная работа
  - `MigrationRequired` → запуск миграций
  - `MigrationFailed` → блокировка работы, логирование, возможность восстановления
  - `Incompatible` → блокировка работы (версия схемы новее клиента)

### 4. Миграции

- Миграции реализуют интерфейс `IMigration` с `TargetVersion` и `Name`.
- `IMigrationRunner` применяет все ожидающие миграции последовательно.
- Каждая миграция должна быть транзакционной.
- Результат миграции логируется в `_MigrationHistory`.
- При ошибке миграции — откат транзакции, запись в лог, состояние `MigrationFailed`.

### 5. Структура таблиц (минимальная, Этап 1)

```sql
-- Версия схемы (одна строка)
CREATE TABLE IF NOT EXISTS _SchemaVersion (
    Version INTEGER NOT NULL,
    AppliedAt TEXT NOT NULL,
    Description TEXT NOT NULL
);

-- История миграций
CREATE TABLE IF NOT EXISTS _MigrationHistory (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Version INTEGER NOT NULL,
    Name TEXT NOT NULL,
    AppliedAt TEXT NOT NULL,
    ErrorMessage TEXT
);
```

## Обоснование

### Почему SQLite?

- **Встроенный** — не требует отдельного сервера, работает локально.
- **Кроссплатформенный** — поддержка Windows/Linux/macOS.
- **Зрелый** — надёжный, широко используемый, отличная поддержка в .NET.
- **Транзакционный** — ACID-гарантии, что критично для бизнес-данных.
- **Миграции** — легко версионировать и мигрировать.

### Почему не хранить всё в settings.json?

- JSON не поддерживает транзакции, индексы, запросы.
- Нет встроенного версионирования схемы.
- Конкурентный доступ может привести к повреждению.
- Не масштабируется для бизнес-данных.

### Почему секреты отдельно?

- DPAPI обеспечивает шифрование на уровне ОС.
- Секреты не должны попадать в SQLite без шифрования.
- Разделение уменьшает поверхность атаки.

## Последствия

### Положительные

- Чёткое разделение типов данных.
- Воспроизводимые миграции между версиями.
- Возможность отката при ошибке.
- Готовность к внедрению bootstrap/login, persistent cache, business modules.

### Отрицательные / Риски

- Добавляется зависимость `Microsoft.Data.Sqlite` или `Dapper`.
- Требуется тестирование миграций.
- Нужно следить за совместимостью версий клиента и схемы.

## Связанные документы

- [GLOSSARY.md](../GLOSSARY.md) — словарь терминов, классы данных
- [ТЗ Этап 1](../AI_CONTEXT.md) — требования к Storage Foundation

## Реализованные типы

| Тип | Файл | Описание |
|---|---|---|
| `SchemaVersion` | `Domain/Storage/SchemaVersion.cs` | Модель версии схемы |
| `MigrationInfo` | `Domain/Storage/MigrationInfo.cs` | Модель записи в истории миграций |
| `StorageState` | `Domain/Storage/StorageState.cs` | Enum состояний хранилища |
| `IStorageDiagnostics` | `Domain/Storage/IStorageDiagnostics.cs` | Интерфейс диагностики |
| `IMigration` | `Domain/Storage/IMigration.cs` | Интерфейс одной миграции |
| `IMigrationRunner` | `Domain/Storage/IMigrationRunner.cs` | Интерфейс запуска миграций |
| `MigrationResult` | `Domain/Storage/MigrationResult.cs` | Результат выполнения миграций |
