# Подготовительное ТЗ к Этапу 7: Balances + Operations + Documents + Hardening

## Контекст

Текущая реализация WarehouseAIWorkstation содержит базовую инфраструктуру для работы со справочниками, AI-чатом, аттачментами, рекомендациями и логированием. Однако для закрытия операционно-бизнесового контура недостаёт трёх ключевых рабочих пространств (workspace):

1. **Balances Workspace** – просмотр и управление остатками ТМЦ по складам.
2. **Operations Workspace** – создание и отслеживание операций (перемещения, списания, инвентаризации).
3. **Documents / Print Workspace** – локальная генерация накладных, предпросмотр, печать, сохранение и регистрация метаданных снимков печати.

Кроме того, требуется донастройка ролевого доступа (role‑aware access) для новых модулей и подготовка фундамента для последующего hardening (тесты, производительность, полировка UX, сценарии приёмки).

Настоящее ТЗ описывает работы, которые необходимо выполнить **перед** основным этапом 7, чтобы кодовая база была готова к интеграции и финальному hardening.

## Текущий пробел

### 1. Отсутствуют ViewModel и View

| Модуль               | ViewModel | View (XAML) | Навигация |
|----------------------|-----------|-------------|-----------|
| Balances Workspace   | Нет       | Нет         | Нет       |
| Operations Workspace | Нет       | Нет         | Нет       |
| Documents/Print      | Нет       | Нет         | Нет       |

### 2. Не хватает доменных сервисов

- **BalanceService** – загрузка, фильтрация, агрегация остатков (использует `IBalanceRepository`).
- **OperationService** – создание операций, валидация, запись в `IOperationHistoryRepository`.
- **DocumentPrintService** – генерация PDF/HTML накладных, управление шаблонами, печать, сохранение snapshot‑метаданных.

### 3. Нет таблиц БД для документов и печати

В миграциях `InitialSchemaMigration` отсутствуют таблицы для:
- `PrintedDocuments` (или `DocumentTemplates`)
- `PrintSnapshots` (метаданные сгенерированных документов)

### 4. Ролевой доступ не настроен

В `RoleAwareNavigationResolver` нет правил видимости для новых страниц. Не определены роли, которые могут видеть/редактировать балансы, операции, документы.

### 5. Тестовое покрытие нулевое

Для перечисленных модулей нет ни юнит‑, ни интеграционных тестов.

## Задачи на доделку

### Задача 1. Расширение перечисления AppPageKey

**Файл:** `src/WarehouseAIWorkstation.Domain/Enums/AppPageKey.cs`

Добавить три новых значения:

```csharp
public enum AppPageKey
{
    // существующие значения...
    Balances,
    Operations,
    DocumentsPrint
}
```

### Задача 2. Создание ViewModel и View для Balances Workspace

**ViewModel:** `src/WarehouseAIWorkstation.Presentation/ViewModels/Balances/BalancesPageViewModel.cs`

- Наследует `PageViewModelBase`.
- Использует `IBalanceRepository` и `BalanceService` (см. задачу 4).
- Предоставляет свойства:
  - `ObservableCollection<Balance> Balances`
  - `Balance SelectedBalance`
  - `string FilterByItemCode`
  - `string FilterBySite`
- Команды:
  - `LoadBalancesCommand`
  - `RefreshBalancesCommand`
  - `ExportToCsvCommand`

**View:** `src/WarehouseAIWorkstation.Presentation/Views/Balances/BalancesPage.xaml`

- DataGrid с колонками: ItemCode, ItemName, Site, Quantity, Unit, LastSynced.
- Панель фильтров (TextBox для кода ТМЦ, ComboBox для склада).
- Кнопки “Обновить”, “Экспорт”.

### Задача 3. Создание ViewModel и View для Operations Workspace

**ViewModel:** `src/WarehouseAIWorkstation.Presentation/ViewModels/Operations/OperationsPageViewModel.cs`

- Использует `IOperationHistoryRepository` и `OperationService`.
- Свойства:
  - `ObservableCollection<OperationHistoryEntry> Operations`
  - `OperationHistoryEntry SelectedOperation`
  - `DateTime FilterFrom`, `DateTime FilterTo`
- Команды:
  - `LoadOperationsCommand`
  - `CreateOperationCommand` (открывает диалог создания операции)
  - `FilterByDateRangeCommand`

**View:** `src/WarehouseAIWorkstation.Presentation/Views/Operations/OperationsPage.xaml`

- DataGrid с колонками: OperationId, Type, Description, ExecutedAt, ExecutedBy.
- Панель фильтров по дате.
- Кнопка “Создать операцию”.

### Задача 4. Создание ViewModel и View для Documents/Print Workspace

**ViewModel:** `src/WarehouseAIWorkstation.Presentation/ViewModels/Documents/DocumentsPrintPageViewModel.cs`

- Использует `DocumentPrintService`.
- Свойства:
  - `ObservableCollection<PrintedDocument> Documents`
  - `PrintedDocument SelectedDocument`
  - `string TemplateName`
- Команды:
  - `GenerateInvoiceCommand` – генерация накладной на основе выбранной операции.
  - `PreviewCommand` – предпросмотр в отдельном окне.
  - `PrintCommand` – отправка на принтер.
  - `SavePdfCommand` – сохранение PDF в папку документов.
  - `RegisterSnapshotCommand` – регистрация метаданных печати.

**View:** `src/WarehouseAIWorkstation.Presentation/Views/Documents/DocumentsPrintPage.xaml`

- Список документов (DataGrid).
- Панель управления с кнопками “Создать”, “Просмотреть”, “Печать”, “Сохранить”.
- Область предпросмотра (возможно, embedded WebBrowser или PDF viewer).

### Задача 5. Реализация сервисов

**BalanceService** (`src/WarehouseAIWorkstation.Application/Services/BalanceService.cs`)

- Методы:
  - `GetAllBalancesAsync`
  - `GetBalancesByItemAsync(string itemId)`
  - `GetBalancesBySiteAsync(string siteId)`
  - `RefreshBalancesFromSyncAsync` (заглушка, в будущем – вызов SyncServer)

**OperationService** (`src/WarehouseAIWorkstation.Application/Services/OperationService.cs`)

- Методы:
  - `CreateOperationAsync(OperationCreateRequest request)`
  - `GetRecentOperationsAsync(int limit)`
  - `GetOperationsByDateRangeAsync(DateTime from, DateTime to)`

**DocumentPrintService** (`src/WarehouseAIWorkstation.Application/Services/DocumentPrintService.cs`)

- Методы:
  - `GenerateInvoiceAsync(OperationHistoryEntry operation)`
  - `PreviewDocumentAsync(PrintedDocument document)`
  - `PrintDocumentAsync(PrintedDocument document, string printerName)`
  - `SaveDocumentAsPdfAsync(PrintedDocument document, string filePath)`
  - `RegisterPrintSnapshotAsync(PrintedDocument document, PrintSnapshotMetadata metadata)`

### Задача 6. Расширение миграций БД

**Файл:** `src/WarehouseAIWorkstation.Infrastructure/Storage/Migrations/InitialSchemaMigration.cs` (или отдельная миграция `DocumentPrintSchemaMigration`)

Добавить таблицы:

```sql
CREATE TABLE IF NOT EXISTS PrintedDocuments (
    Id TEXT PRIMARY KEY,
    OperationId TEXT NOT NULL,
    DocumentType TEXT NOT NULL, -- 'invoice', 'act', 'report'
    TemplateName TEXT,
    GeneratedAt TEXT NOT NULL,
    FilePath TEXT,
    Metadata TEXT
);

CREATE TABLE IF NOT EXISTS PrintSnapshots (
    Id TEXT PRIMARY KEY,
    DocumentId TEXT NOT NULL,
    PrintedAt TEXT NOT NULL,
    PrinterName TEXT,
    PageCount INTEGER,
    SnapshotMetadata TEXT,
    FOREIGN KEY (DocumentId) REFERENCES PrintedDocuments(Id)
);
```

### Задача 7. Настройка ролевого доступа

**Файл:** `src/WarehouseAIWorkstation.Application/Contracts/IRoleAwareNavigationResolver.cs`

В методе `IsPageVisible` добавить ветки для новых страниц:

```csharp
AppPageKey.Balances => role is "chief_storekeeper" or "storekeeper" or "warehouseman",
AppPageKey.Operations => role is "chief_storekeeper" or "storekeeper",
AppPageKey.DocumentsPrint => role is "chief_storekeeper" or "storekeeper" or "accountant",
```

### Задача 8. Регистрация в DI-контейнере

**Файл:** `src/WarehouseAIWorkstation.App/Bootstrap/ServiceCollectionExtensions.cs`

Зарегистрировать новые сервисы и ViewModel:

```csharp
services.AddSingleton<BalanceService>();
services.AddSingleton<OperationService>();
services.AddSingleton<DocumentPrintService>();

services.AddSingleton<BalancesPageViewModel>();
services.AddSingleton<OperationsPageViewModel>();
services.AddSingleton<DocumentsPrintPageViewModel>();
```

Добавить страницы в словарь навигации (`NavigationExtensions`):

```csharp
[AppPageKey.Balances] = provider.GetRequiredService<BalancesPageViewModel>(),
[AppPageKey.Operations] = provider.GetRequiredService<OperationsPageViewModel>(),
[AppPageKey.DocumentsPrint] = provider.GetRequiredService<DocumentsPrintPageViewModel>(),
```

### Задача 9. Базовые юнит-тесты

Создать тестовые классы в `tests/WarehouseAIWorkstation.UnitTests/`:

- `BalanceServiceTests`
- `OperationServiceTests`
- `DocumentPrintServiceTests`
- `BalancesPageViewModelTests`
- `OperationsPageViewModelTests`
- `DocumentsPrintPageViewModelTests`

Каждый тест должен проверять основные сценарии и взаимодействие с заглушками репозиториев.

## Критерии завершения

- [ ] Новые значения `AppPageKey` добавлены.
- [ ] ViewModel и View созданы, компилируются, не вызывают runtime‑ошибок при открытии.
- [ ] Сервисы реализованы и зарегистрированы в DI.
- [ ] Таблицы БД создаются миграцией.
- [ ] Навигация отображает новые пункты меню в соответствии с ролями.
- [ ] Написаны юнит‑тесты с覆盖率 >70% для новых классов.
- [ ] Весь код проходит статический анализ (никаких warnings уровня Error).

## Примечания

1. **Печать** – на первом этапе можно использовать стандартный `PrintDialog` и сохранение в PDF с помощью библиотеки (например, `PuppeteerSharp` или `QuestPDF`). Выбор технологии должен быть согласован.
2. **Генерация накладных** – шаблон может быть реализован как Razor‑страница, генерирующая HTML, который затем конвертируется в PDF.
3. **Метаданные печати** – достаточно хранить JSON с информацией о принтере, количестве страниц, времени печати.
4. **Интеграция с SyncServer** – в рамках доделки реализуется только клиентская часть; синхронизация балансов и операций с сервером остаётся заглушкой (возвращаются тестовые данные).

После выполнения этого ТЗ кодовая база будет содержать все необходимые компоненты для перехода к **Этапу 7**, где будет произведена интеграция модулей, полировка UX, нагрузочное тестирование, написание сценариев приёмки и формирование release notes.

---
**Версия:** 1.0  
**Дата:** 2026-04-13  
**Ответственный:** архитектор WarehouseAIWorkstation