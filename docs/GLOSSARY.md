# Словарь модулей и терминов Warehouse AI Workstation

> **Версия:** 1.0 (Этап 1 — Stabilization + Storage Foundation)  
> **Язык:** Русский (единая локализация)  
> **Область применения:** UI, логирование пользовательского уровня, документация

---

## 1. Модули (Разделы навигации)

| Ключ UiStrings | Термин | Описание |
|---|---|---|
| `Nav_Dashboard` | Главная | Основная страница с обзором подключений, AI-сводок и быстрых действий |
| `Nav_Chat` | AI Чат | Рабочая область для взаимодействия с AI-моделью (сессии, сообщения, контекст) |
| `Nav_DirectoryWorkspace` | Справочники | Управление номенклатурой, категориями, единицами; batch-операции; AI-рекомендации |
| `Nav_Attachments` | Вложения | Управление файлами-вложениями текущей AI-сессии |
| `Nav_Evidence` | Анализ | Просмотр инспектированных сущностей, использованных tools и линий доказательств |
| `Nav_Recommendations` | Рекомендации | Итог аудита: находки, рекомендуемые действия, серьёзность и уверенность |
| `Nav_ToolLog` | Журнал tools | История вызовов read-only tools, доступные инструменты |
| `Nav_Diagnostics` | Диагностика | Проверка состояния SyncServer, AI Provider, AI Identity |
| `Nav_Settings` | Настройки | Глобальные настройки приложения (Sync, AI, контекст, маршрутизация) |

---

## 2. Экраны и рабочие области

| Ключ UiStrings | Термин | Описание |
|---|---|---|
| `Directory_Title` | Справочники | Заголовок рабочей области справочников |
| `Chat_Title` | AI Чат | Заголовок рабочей области чата |
| `Evidence_Title` | Анализ | Заголовок экрана анализа |
| `Recommendations_Title` | Итог аудита | Заголовок экрана рекомендаций |
| `ToolLog_Title` | Журнал tools | Заголовок журнала вызовов инструментов |
| `Diagnostics_Title` | Диагностика | Заголовок экрана диагностики |
| `Settings_Title` | Настройки | Заголовок экрана настроек |
| `Attachments_Title` | Вложения | Заголовок экрана вложений |

---

## 3. Справочники — Вкладки

| Ключ UiStrings | Термин | Описание |
|---|---|---|
| `Directory_Tab_Items` | Номенклатура | Таблица позиций (items) справочника |
| `Directory_Tab_Categories` | Категории | Таблица категорий |
| `Directory_Tab_Units` | Единицы | Таблица единиц измерения |
| `Directory_Tab_Tree` | Дерево | Иерархическое дерево справочника |
| `Directory_Tab_Batch` | Batch | Пакетные операции над выбранными сущностями |
| `Directory_Tab_Recommendations` | AI Рекомендации | Рекомендации AI по очистке справочников |

---

## 4. Типы сущностей

| Сущность | Описание |
|---|---|
| Номенклатура (Item) | Позиция справочника: наименование, артикул, категория, единица измерения |
| Категория (Category) | Категория/группа номенклатуры с иерархией |
| Единица (Unit) | Единица измерения (шт, кг, м и т.д.) |
| Узел дерева (TreeNode) | Элемент иерархической структуры справочника |
| Сессия (ChatSession) | AI-сессия: набор сообщений, вложений, контекст |
| Вложение (Attachment) | Файл, прикреплённый к AI-сессии |
| Находка (Finding) | Элемент аудита: описание проблемы, серьёзность, уверенность, доказательства |
| Рекомендация (Recommendation) | Предложение AI по улучшению/исправлению данных справочника |
| Запись журнала (ToolLogEntry) | Факт вызова инструмента: timestamp, tool, источник, статус, длительность |

---

## 5. Статусы

### 5.1 Состояния чата

| Ключ UiStrings | Термин |
|---|---|
| `ChatState_Idle` | Ожидание |
| `ChatState_PreparingContext` | Подготовка контекста |
| `ChatState_Sending` | Отправка |
| `ChatState_WaitingForResponse` | Ожидание ответа |
| `ChatState_ResponseReady` | Ответ готов |
| `ChatState_Error` | Ошибка |

### 5.2 Статусы вложений

| Ключ UiStrings | Термин |
|---|---|
| `AttachmentStatus_Pending` | В очереди |
| `AttachmentStatus_Classified` | Классифицировано |
| `AttachmentStatus_Ready` | Готово к обработке |
| `AttachmentStatus_Unsupported` | Не поддерживается |
| `AttachmentStatus_Failed` | Ошибка обработки |

### 5.3 Статусы строки состояния (Status Bar)

| Ключ UiStrings | Термин |
|---|---|
| `StatusBar_Unknown` | неизвестно |
| `StatusBar_Online` | онлайн |
| `StatusBar_Error` | ошибка |
| `StatusBar_Waiting` | ожидание |
| `StatusBar_Ok` | ok |
| `StatusBar_Warning` | warning |

### 5.4 Состояния хранилища

| Ключ UiStrings | Термин | Описание |
|---|---|---|
| `Storage_NotInitialized` | Хранилище не инициализировано | Схема отсутствует, требуется инициализация |
| `Storage_Initialized` | Хранилище инициализировано | Схема создана, готова к работе |
| `Storage_MigrationRequired` | Требуется миграция | Версия схемы устарела, нужна миграция |
| `Storage_MigrationFailed` | Ошибка миграции | Миграция завершилась неудачно |
| `Storage_Ready` | Хранилище готово | Схема актуальна, хранилище готово к работе |

---

## 6. Режимы и стили чата

| Ключ UiStrings | Термин | Описание |
|---|---|---|
| `ChatMode_GeneralAnalysis` | Общий анализ | Стандартный режим AI-анализа |
| `ChatMode_DirectoryAudit` | Аудит справочника | Специализированный режим для аудита справочников |
| `ResponseStyle_DetailedAnalysis` | Подробный анализ | Развёрнутый ответ с пояснениями |
| `ResponseStyle_Standard` | Стандартный | Стандартный стиль ответа |

---

## 7. Роли сообщений

| Ключ UiStrings | Термин |
|---|---|
| `Role_System` | Система |
| `Role_User` | Пользователь |
| `Role_Assistant` | Ассистент |
| `Role_Tool` | Tool |
| `Role_Status` | Статус |

---

## 8. Системные сообщения и уведомления

| Ключ UiStrings | Термин |
|---|---|
| `Notification_DiagnosticsUpdated` | Диагностика обновлена |
| `Notification_SettingsSaved` | Настройки сохранены |
| `Notification_SettingsReset` | Настройки сброшены к значениям по умолчанию |
| `Notification_NewSessionCreated` | Создана новая AI-сессия |
| `Notification_DirectoryAuditCompleted` | Directory audit completed |
| `SettingsFeedback_Saved` | Настройки сохранены |
| `SettingsFeedback_Loaded` | Настройки загружены |
| `DiagnosticsFeedback_Updated` | Диагностика обновлена |

---

## 9. Кнопки и действия

| Ключ UiStrings | Термин |
|---|---|
| `Settings_Save` | Сохранить |
| `Settings_Reload` | Перезагрузить |
| `Settings_Reset` | Сбросить по умолчанию |
| `Directory_Refresh` | Обновить |
| `Directory_SyncToBatch` | В batch |
| `Directory_Batch_Apply` | Применить |
| `Directory_Batch_Clear` | Очистить |
| `Directory_Accept` | Принять |
| `Directory_Reject` | Отклонить |
| `Chat_NewSession` | Новая сессия |
| `Chat_SendToModel` | Отправить модели |

---

## 10. Классы данных (Storage)

| Класс данных | Хранилище | Описание |
|---|---|---|
| Глобальные настройки | `settings.json` | Несекретные app-level параметры (URL, таймауты, режимы) |
| Секреты | `secrets.dat` (DPAPI) | Токены, API-ключи — защищённое хранилище |
| Business cache | SQLite (future) | Версионированный кэш бизнес-данных |
| Runtime session | In-memory | Временные данные текущей сессии |
| Schema version | SQLite (future) | Версия схемы хранилища |
| Migration history | SQLite (future) | История применённых миграций |

---

## 11. Правила использования терминов

1. **Все пользовательские строки** хранятся только в `UiStrings.cs`.
2. **Хардкод строк в XAML запрещён** — использовать `{x:Static resources:UiStrings.XXX}`.
3. **Смешение языков запрещено** — весь UI на русском языке.
4. **Технические термины** (Tool, SyncServer, AI Provider, DPAPI, SQLite) сохраняются на английском как общепринятые.
5. **Форматные строки** с `{0}` имеют суффикс `Fmt` (например `Settings_StateFmt`).
6. **Новые строки** добавляются в `UiStrings.cs` с ключом, соответствующим модулю (префикс: `Chat_`, `Directory_`, `Settings_` и т.д.).
