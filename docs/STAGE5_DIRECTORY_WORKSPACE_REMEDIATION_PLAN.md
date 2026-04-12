# План доработок: Stage 5 Directory Production Workspace

**Статус:** Draft  
**Дата:** 2026-04-12  
**Этап:** 5 — Directory Production Workspace  
**Основание:** post-review проверка после заявленного завершения Stage 5

## 1. Цель документа

Зафиксировать конкретные доработки, которые необходимо закрыть после проверки Stage 5, чтобы модуль справочников считался действительно production-ready не только по сборке и unit/integration tests, но и по реальному WPF runtime-поведению.

Документ нужен для того, чтобы:
- убрать runtime-дефекты, не ловящиеся `dotnet build` и текущим набором тестов;
- закрыть разрывы между XAML, ViewModel и theme resources;
- довести UX деталей Items / Categories / Units до заявленного уровня;
- привести документацию Stage 5 к единым правилам авторизации и читаемости;
- ввести минимальный smoke gate для WPF-слоя перед входом в Stage 6.

## 2. Краткий итог проверки

На момент проверки:
- solution собирается с `0 warnings, 0 errors`;
- тесты проходят;
- tree-bindings и observable recommendations выглядят исправленными;
- persistent cache + server-backed mutate path для directory-сценариев уже введены.

Но при этом обнаружены дефекты, которые остаются критичными для acceptance Stage 5:
- отсутствующие `StaticResource` в XAML;
- bindings на несуществующие команды;
- небезопасная фонова́я инициализация с обновлением UI-bound коллекций не из UI thread;
- неполные detail-panels;
- недоведённая нормализация contract matrix.

## 3. Обязательные доработки

### 3.1 P0. Устранить runtime-падение из-за отсутствующих ресурсов темы

**Проблема**

`DirectoryWorkspacePage.xaml` использует:
- `BrushTextSecondary`
- `BrushError`

Эти ресурсы не определены в текущем theme dictionary.

**Риск**

WPF может упасть при открытии страницы или отрисовать страницу с runtime XAML error. Это блокирующий дефект.

**Что сделать**

- Либо добавить в общий theme dictionary:
  - `BrushTextSecondary`
  - `BrushError`
- Либо заменить их на уже существующие ресурсы:
  - `BrushFgMuted`
  - ресурс на базе `Error`

**Требование к решению**

- Нельзя оставлять локальные ad-hoc ресурсы только внутри одной страницы, если цель — общая тема приложения.
- Имена ресурсов должны быть единообразны относительно остальных brush keys.

**Критерий закрытия**

- Directory workspace открывается без XAML runtime errors.
- Все status/error тексты отображаются ожидаемыми цветами.

### 3.2 P0. Исправить bindings команд в XAML

**Проблема**

Часть кнопок привязана к именам команд, которых нет в соответствующих ViewModel.

Примеры проблемных групп:
- Items: `NewCommand`, `SaveCommand`, `DeactivateCommand`, `DeleteInactiveCommand`
- Categories: те же паттерны
- Units: те же паттерны
- Recommendations: `LoadCommand`

При этом в ViewModel используются команды, генерируемые из методов вида:
- `NewItem`
- `NewCategory`
- `NewUnit`
- `SaveSelectedAsync`
- `DeactivateSelectedAsync`
- `DeleteInactiveSelectedAsync`
- `LoadCurrentAsync`

**Риск**

Build остаётся зелёным, но часть кнопок фактически не работает в runtime.

**Что сделать**

- Привести XAML bindings к реальным именам команд, генерируемым Toolkit.
- Либо ввести явные wrapper-команды в ViewModel с теми именами, которые уже используются в XAML.

**Предпочтительный вариант**

- Не плодить лишние алиасы.
- Использовать однообразную naming-конвенцию по всему module:
  - `RefreshCommand`
  - `NewItemCommand` / `NewCategoryCommand` / `NewUnitCommand`
  - `SaveSelectedCommand`
  - `DeactivateSelectedCommand`
  - `DeleteInactiveSelectedCommand`
  - `LoadCurrentCommand`
  - `AnalyzeCommand`

**Критерий закрытия**

- Каждая кнопка в Items / Categories / Units / Recommendations вызывает ожидаемое действие.
- В Output / trace нет binding errors по `Command`.

### 3.3 P0. Убрать небезопасную инициализацию через `Task.Run`

**Проблема**

`DirectoryWorkspaceViewModel` запускает `InitializeAsync()` внутри `Task.Run(...)`.

Дальше этот код заполняет `ObservableCollection`, связанные с WPF view:
- Items
- Categories
- Units
- Tree
- Recommendations

**Риск**

- Обновление UI-bound коллекций из фонового потока.
- Intermittent runtime exceptions уровня dispatcher / collection view.
- Нестабильное поведение при открытии workspace.

**Что сделать**

- Убрать `Task.Run` из конструктора workspace.
- Запускать инициализацию:
  - либо из UI lifecycle hook страницы;
  - либо из async command/activation path на UI thread;
  - либо через orchestration service, который возвращает управление на dispatcher при публикации результатов.

**Допустимые варианты**

- `InitializeAsync` вызывается после navigation activation.
- Данные грузятся в background, но публикация в `ObservableCollection` делается на UI thread.

**Недопустимо**

- Оставлять текущий `Task.Run` с прямым `Rows.Clear()/Add(...)`.

**Критерий закрытия**

- Повторное открытие directory workspace стабильно работает.
- Нет dispatcher/collection-thread exceptions.
- Инициализация и `Refresh All` не нарушают потоковую модель WPF.

### 3.4 P1. Довести detail-panels до полного и честного UX

**Проблема**

Заявлено, что правая панель редактируема и содержит все поля, но фактически:
- Items detail panel не показывает `Description` и `IsActive`;
- Categories detail panel не показывает `Code`, `SortOrder`, `IsActive`;
- Units detail panel не показывает `IsActive`;
- `AiFlagsDisplay` выведен в `TextBox`, хотя это getter-only display field, то есть выглядит редактируемым, но по сути не редактируется.

**Что сделать**

- Для Items добавить:
  - `Name`
  - `Sku`
  - `Description`
  - `CategoryName` или корректный selector/resolver
  - `UnitName` или корректный selector/resolver
  - `IsActive`
  - AI flags как read-only display
- Для Categories добавить:
  - `Name`
  - `Code`
  - `ParentName`
  - `SortOrder`
  - `IsActive`
  - AI flags как read-only display
- Для Units добавить:
  - `Name`
  - `Symbol`
  - `SortOrder`
  - `IsActive`
  - AI flags как read-only display

**Требование к UX**

- Editable fields должны быть визуально отличимы от read-only fields.
- `AiFlagsDisplay` нельзя маскировать под реально редактируемое поле.

**Критерий закрытия**

- Правая панель действительно покрывает полный набор бизнес-полей каждой сущности.
- Пользователь понимает, что редактируется, а что является read-only аналитикой.

### 3.5 P2. Нормализовать Stage 5 contract matrix

**Проблема**

Документ уже читается как UTF-8 и заголовки admin auth приведены к `X-User-Token`, но read-auth формулировки ещё частично остаются в виде `user token, read role`, а не в терминах реального header.

**Что сделать**

- Во всех строках `Auth / headers / role constraints` использовать один формат:
  - `X-User-Token (role: read or higher)`
  - `X-User-Token (role: admin or root)`
- Не смешивать описание ролей с неформальными формулировками типа `user token`.

**Критерий закрытия**

- Вся contract matrix использует единый шаблон описания авторизации.
- Формулировки не противоречат `SYNCSERVER_API_MAP.md`.

### 3.6 P1. Добавить минимальный WPF smoke gate

**Проблема**

Текущие тесты не ловят:
- отсутствующие `StaticResource`;
- неверные XAML command bindings;
- thread-affinity ошибки `ObservableCollection`.

**Что сделать**

- Добавить минимальный набор smoke-проверок для Directory workspace:
  - view создаётся без XAML resource exception;
  - DataContext можно назначить без binding-crash;
  - ключевые команды доступны;
  - `Refresh All` и initial load не нарушают thread-affinity.

**Возможные реализации**

- WPF UI smoke tests;
- отдельный presentation-level test harness;
- scripted manual acceptance checklist, если автотесты пока слишком дороги, но тогда checklist должен стать обязательным release gate.

**Критерий закрытия**

- Stage 5 больше не зависит только от compile/test green.
- Есть воспроизводимый smoke path для WPF runtime.

## 4. Порядок выполнения

### Шаг 1. Стабилизация runtime

Сначала закрыть всё, что может ломать страницу при открытии:
1. theme resources
2. command bindings
3. UI-thread initialization

### Шаг 2. Доведение UX

После стабилизации runtime:
1. полные detail-panels
2. read-only presentation для AI flags
3. визуальная проверка каждого workspace

### Шаг 3. Доведение качества и документации

В конце:
1. нормализация contract matrix
2. WPF smoke gate
3. финальный regression pass

## 5. Definition of Done

Stage 5 может считаться полностью закрытым только если одновременно выполнено всё ниже:

- Directory workspace открывается без runtime XAML/resource errors.
- Все кнопки CRUD / batch / recommendation flow реально работают из UI.
- Инициализация и refresh не обновляют UI-bound коллекции из фонового потока.
- Правая панель Items / Categories / Units действительно покрывает весь набор полей.
- AI flags отображаются как аналитическая read-only информация, а не как псевдо-редактируемые поля.
- `docs/STAGE5_DIRECTORY_CONTRACT_MATRIX.md` использует единый стиль auth-ограничений.
- Есть воспроизводимый WPF smoke gate.
- Build зелёный.
- Regression tests зелёные.

## 6. Минимальный приёмочный сценарий

Перед закрытием remediation необходимо вручную или автоматически подтвердить:

1. Открытие Directory workspace не падает.
2. `Refresh All` отрабатывает без thread/runtime ошибок.
3. В Items работают:
   - `Refresh`
   - `New`
   - `Save`
   - `Deactivate`
   - `Delete inactive`
   - `Sync to batch`
4. То же подтверждено для Categories и Units.
5. Tree tab корректно отображает колонки и строки.
6. Batch tab позволяет:
   - выбрать entity type
   - выбрать action
   - собрать preview
   - выполнить apply
7. Recommendations tab позволяет:
   - `Load Cache`
   - `Run Analysis`
   - `Accept`
   - `Reject`
   - `Sync to batch`
8. Detail-panels содержат полный набор полей и не вводят пользователя в заблуждение насчёт редактируемости.

## 7. Выход из remediation

Только после закрытия этого плана Stage 5 можно считать технически завершённым без скрытого долга в presentation/runtime слое и без переноса дефектов в Stage 6.
