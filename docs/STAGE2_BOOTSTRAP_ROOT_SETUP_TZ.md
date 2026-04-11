# ТЗ: Этап 2 — Bootstrap + Root Setup

**Статус:** Draft  
**Дата:** 2026-04-11  
**Этап:** 2 — Bootstrap + Root Setup

## 1. Цель этапа

Сделать корректный `first-run` сценарий, при котором клиент после установки не открывает основной shell до завершения обязательного bootstrap.

Этап должен обеспечить:
- первичную подготовку клиента к работе через отдельный bootstrap wizard;
- выполнение initial setup только под `root`-пользователем;
- сохранение минимально необходимой конфигурации и секретов;
- выполнение начального bootstrap sync;
- запрет повторного bootstrap вне root settings и без подтверждения.

Итоговое требование этапа:

> После установки root может подготовить клиент к работе, а shell не открывается до завершения bootstrap.

## 2. Контекст

На текущий момент в клиенте уже есть:
- host-based startup через `App.xaml.cs` и DI bootstrap;
- живые diagnostics для SyncServer (`/api/v1/health`, `/api/v1/ready`, `/api/v1/auth/context`);
- `settings.json` для несекретных настроек;
- `secrets.dat` c DPAPI для секретов;
- storage foundation и модель состояний локального хранилища.

Текущее ограничение:
- при старте приложение всегда создаёт `ShellWindow`;
- first-run не блокирует доступ к shell;
- отдельный bootstrap flow и bootstrap state отсутствуют;
- в текущем transport-слое нет отдельного формализованного контракта проверки `Device Token`.

## 3. Scope этапа

### Входит в этап

- First Run Bootstrap Wizard
- startup-gating между bootstrap wizard и shell
- ввод и валидация:
  - `SyncServer URL`
  - `Root User Token`
  - `Device Token`
- проверки:
  - доступность сервера
  - валидность `root token`
  - валидность `device token`
- сохранение bootstrap config
- выполнение bootstrap sync
- root-only initial setup
- повторный bootstrap только из root settings и только с подтверждением

### Не входит в этап

- полноценный login flow
- local users
- role-aware UI во всём приложении
- полноценный бизнес-sync всех модулей
- настройка AI provider как обязательная часть bootstrap
- миграции бизнес-данных beyond storage foundation

## 4. Термины

- **Bootstrap** — обязательный начальный сценарий подготовки клиента к работе.
- **First run** — первый запуск клиента на новой установке, когда bootstrap ещё не завершён.
- **Bootstrap Wizard** — отдельное окно или полноэкранный стартовый сценарий, который запускается вместо shell.
- **Bootstrap config** — минимальный набор параметров, достаточный для initial setup.
- **Bootstrap sync** — начальная синхронизация/инициализация клиента после успешной валидации bootstrap config.
- **Root User Token** — токен пользователя с root-правами, разрешающий initial setup.
- **Device Token** — токен устройства/клиента, используемый для привязки или bootstrap sync.
- **Root settings** — раздел настроек, из которого допускается только повторный bootstrap.

## 5. Целевое поведение

### 5.1 First run

При запуске приложения на новой установке:
- приложение сначала определяет bootstrap state;
- если bootstrap не завершён, основной shell не создаётся и не показывается;
- вместо shell открывается Bootstrap Wizard;
- пользователь не может перейти к рабочим модулям до успешного завершения bootstrap;
- при закрытии wizard без завершения bootstrap приложение завершается.

### 5.2 После успешного bootstrap

После успешного завершения bootstrap:
- bootstrap state помечается как завершённый;
- bootstrap config и секреты сохраняются в постоянное хранилище;
- bootstrap sync считается успешно завершённым;
- основной shell открывается в том же запуске приложения;
- последующие старты приложения сразу открывают shell.

### 5.3 Повторный bootstrap

После успешного initial setup:
- повторный bootstrap доступен только из root settings;
- перед запуском повторного bootstrap требуется явное подтверждение пользователя;
- повторный bootstrap не должен автоматически сбрасывать рабочую активную конфигурацию до момента успешного завершения нового bootstrap;
- при ошибке повторного bootstrap клиент должен остаться на последней валидной рабочей конфигурации.

## 6. Функциональные требования

### FR-1. Startup gating

Клиент должен иметь явную startup-развилку до создания основного окна:
- приложение обязано проверить bootstrap state до вызова создания `ShellWindow`;
- если bootstrap state = `Completed`, разрешается создание shell;
- если bootstrap state != `Completed`, shell создавать нельзя;
- решение о стартовом окне должно приниматься в app bootstrap layer, а не в Presentation.

Минимальное техническое следствие:
- текущий unconditional path `App.xaml.cs -> WindowFactory.CreateShellWindow()` должен быть заменён на условный startup flow.

### FR-2. Bootstrap state

Для этапа должен быть введён постоянный bootstrap state.

Минимально требуется различать:
- `NotCompleted`
- `Completed`

Дополнительно допустимо ввести runtime-состояния попытки bootstrap:
- `Editing`
- `Validating`
- `Saving`
- `Syncing`
- `Failed`

Требования к bootstrap state:
- состояние должно храниться в persistent storage;
- состояние `Completed` выставляется только после полного успешного bootstrap;
- неуспешная попытка first-run bootstrap не должна открывать shell;
- неуспешная попытка re-bootstrap не должна стирать последнюю рабочую активную конфигурацию.

### FR-3. Bootstrap Wizard UI

Wizard должен предоставлять:
- поле `SyncServer URL`
- поле `Root User Token`
- поле `Device Token`
- явные статусы проверок по каждому шагу
- общую область ошибок/результатов
- кнопку запуска bootstrap
- кнопку отмены

Требования к UX:
- токены вводятся в masked controls;
- поля нельзя считать валидными только по факту непустого значения;
- кнопка запуска bootstrap недоступна, пока обязательные проверки не завершены успешно;
- пользователь должен видеть, какой именно шаг не прошёл.

### FR-4. Локальная валидация полей

До сетевых вызовов wizard обязан выполнить локальную валидацию:
- `SyncServer URL` обязателен;
- URL должен быть абсолютным `http` или `https`;
- `Root User Token` обязателен;
- `Device Token` обязателен;
- пустые или пробельные значения не допускаются.

### FR-5. Проверка доступности сервера

Проверка доступности SyncServer обязательна.

Минимальный критерий прохождения:
- успешный вызов `GET /api/v1/health`;
- успешный вызов `GET /api/v1/ready`.

Проверка считается неуспешной, если:
- сервер недоступен по сети;
- превышен таймаут;
- любой из обязательных endpoints вернул неуспешный статус.

### FR-6. Проверка Root User Token

Проверка `Root User Token` обязательна.

Минимальный критерий прохождения:
- успешный вызов `GET /api/v1/auth/context` с переданным user token;
- сервер подтверждает авторизацию;
- сервер возвращает признак root-доступа.

Требование к результату:
- bootstrap можно продолжать только если токен принадлежит `root`;
- валидный, но не-root токен должен считаться ошибкой bootstrap;
- сообщение об ошибке должно явно объяснять, что initial setup разрешён только для root.

### FR-7. Проверка Device Token

Проверка `Device Token` обязательна.

Требование этапа:
- должен существовать отдельный прикладной контракт проверки `Device Token` или эквивалентный шаг bootstrap sync, который однозначно подтверждает валидность токена для данного клиента.

Критерий приёмки:
- `Device Token` не может считаться валидным только на основании непустого значения;
- система должна получить положительное подтверждение со стороны SyncServer;
- ошибка валидации device token должна быть отделена от ошибки root token и от ошибки доступности сервера.

Примечание:
- в текущем клиентском коде отдельный transport-контракт для `Device Token` ещё не формализован;
- если backend не даёт отдельного precheck endpoint, допускается подтверждать device token на первом обязательном шаге bootstrap sync, но в UI это должно отображаться как отдельная проверка.

### FR-8. Сохранение bootstrap config

После успешной проверки обязательных полей клиент должен сохранить bootstrap config в постоянное хранилище.

Разделение данных обязательно:
- `SyncServer URL` и неcекретные bootstrap metadata сохраняются в `settings.json`;
- `Root User Token` и `Device Token` сохраняются только в `secrets.dat`;
- токены не должны сохраняться в `settings.json`;
- токены не должны логироваться в открытом виде.

Минимальный состав bootstrap metadata в non-secret storage:
- признак завершённого bootstrap;
- дата/время успешного bootstrap;
- last successful `SyncServer URL`;
- сведения о последней успешной root identity без хранения секрета, если сервер их возвращает.

### FR-9. Порядок выполнения bootstrap

Bootstrap обязан выполняться в следующем порядке:

1. Локальная валидация полей.
2. Проверка доступности сервера.
3. Проверка root token.
4. Проверка device token.
5. Сохранение bootstrap config как подготовленного к bootstrap.
6. Выполнение bootstrap sync.
7. Фиксация состояния `Completed`.
8. Открытие shell.

Требования к ошибкам:
- если любой шаг 1-6 завершился ошибкой, состояние `Completed` не выставляется;
- если ошибка случилась во время first-run bootstrap, shell остаётся заблокированным;
- если ошибка случилась во время re-bootstrap, активная рабочая конфигурация не должна быть потеряна.

### FR-10. Bootstrap sync

Этап должен включать отдельный шаг `bootstrap sync`.

Bootstrap sync обязан:
- выполняться после успешной валидации и сохранения bootstrap config;
- использовать `SyncServer URL`, `Root User Token` и `Device Token`;
- выполняться только в root-контексте;
- завершаться формальным результатом `Success` или `Failure`.

Минимальная цель bootstrap sync:
- подготовить клиент к дальнейшей работе, чтобы после bootstrap shell открывался не в пустое состояние, а в состоянии готовности к следующим этапам системы.

Минимальный результат bootstrap sync:
- клиент получает и сохраняет обязательные данные initial setup, определённые серверным контрактом;
- если обязательные данные не получены, bootstrap считается незавершённым.

Примечание:
- точный состав bootstrap payload должен быть определён transport-контрактом SyncServer;
- без server-side контракта на bootstrap sync этап не может считаться полностью закрытым.

### FR-11. Root-only initial setup

Initial setup должен быть доступен только для root.

Это означает:
- завершить первый bootstrap можно только с root token;
- попытка пройти bootstrap с non-root токеном блокируется;
- root-only ограничение должно применяться на уровне application workflow, а не только текстом в UI.

### FR-12. Повторный bootstrap

Повторный bootstrap допускается только после успешного initial setup и только из root settings.

Требования:
- отдельной точки входа вне root settings быть не должно;
- перед стартом re-bootstrap пользователь должен подтвердить действие;
- подтверждение должно явно сообщать, что будет выполнен повторный bootstrap клиента;
- пользователь должен иметь возможность отменить действие до запуска сетевых операций.

Дополнительные требования:
- re-bootstrap использует тот же базовый workflow, что и first-run bootstrap;
- допускается предзаполнение полей текущей конфигурацией;
- при успешном re-bootstrap новая конфигурация становится активной;
- при неуспешном re-bootstrap клиент продолжает работать на последней успешной конфигурации.

## 7. Архитектурные требования

### 7.1 Разделение по слоям

Реализация этапа должна соответствовать текущей layered architecture:
- Presentation отвечает за wizard UI и отображение статусов;
- Application отвечает за orchestration bootstrap flow;
- Infrastructure отвечает за сохранение bootstrap settings/secrets;
- Integrations.Sync отвечает за transport-контракты bootstrap validation и bootstrap sync;
- App bootstrap layer отвечает за выбор стартового окна.

### 7.2 Новые прикладные сервисы

На уровне требований должен появиться orchestration-слой bootstrap.

Минимально требуется выделить:
- сервис определения startup flow;
- сервис bootstrap orchestration;
- модели результата bootstrap/checks;
- transport-клиент или transport-клиенты для device validation и bootstrap sync.

Не допускается:
- прямой HTTP из ViewModel;
- прямая запись файлов из ViewModel;
- принятие startup-решения внутри `ShellViewModel`.

### 7.3 Startup flow

Точка принятия startup-решения должна находиться до создания `ShellWindow`.

Ожидаемая логика:
- приложение поднимает host;
- загружает bootstrap state;
- если bootstrap завершён, создаёт shell;
- если bootstrap не завершён, создаёт bootstrap wizard.

### 7.4 Нейминг и доменная чистота

В пользовательских текстах и доменных моделях этапа следует использовать термины:
- `Root User Token`
- `Device Token`
- `Bootstrap`
- `Root Setup`

Не рекомендуется использовать AI-специфичный нейминг для bootstrap-сущностей, если он не отражает их реальную доменную роль.

## 8. Требования к хранению данных

### 8.1 Non-secret storage

В `settings.json` должны храниться:
- `SyncServer URL`
- bootstrap state
- дата/время последнего успешного bootstrap
- иные несекретные bootstrap metadata

### 8.2 Secret storage

В `secrets.dat` должны храниться:
- `Root User Token`
- `Device Token`

### 8.3 Ограничения

Обязательно:
- не хранить токены в открытом виде в `settings.json`;
- не писать токены в логи;
- использовать уже существующую модель раздельного хранения settings/secrets;
- не ломать существующую работу `settings.json` и `secrets.dat`.

## 9. Сценарии

### SC-1. Первый запуск, успешный bootstrap

1. Пользователь запускает клиент на новой установке.
2. Shell не открывается.
3. Открывается Bootstrap Wizard.
4. Пользователь вводит `SyncServer URL`, `Root User Token`, `Device Token`.
5. Все проверки проходят успешно.
6. Конфигурация сохраняется.
7. Выполняется bootstrap sync.
8. Bootstrap state становится `Completed`.
9. Открывается основной shell.

### SC-2. Первый запуск, сервер недоступен

1. Пользователь вводит bootstrap config.
2. Проверка `health/ready` не проходит.
3. Wizard показывает ошибку доступности сервера.
4. Shell не открывается.
5. Пользователь остаётся в wizard и может повторить попытку.

### SC-3. Первый запуск, token не root

1. Пользователь вводит корректный URL и валидный user token без root-прав.
2. Проверка auth context проходит как авторизованная, но не root.
3. Wizard показывает явную ошибку недостаточных прав.
4. Bootstrap блокируется.
5. Shell не открывается.

### SC-4. Первый запуск, device token невалиден

1. Пользователь вводит корректный URL и root token.
2. Проверка device token не проходит.
3. Wizard показывает отдельную ошибку device token.
4. Bootstrap не завершается.
5. Shell не открывается.

### SC-5. Повторный bootstrap

1. Root открывает root settings.
2. Выбирает действие повторного bootstrap.
3. Подтверждает действие.
4. Запускается re-bootstrap flow.
5. Если re-bootstrap успешен, новая конфигурация применяется.
6. Если re-bootstrap неуспешен, предыдущая рабочая конфигурация остаётся активной.

## 10. Нефункциональные требования

- Все ошибки должны быть детерминированно отображены пользователю.
- Секреты должны логироваться только в виде presence/masked summary.
- Bootstrap flow не должен ломать существующий host-based startup.
- Поведение должно быть воспроизводимым при повторных запусках.
- Ошибка bootstrap не должна приводить к открытию shell в partially initialized состоянии.
- Время ожидания сетевых шагов должно быть ограничено и согласовано с существующими diagnostics clients.

## 11. Критерии приёмки

| # | Критерий | Ожидаемый результат |
|---|---|---|
| 1 | Первый запуск без bootstrap | Открывается wizard, shell не открывается |
| 2 | Завершённый bootstrap | Следующий старт сразу открывает shell |
| 3 | Ввод bootstrap config | Доступны поля `SyncServer URL`, `Root User Token`, `Device Token` |
| 4 | Проверка сервера | Выполняются проверки `health` и `ready` |
| 5 | Проверка root token | Bootstrap продолжается только при `IsRoot = true` |
| 6 | Проверка device token | Валидация подтверждается сервером, а не только локально |
| 7 | Сохранение конфигурации | URL и metadata в `settings.json`, токены только в `secrets.dat` |
| 8 | Bootstrap sync | После успешного sync клиент считается подготовленным к работе |
| 9 | Ошибка bootstrap | Shell остаётся заблокированным на first-run |
| 10 | Повторный bootstrap | Доступен только из root settings и только после подтверждения |
| 11 | Безопасность | Секреты не попадают в открытые логи и non-secret storage |
| 12 | Совместимость | Этап не ломает существующие settings/secrets stores и startup host |

## 12. Тестовый контур

Минимальный тестовый контур этапа:

- unit tests:
  - startup flow resolver
  - bootstrap state service
  - правила переходов `NotCompleted -> Completed`
  - блокировка shell при незавершённом bootstrap
- integration tests:
  - first-run success path
  - server unavailable path
  - non-root token path
  - invalid device token path
  - re-bootstrap without config loss on failure
- manual smoke:
  - новая установка
  - успешный bootstrap
  - повторный запуск
  - повторный bootstrap из root settings

## 13. Зависимости

Этап опирается на уже готовые части:
- живые diagnostics
- persistent storage foundation
- нормальное secret/settings storage

Дополнительно для полного закрытия этапа требуется:
- server-side контракт для проверки `Device Token`
- server-side контракт для `bootstrap sync`

## 14. Риски и допущения

- В текущем коде уже есть проверка user/root context, но нет отдельного завершённого прикладного flow для `Device Token`.
- Если backend не предоставляет отдельный precheck `Device Token`, его подтверждение придётся встраивать в bootstrap sync.
- Если bootstrap sync не определяет обязательный payload initial setup, команда рискует формально закрыть UI-часть этапа без реальной подготовки клиента к работе.

## 15. Результат этапа

Этап считается завершённым, если:
- клиент на first-run не открывает shell до завершения bootstrap;
- root может выполнить initial setup через wizard;
- bootstrap config сохраняется корректно и безопасно;
- bootstrap sync выполняется успешно;
- повторный bootstrap возможен только из root settings и только после подтверждения.
