# Отчёт: Этап 1 — Stabilization + Storage Foundation

**Дата завершения:** 2026-04-11  
**Статус:** ✅ Завершён

---

## Критерии приёмки

| # | Критерий | Статус |
|---|---|---|
| 1 | В интерфейсе отсутствуют битые строки и повреждённые символы | ✅ |
| 2 | Пользовательские строки приведены к единой русской локализации | ✅ |
| 3 | Из production navigation убраны placeholder/TODO экраны | ✅ |
| 4 | Утверждён и применён единый словарь модулей и терминов | ✅ |
| 5 | Подготовлен storage foundation под SQLite/persistent cache | ✅ |
| 6 | Схема локального хранилища имеет формальную модель versioning | ✅ |
| 7 | Определена и описана миграционная стратегия | ✅ |
| 8 | Текущая сборка проходит успешно | ✅ (0 ошибок, 0 предупреждений) |
| 9 | Текущие тесты проходят успешно | ✅ (21/21 пройдено) |
| 10 | Результат не ломает текущий старт приложения и существующие рабочие функции | ✅ |

---

## Выполненные работы

### 1. Локализация и кодировки

**Файлы изменены:**
- `Presentation/Resources/UiStrings.cs` — добавлены строки `Shell_Navigation`, `Shell_GlobalNotifications`, `Storage_Ready`, `Storage_Incompatible`; удалена секция TODO/PLACEHOLDER
- `Presentation/Views/Settings/SettingsPage.xaml` — **полная локализация**: все GroupBox headers, labels, hints, кнопки переведены на `{x:Static resources:UiStrings.XXX}`
- `Presentation/Views/Directory/DirectoryWorkspacePage.xaml` — **полная локализация**: заголовок, подзаголовок, вкладки, кнопки, колонки, GroupBox, StringFormat
- `Presentation/Views/Evidence/EvidencePage.xaml` — полная локализация
- `Presentation/Views/Recommendations/RecommendationsPage.xaml` — полная локализация
- `App/ShellWindow.xaml` — заменены «Навигация» и «Глобальные уведомления» на UiStrings, удалён DataTemplate TodoPage

**Результат:** 0 hardcoded строк в XAML (кроме binding-ов). Весь UI использует единый ресурсный слой.

### 2. Cleanup placeholder/TODO экранов

- Удалён `xmlns:todoVm` и `xmlns:todoView` из ShellWindow.xaml
- Удалён `<DataTemplate DataType="{x:Type todoVm:TodoPageViewModel}">` из Window.Resources
- TodoPage больше не доступен в production navigation

### 3. Единый словарь модулей и терминов

**Создан:** `docs/GLOSSARY.md`

Содержит:
- 9 модулей навигации с описаниями
- 8 экранов/рабочих областей
- 6 вкладок справочников
- 9 типов сущностей
- 5 состояний чата, 5 статусов вложений, 6 статусов строки состояния, 5 состояний хранилища
- 2 режима чата, 2 стиля ответа
- 5 ролей сообщений
- 12 системных уведомлений/feedback
- 11 кнопок и действий
- 6 классов данных storage
- 6 правил использования терминов

### 4. Storage Foundation

**Созданы файлы (Domain project):**

| Файл | Тип | Описание |
|---|---|---|
| `Domain/Storage/SchemaVersion.cs` | Модель | Версия схемы хранилища |
| `Domain/Storage/MigrationInfo.cs` | Модель | Запись в истории миграций |
| `Domain/Storage/StorageState.cs` | Enum | 5 состояний: NotInitialized, Ready, MigrationRequired, MigrationFailed, Incompatible |
| `Domain/Storage/IStorageDiagnostics.cs` | Интерфейс | Диагностика состояния хранилища |
| `Domain/Storage/IMigration.cs` | Интерфейс | Контракт одной миграции (Apply/Rollback) |
| `Domain/Storage/IMigrationRunner.cs` | Интерфейс | Запуск миграций до TargetVersion |
| `Domain/Storage/MigrationResult.cs` | Модель | Результат выполнения миграций |

**Создан ADR:** `docs/adr/001-storage-foundation.md`

Фиксирует:
- Целевую архитектуру хранения (settings.json → settings.json, secrets.dat → secrets.dat, business cache → SQLite)
- Принципы разделения данных (4 класса)
- Модель версионирования схемы
- Стратегию миграций (транзакционность, логирование, откат)
- Минимальную структуру таблиц (`_SchemaVersion`, `_MigrationHistory`)
- Обоснование выбора SQLite

### 5. Разделение типов данных

Зафиксировано в GLOSSARY.md и ADR-001:

| Класс | Хранилище | Примеры |
|---|---|---|
| Глобальные настройки | `settings.json` | URL, таймауты, режимы |
| Секреты | `secrets.dat` (DPAPI) | Токены, API-ключи |
| Business cache | SQLite (future) | Справочники, сессии, история |
| Runtime session | In-memory | Временные данные текущей сессии |
| Schema metadata | SQLite (future) | Версия схемы, история миграций |

---

## Build / Test Baseline

```
Build: ✅ 0 ошибок, 0 предупреждений
Tests: ✅ 21/21 пройдено
  - Unit Tests: 19/19
  - Integration Tests: 2/2
```

---

## Артефакты этапа

| Артефакт | Путь |
|---|---|
| Исправленный UI без битой локализации | `Presentation/Views/*.xaml` |
| Единый словарь модулей и терминов | `docs/GLOSSARY.md` |
| Очищенная production navigation | `App/ShellWindow.xaml` |
| Storage architecture foundation | `docs/adr/001-storage-foundation.md` |
| Схема versioning локального хранилища | `Domain/Storage/SchemaVersion.cs` |
| Migration strategy | `Domain/Storage/IMigration.cs`, `Domain/Storage/IMigrationRunner.cs` |
| Границы между settings, secrets, cache | `docs/GLOSSARY.md` §10, `docs/adr/001-storage-foundation.md` |
| Зелёный build/test baseline | ✅ |

---

## Готовность к следующему этапу

Storage Foundation готов к внедрению:
- ✅ Bootstrap wizard (с проверкой StorageState)
- ✅ Login / local users (с хранением в SQLite)
- ✅ Role-aware UI (с хранением ролей в SQLite)
- ✅ SQLite business cache (с миграциями)
- ✅ Sync engine (с логированием в SQLite)
- ✅ Business-модули Balances, Operations, Documents (с репозиториями поверх SQLite)
