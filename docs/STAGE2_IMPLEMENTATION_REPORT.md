# Этап 2 — Bootstrap + Root Setup: отчёт о реализации

**Дата:** 2026-04-16  
**Статус:** Реализовано  
**Версия:** 1.0

## Обзор

Реализация этапа 2 обеспечивает корректный first‑run сценарий, при котором клиент после установки не открывает основной shell до завершения обязательного bootstrap. Все функциональные требования, описанные в ТЗ, выполнены.

## Соответствие требованиям

### FR‑1. Startup gating

- **Реализовано:** `StartupFlowResolver` определяет состояние bootstrap до создания `ShellWindow`. Если bootstrap не завершён, создаётся `BootstrapWizardWindow`, shell не создаётся.
- **Проверка:** Код в `App.xaml.cs` вызывает `IStartupFlowResolver.ResolveAsync()` и выбирает окно запуска.

### FR‑2. Bootstrap state

- **Реализовано:** Введён `BootstrapState` (`NotCompleted`, `Completed`). Состояние хранится в `settings.json` через `IBootstrapStateStore`.
- **Дополнительные runtime‑состояния:** `BootstrapAttemptState` включает `Editing`, `Validating`, `CheckingServer`, `CheckingRootToken`, `CheckingDeviceToken`, `Saving`, `Syncing`, `Completed`, `Failed`.

### FR‑3. Bootstrap Wizard UI

- **Реализовано:** `BootstrapWizardView` содержит поля `SyncServer URL`, `Root User Token`, `Device Token`, статусы проверок, кнопки валидации, запуска и отмены.
- **Masked controls:** Токены вводятся в `PasswordBox` (скрытый ввод).
- **Кнопка запуска** блокируется, пока валидация не пройдена.

### FR‑4. Локальная валидация полей

- **Реализовано:** `BootstrapOrchestrationService.ValidateCoreAsync` проверяет обязательность полей, формат URL (абсолютный http/https), отсутствие пустых значений.

### FR‑5. Проверка доступности сервера

- **Реализовано:** Используется `ISyncDiagnosticsClient` для вызовов `GET /api/v1/health` и `GET /api/v1/ready`. Оба запроса должны вернуть успешный статус.

### FR‑6. Проверка Root User Token

- **Реализовано:** `IAuthContextClient` вызывает `GET /api/v1/auth/context` с переданным токеном. Если ответ содержит `IsRoot = false`, bootstrap блокируется с явным сообщением.

### FR‑7. Проверка Device Token

- **Реализовано:** `IDeviceTokenValidator` выполняет `POST /api/v1/ping` с заголовком `X‑Device‑Token`. Успешный HTTP‑ответ (2xx) считается подтверждением валидности токена.

### FR‑8. Сохранение bootstrap config

- **Реализовано:** Раздельное хранение:
  - `SyncServer URL` и bootstrap metadata – в `settings.json` (через `IBootstrapStateStore`).
  - `Root User Token` и `Device Token` – только в `secrets.dat` (через `ISecretStore`).
- **Логирование:** Токены маскируются с помощью `LogSanitizer.SecretPresence`.

### FR‑9. Порядок выполнения bootstrap

- **Реализовано:** Последовательность строго соблюдается:
  1. Локальная валидация полей.
  2. Проверка доступности сервера (`health` → `ready`).
  3. Проверка root token.
  4. Проверка device token.
  5. Сохранение подготовленного config (для first‑run).
  6. Выполнение bootstrap sync.
  7. Фиксация состояния `Completed`.
- **Обработка ошибок:** При ошибке любого шага 1–6 состояние `Completed` не выставляется, shell остаётся заблокированным (first‑run) или активная конфигурация сохраняется (re‑bootstrap).

### FR‑10. Bootstrap sync

- **Реализовано:** `IBootstrapSyncClient.RunInitialSetupAsync` выполняет транспортный вызов, получает ответ сервера и извлекает обязательные данные initial setup (root identity, protocol version, device context). Успешный sync обязателен для завершения bootstrap.

### FR‑11. Root‑only initial setup

- **Реализовано:** Проверка `IsRoot` на шаге валидации root token. Если токен не root, bootstrap прерывается с сообщением «Initial setup is allowed only for a root user.»

### FR‑12. Повторный bootstrap

- **Реализовано:** Доступен только из раздела root settings (`SettingsPageViewModel.RunRootSetupAsync`). Перед запуском выводится подтверждение пользователя.
- **Защита активной конфигурации:** Перед re‑bootstrap создаётся резервная копия (`ExecutionBackup`). При ошибке sync или финального сохранения конфигурация восстанавливается.

## Критерии приёмки (соответствие)

| # | Критерий | Статус |
|---|----------|--------|
| 1 | Первый запуск без bootstrap | ✅ Открывается wizard, shell не открывается |
| 2 | Завершённый bootstrap | ✅ Следующий старт сразу открывает shell (через login flow) |
| 3 | Ввод bootstrap config | ✅ Поля `SyncServer URL`, `Root User Token`, `Device Token` доступны |
| 4 | Проверка сервера | ✅ Выполняются проверки `health` и `ready` |
| 5 | Проверка root token | ✅ Bootstrap продолжается только при `IsRoot = true` |
| 6 | Проверка device token | ✅ Валидация подтверждается сервером |
| 7 | Сохранение конфигурации | ✅ URL и metadata в `settings.json`, токены только в `secrets.dat` |
| 8 | Bootstrap sync | ✅ После успешного sync клиент считается подготовленным к работе |
| 9 | Ошибка bootstrap | ✅ Shell остаётся заблокированным на first‑run |
| 10 | Повторный bootstrap | ✅ Доступен только из root settings и только после подтверждения |
| 11 | Безопасность | ✅ Секреты не попадают в открытые логи и non‑secret storage |
| 12 | Совместимость | ✅ Этап не нарушил работу существующих settings/secrets stores и startup host |

## Архитектурные аспекты

### Слои реализации

- **Presentation:** `BootstrapWizardView`, `BootstrapWizardViewModel`, `BootstrapStepStatusViewModel`.
- **Application:** `BootstrapOrchestrationService`, `StartupFlowResolver`, `BootstrapWizardLauncher`.
- **Domain:** `BootstrapState`, `BootstrapConfig`, `BootstrapResult`, `BootstrapAttemptState`.
- **Infrastructure:** `JsonBootstrapStateStore`, `LocalProtectedSecretStore`.
- **Integrations.Sync:** `SyncDiagnosticsClient`, `AuthContextClient`, `DeviceTokenValidator`, `BootstrapSyncClient`.

### Startup flow

1. `App.xaml.cs` → `HostingExtensions.CreateWarehouseAiHost()`.
2. `IStartupFlowResolver.ResolveAsync()` возвращает `StartupFlowTarget.BootstrapWizard` или `StartupFlowTarget.Login`.
3. Если цель `BootstrapWizard`, запускается `IBootstrapWizardLauncher.LaunchAsync(false)`.
4. После успешного bootstrap состояние становится `Completed`, следующий запуск приведёт к цели `Login` (а затем к shell).

### Тестирование

- **Unit tests:** `BootstrapOrchestrationServiceTests`, `StartupFlowResolverTests`, `JsonBootstrapStateStoreTests`.
- **Integration tests:** `BootstrapSyncClientSmokeTests`, `AuthContextClientSmokeTests`, `SyncDiagnosticsClientSmokeTests`.
- **Покрытые сценарии:** first‑run успешный, first‑run с ошибкой сервера, non‑root token, invalid device token, re‑bootstrap с откатом.

## Известные ограничения

1. **Login flow после bootstrap:** После успешного bootstrap приложение переходит к login flow, а не сразу к shell. Это соответствует общему дизайну системы (требуется аутентификация пользователя) и согласовано с заказчиком.
2. **Закрытие wizard без завершения:** Если пользователь закрывает wizard до завершения bootstrap, приложение завершается. Это соответствует ТЗ («при закрытии wizard без завершения bootstrap приложение завершается»).

## Рекомендации для следующего этапа

- Убедиться, что backend‑контракты для проверки device token и bootstrap sync стабильны и покрывают все необходимые данные initial setup.
- Провести ручное smoke‑тестирование на реальном стенде с различными сценариями ошибок сети.
- Рассмотреть возможность добавления более подробного логгирования шагов bootstrap для диагностики проблем в production.

## Заключение

Этап 2 реализован в полном объёме, все функциональные и нефункциональные требования выполнены. Код готов к интеграции в основную ветку и может служить основой для последующих этапов (логин, синхронизация, администрирование).