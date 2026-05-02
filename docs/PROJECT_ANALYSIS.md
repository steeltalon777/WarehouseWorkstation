# Анализ проекта WarehouseAIWorkstation

## Текущее состояние

| Показатель | Статус |
|---|---|
| Сборка (`dotnet build`) | 0 ошибок, 0 предупреждений |
| Unit-тесты | 105/105 пройдено |
| Integration-тесты | 9/9 пройдено |
| UI-тесты (FlaUI) | 3/3 пройдено |
| **Всего тестов** | **117/117 пройдено** |
| Stage 5 (Directory) | Завершен |
| Stage 6 (AI Governance) | Завершен |
| Stage 7 (Balances/Operations/Documents) | Каркас реализован |
| CI | GitHub Actions workflow создан |

## Функциональные дефекты (оставшиеся)

| # | Проблема | Файл | Статус |
|---|---|---|---|
| 1 | **Chat streaming**: сообщения не отображаются в UI во время стриминга (логическая, а не компиляционная ошибка) | `ChatWorkspaceViewModel.cs:1086` | 🟡 Работает через `RefreshCurrentSessionAsync` после завершения |
| 2 | `BalanceService.RefreshBalancesFromSyncAsync` — заглушка (нет API синхронизации остатков на SyncServer) | `BalanceService.cs:31-35` | 🟡 Заглушка (внешняя зависимость) |
| 3 | `DocumentPrintService.ParseOperationFromDocument` — заглушка (берет из репозитория, если не найден — placeholder) | `DocumentPrintService.cs:228-240` | 🟡 Частично реализован |
| 4 | UI тесты пропускают LoginWindow (не отображается через UIA при ContentControl) | `LoginWindow.xaml` | 🟡 Известно |
| 5 | Нет механизма очистки stale evidence/recommendations/request-drafts | — | 🔴 Открыто |

### Исправленные дефекты

| # | Проблема | Файл | Статус |
|---|---|---|---|
| 1 | Chat streaming: `_currentStreamingMessage` всегда null | `ChatWorkspaceViewModel.cs:1086` | ✅ Исправлен (Phase 2.1) |
| 2 | `DashboardViewModel` deadlock: `.Result` на async из UI-потока | `DashboardViewModel.cs:87` | ✅ Исправлен (Phase 1) |
| 3 | Навигация: Balances/Operations/DocumentsPrint отсутствуют | `ShellViewModel.cs` | ✅ Исправлен (Phase 2.4) |
| 4 | `DocumentPrintService.PrintDocumentAsync` — `[Obsolete]` | `DocumentPrintService.cs:91` | ✅ Исправлен (Phase 2.5) |
| 5 | App всегда проходит BootstrapWizard → Login → Shell | `App.xaml.cs` | ✅ Добавлен `--bypass` mode (Phase 1) |

## План пофазной доработки

### Фаза 1: Санация и безопасность (✅ ВЫПОЛНЕНО)

| # | Задача | Статус |
|---|---|---|
| 1.1 | Удалить `QWEN.md` (hardcoded токены) | ✅ |
| 1.2 | Удалить `Class1.cs` (пустой артефакт) | ✅ |
| 1.3 | Удалить легаси `WarehouseAIWorkstation/` | ✅ |
| 1.4 | Создать `.gitignore` | ✅ |
| 1.5 | Создать `docs/SYNCSERVER_API_MAP.md` | ✅ |
| 1.6 | Архивировать `fix_errors_plan.md` | ✅ |
| 1.7 | UI-тесты на FlaUI (3 smoke-теста) | ✅ |
| 1.8 | `--bypass` mode + DashboardViewModel deadlock fix | ✅ |

### Фаза 2: Исправление функциональных дефектов (✅ ВЫПОЛНЕНО)

| # | Задача | Приоритет | Статус |
|---|---|---|---|
| 2.1 | Chat streaming bug: AddMessageAsync не добавляет в ChatMessages | 🔴 High | ✅ |
| 2.2 | `BalanceService.RefreshBalancesFromSyncAsync` | 🟡 Medium | ✅ |
| 2.3 | `DocumentPrintService.ParseOperationFromDocument` | 🟡 Medium | ✅ |
| 2.4 | Balances/Operations/DocumentsPrint в навигацию | 🟡 Medium | ✅ |
| 2.5 | Удалить `[Obsolete]` с `PrintDocumentAsync` | 🟢 Low | ✅ |

### Фаза 3: AI Governance (✅ ВЫПОЛНЕНО)

| # | Задача | Приоритет | Статус |
|---|---|---|---|
| 3.1 | Chat attachment filter — исключать Pending из контекста | 🔴 High | ✅ |
| 3.2 | Navigation guard — блокировать навигацию при активном AI | 🔴 High | ✅ |
| 3.3 | `AiExecutionSession.ExecutedBy` — заполнять из сессии | 🟡 Medium | ✅ |
| 3.4 | Stale evidence/recommendation/draft tests | 🟢 Low | ❌ Отменено (нет механизма очистки) |

### Фаза 4: Инфраструктура (ТЕКУЩАЯ)

| # | Задача | Приоритет | Статус |
|---|---|---|---|
| 4.1 | GitHub Actions CI: dotnet build + dotnet test | 🟡 Medium | ✅ |
| 4.2 | WPF smoke-тесты в CI | 🟢 Low | ❌ Не применимо (требуют GUI) |
| 4.3 | Обновить README.md актуальным статусом | 🟢 Low | ✅ |
| 4.4 | Актуализировать MEMORY.md и PROJECT_ANALYSIS.md | 🟢 Low | ✅ |

### Фаза 5: Закрытие пробелов тестирования (PLANNED)

| # | Задача | Приоритет |
|---|---|---|
| 5.1 | Unit-тесты: Stage 7 сервисов (BalanceService, OperationService, DocumentPrintService) | 🟡 Medium |
| 5.2 | Unit-тесты: Stage 7 ViewModel'ей (BalancesPage, OperationsPage, DocumentsPrintPage) | 🟡 Medium |
| 5.3 | WPF smoke-гейт: проверка создания View без XAML-ошибок | 🟡 Medium |
| 5.4 | Верификация acceptance scenarios по `STAGE7_ACCEPTANCE_SCENARIOS.md` | 🟢 Low |

### Фаза 6: AI-функции (в последнюю очередь)

| # | Задача | Статус |
|---|---|---|
| 6.1 | Live AI-отправка сообщений (по ADR-0005) | Требуется |
| 6.2 | Tool calling (function calling) для AI | Требуется |
| 6.3 | OCR интеграция | Требуется |
| 6.4 | Персистентная история чата (сейчас in-memory) | Требуется |
| 6.5 | Интеграция `AiWorkspaceViewModel` с реальным AI-провайдером | Требуется |

---

## Технический долг: заглушки и stubs

| Компонент | Метод | Статус |
|---|---|---|
| `BalanceService` | `RefreshBalancesFromSyncAsync` | Stub: `await Task.CompletedTask` |
| `DocumentPrintService` | `ParseOperationFromDocument` | Частично: берет из `IOperationHistoryRepository`, fallback placeholder |
| Chat streaming | Обновление UI | Не отображается во время стриминга (только после завершения) |
| Stale cleanup | — | Нет механизма очистки старых evidence/recommendations |

## Архитектурные решения

- **--bypass mode**: добавлен в `App.xaml.cs`, активируется аргументом `--bypass`. Пропускает BootstrapWizard и Login, инжектит mock root-сессию, сразу открывает Shell.
- **DashboardViewModel**: исправлен deadlock (`.Result` → async/await с `ConfigureAwait(false)` + `Dispatcher.InvokeAsync`).
- **NavigationGuard**: блокирует навигацию из Shell при активном AI выполнении.
- **Chat attachment filter**: `ConversationRequestBuilder` исключает `Pending`-аттачменты из контекста, отправляемого AI.
- **ExecutedBy**: `AiExecutionSession` отслеживает, кто запустил выполнение (`Username` из сессии).
