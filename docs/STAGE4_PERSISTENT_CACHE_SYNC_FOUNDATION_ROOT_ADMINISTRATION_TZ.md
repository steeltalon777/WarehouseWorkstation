# ТЗ: Этап 4 — Persistent Cache + Sync Foundation + Root Administration

**Статус:** Draft  
**Дата:** 2026-04-11  
**Этап:** 4 — Persistent Cache + Sync Foundation + Root Administration

## 1. Цель этапа

Сделать настоящий `online-first` фундамент клиента, в котором рабочее состояние хранится не в наборе `in-memory` моделей, а в постоянном локальном cache.

Этап должен обеспечить:
- переход на `SQLite` как основное локальное persistent storage;
- введение постоянных репозиториев для ключевых runtime-наборов данных;
- появление формального sync foundation с состояниями, timestamp-ами и refresh orchestration;
- сохранение результата bootstrap sync в постоянное хранилище;
- root-only административный контур для sync, AI, local users и diagnostics;
- воспроизводимое поведение shell между перезапусками и при временной недоступности сети.

Итоговое требование этапа:

> Клиент должен открывать shell на базе локального persistent cache, уметь выполнять refresh/sync по наборам данных и предоставлять root полноценный административный контур.

## 2. Контекст

К моменту начала этапа в клиенте уже должны быть готовы:
- bootstrap gating и root setup;
- local users, login flow и current session;
- role-aware shell;
- settings/secrets storage;
- базовые typed clients для SyncServer;
- рабочий root-only вход в повторный bootstrap и управление локальными пользователями.

Ограничения текущего состояния до этапа 4:
- значимая часть runtime-данных существует только в памяти процесса;
- chat sessions, tool log, request drafts и другие рабочие сущности не переживают перезапуск клиента;
- sync foundation как единая модель ещё не оформлен;
- нет dataset-level sync metadata;
- нет persistent bootstrap sync snapshot;
- root settings ещё не являются полноценным admin-контуром.

## 3. Scope этапа

### 3.1 Входит в этап

- `SQLite` persistent store
- schema versioning и migrations
- репозитории для:
  - directories
  - sites
  - balances
  - operations/history
  - local users
  - AI sessions
  - recommendations
  - attachment metadata
  - request drafts
  - tool log
  - sync metadata
- persistent bootstrap sync result
- global sync states:
  - `not_bootstrapped`
  - `syncing`
  - `ready`
  - `partial`
  - `error`
- dataset-level sync timestamps / cursors / watermarks
- manual refresh
- root settings sections:
  - `Sync`
  - `AI`
  - `Local Users`
  - `Logs & Diagnostics`
- root-only diagnostics
- export logs / diagnostics snapshot

### 3.2 Не входит в этап

- полноценный двусторонний business sync со сложным разрешением конфликтов
- background-service sync вне UI-процесса
- офлайн-редактирование всех бизнес-модулей
- полный серверный admin-функционал
- замена всей бизнес-логики операций и остатков на production-ready workflow
- долгоживущие distributed locks между несколькими клиентами

## 4. Термины

- **Persistent Cache** — локальное постоянное представление серверных и runtime-данных клиента.
- **Sync Foundation** — прикладной слой, отвечающий за состояния синхронизации, refresh orchestration, метаданные sync и правила переходов.
- **Dataset** — отдельный синхронизируемый набор данных, имеющий собственные watermark / timestamp / state.
- **Manual Refresh** — явный пользовательский запуск обновления данных без полного пере-bootstrap.
- **Bootstrap Sync Snapshot** — сохранённый результат bootstrap sync с обязательными техническими метаданными initial setup.
- **Root Administration** — root-only разделы управления sync, AI, local users, логами и диагностикой.

## 5. Предусловия этапа

Перед началом этапа должны быть закрыты:
- local users и bindings не теряются при `settings save/reset`;
- first login после bootstrap работает на чистой установке;
- `TokenStatus` корректно сохраняется в failure-path;
- в runtime UI-path отсутствуют синхронные блокировки вида `.Result`;
- solution собирается с `0 warnings, 0 errors`;
- regression tests для этих сценариев зелёные.

Эти условия считаются обязательной базой для входа в этап 4.

## 6. Целевое поведение

### 6.1 После login

После успешного login:
- shell загружается из локального persistent cache;
- runtime summary не зависит от `in-memory` состояния предыдущего запуска;
- клиент знает global sync state;
- клиент знает dataset-level states и `last successful refresh`;
- при временной недоступности сети shell остаётся работоспособным на последнем валидном cache.

### 6.2 При refresh/sync

При запуске refresh:
- пользователь видит, какой dataset обновляется;
- global sync state и dataset states обновляются детерминированно;
- ошибки одного dataset не должны уничтожать уже валидные данные других datasets;
- в случае частичного обновления клиент переходит в `partial`, а не в разрушенное состояние.

### 6.3 Для root

Root должен иметь отдельный административный контур:
- просмотр sync states и sync metadata;
- запуск manual refresh;
- просмотр bootstrap sync snapshot;
- управление local users;
- просмотр AI runtime summary;
- просмотр логов и diagnostics;
- экспорт диагностического пакета.

## 7. Функциональные требования

### FR-1. SQLite storage foundation

Клиент должен перейти на `SQLite` как основной слой постоянного локального хранения.

Требования:
- используется единая локальная БД в app data directory;
- создание БД и начальная подготовка схемы выполняются автоматически;
- версия схемы хранится и контролируется явно;
- обновление схемы выполняется через migrations;
- миграции должны быть идемпотентны и воспроизводимы.

### FR-2. Persistent repositories

Для этапа должен быть выделен repository layer поверх `SQLite`.

Минимально требуются репозитории для:
- directories
- sites
- balances
- operations/history
- local users
- AI sessions
- recommendations
- attachment metadata
- request drafts
- tool log
- sync metadata
- bootstrap sync snapshot

Не допускается:
- прямой SQL из ViewModel;
- запись в `SQLite` напрямую из typed clients;
- логика merge/replace данных на уровне Presentation.

### FR-3. Persistent bootstrap sync result

Результат bootstrap sync должен сохраняться в постоянное хранилище.

Минимально должны сохраняться:
- `server_time`
- `protocol_version`
- `device_context`
- root identity summary
- raw или normalized bootstrap payload
- timestamp последнего успешного bootstrap sync
- статус последнего bootstrap sync

### FR-4. Sync metadata

Должен появиться отдельный persistent слой sync metadata.

Минимально хранить:
- global sync state
- dataset key
- dataset state
- `last_attempt_at`
- `last_success_at`
- `last_error_at`
- `last_error_message`
- server cursor / watermark / `updated_after`
- server time of last successful sync

### FR-5. Sync states

Система должна поддерживать следующие состояния:
- `not_bootstrapped`
- `syncing`
- `ready`
- `partial`
- `error`

Требования к смыслу состояний:
- `not_bootstrapped` — клиент не готов к sync runtime;
- `syncing` — выполняется активное обновление;
- `ready` — все обязательные datasets в согласованном состоянии;
- `partial` — есть валидный cache, но часть datasets неактуальна или обновилась неуспешно;
- `error` — последнее sync-действие завершилось ошибкой без достижения готового состояния.

### FR-6. Dataset-level states

Каждый dataset должен иметь собственное состояние и собственный timestamp.

Минимально это означает:
- нельзя использовать один глобальный `last_sync_at` на всё приложение;
- directories, balances, operations/history и другие datasets должны обновляться независимо;
- UI должен иметь возможность показать stale/error status на уровне dataset.

### FR-7. Manual refresh

Клиент должен поддерживать manual refresh.

Минимально требуется:
- `Refresh All`
- refresh конкретного dataset
- защита от конфликтующих параллельных refresh
- формальный результат:
  - `Success`
  - `Partial`
  - `Failure`

### FR-8. Cache-first runtime

После login страницы shell должны читать данные из persistent cache first.

Это означает:
- shell не должен зависеть от успешного сетевого запроса при каждом запуске;
- last known data должны загружаться до сетевого refresh;
- UI должен различать `нет данных`, `данные есть, но stale`, `данные актуальны`.

### FR-9. Local users persistence

Local users должны жить в persistent repository как часть общей storage model.

Требования:
- хранить local profile metadata;
- хранить binding metadata;
- хранить `role cache`, `token status`, `last login`, `last auth context`;
- sync token и password hash продолжать хранить только в защищённом secret storage;
- migration from current JSON/settings representation должна быть безопасной и воспроизводимой.

### FR-10. Operations/history persistence

Клиент должен получить постоянное локальное хранение operations/history.

Требования:
- history может быть включаемым по конфигу;
- должен поддерживаться retention policy;
- локальная история не должна неограниченно расти без формального правила хранения;
- cache операций должен быть пригоден для UI и последующих этапов sync.

### FR-11. AI sessions persistence

AI sessions и связанный runtime-контекст должны переживать перезапуск приложения.

Минимально:
- session metadata
- сообщения
- attachment references
- timestamps активности
- draft state при наличии

### FR-12. Recommendations persistence

Recommendations должны храниться persistently как отдельный dataset/runtime cache.

Минимально:
- recommendation content
- status / source / timestamps
- связь с item / category / operation context при наличии

### FR-13. Attachment metadata persistence

Должно быть выделено persistent хранение metadata по вложениям.

Минимально хранить:
- logical id
- local path / storage key
- mime type
- size
- created / updated timestamps
- owner/session references

Примечание:
- сами бинарные файлы могут храниться вне `SQLite`, но metadata должны жить в persistent repository.

### FR-14. Request drafts persistence

Черновики запросов должны переживать перезапуск клиента.

Минимально:
- draft id
- scope / owner / page context
- text payload
- timestamps
- optional references на attachments / sessions

### FR-15. Tool log persistence

Tool log должен перестать быть `in-memory`.

Требования:
- каждая tool invocation записывается persistently;
- лог доступен для просмотра в UI после перезапуска;
- root может экспортировать log history;
- допускается retention/cleanup policy.

### FR-16. Root Settings: Sync

В root settings должен появиться раздел `Sync`.

Минимально показывать:
- global sync state
- список datasets
- state каждого dataset
- `last attempt`
- `last success`
- `last error`
- manual refresh actions
- bootstrap sync snapshot summary

### FR-17. Root Settings: AI

В root settings должен появиться раздел `AI`.

Минимально показывать:
- текущую AI config summary
- AI visibility/global enable
- сведения по AI sessions
- сведения по recommendations cache
- диагностические summary по AI runtime

### FR-18. Root Settings: Local Users

В root settings должен появиться полноценный раздел `Local Users`.

Минимально показывать:
- список local users
- active / inactive
- role cache
- token status
- last login
- last auth context refresh
- binding health summary

### FR-19. Root Settings: Logs & Diagnostics

В root settings должен появиться раздел `Logs & Diagnostics`.

Минимально:
- список log files
- summary последних ошибок
- bootstrap snapshot summary
- sync metadata summary
- export diagnostics action

### FR-20. Export logs / diagnostics

Root должен иметь возможность экспортировать диагностический пакет.

Минимальный состав export:
- application logs
- bootstrap sync snapshot
- sync metadata snapshot
- dataset states
- basic settings summary без раскрытия секретов

### FR-21. Error handling

Ошибки sync и persistence должны отображаться детерминированно.

Обязательные правила:
- ошибка refresh не должна стирать последний валидный cache;
- ошибка конкретного dataset не должна разрушать другие datasets;
- ошибка export должна быть отделена от ошибки sync;
- секреты не должны попадать в export в открытом виде.

## 8. Архитектурные требования

### 8.1 Layering

Реализация должна соответствовать layered architecture:
- `Presentation` — только отображение данных, states и команд;
- `Application` — orchestration refresh/sync, state transitions, use cases;
- `Infrastructure` — SQLite, migrations, repository implementations, export/log storage;
- `Integrations.Sync` — transport clients и payload mapping;
- `App bootstrap layer` — создание startup/runtime services, но не бизнес-логика sync.

### 8.2 Новые прикладные сервисы

Минимально требуется выделить:
- database initializer / migration runner
- sync state service
- dataset refresh orchestrator
- bootstrap snapshot persistence service
- diagnostics export service
- repository interfaces и repository implementations

### 8.3 Запрещённые решения

Не допускается:
- прямой SQL из ViewModel;
- хранение sync state только в памяти;
- вычисление root-only visibility на основе только UI-флагов без session context;
- смешивание `settings.json` и `SQLite` ролей без явных границ;
- запись секретов в `SQLite` в открытом виде.

## 9. Требования к хранению данных

### 9.1 SQLite

В `SQLite` должны храниться:
- directories
- sites
- balances
- operations/history
- local users metadata
- AI sessions
- recommendations
- attachment metadata
- request drafts
- tool log
- sync metadata
- bootstrap sync snapshot

### 9.2 Non-secret storage

В `settings.json` продолжают храниться:
- несекретные app settings
- config flags
- runtime-independent preferences

### 9.3 Secret storage

В `secrets.dat` продолжают храниться:
- user tokens
- device tokens
- local password hashes
- другие чувствительные ключи/секреты

### 9.4 Ограничения

Обязательно:
- не дублировать секреты в `SQLite` в открытом виде;
- не терять local users при migration;
- не ломать текущую модель settings/secrets separation;
- хранить timestamps в UTC;
- использовать транзакции там, где обновляется несколько таблиц одного dataset.

## 10. Сценарии

### SC-1. Login с уже существующим cache

1. Пользователь проходит login.
2. Shell открывается на основе локального persistent cache.
3. UI показывает текущий sync state.
4. При наличии сети пользователь может запустить refresh.

### SC-2. Login без сети, но с валидным cache

1. Пользователь проходит login.
2. Сеть недоступна.
3. Shell всё равно открывается на последнем валидном cache.
4. Sync state отображается как `partial` или `error`.

### SC-3. Manual refresh одного dataset

1. Root открывает `Sync`.
2. Запускает refresh конкретного dataset.
3. Dataset state меняется на `syncing`.
4. После успешного завершения обновляются dataset watermark и timestamps.
5. Global sync state пересчитывается.

### SC-4. Partial refresh failure

1. Root запускает `Refresh All`.
2. Часть datasets обновляется успешно.
3. Один из datasets завершает refresh с ошибкой.
4. Последний валидный cache сохраняется.
5. Global sync state становится `partial`.

### SC-5. Export diagnostics

1. Root открывает `Logs & Diagnostics`.
2. Запускает export.
3. Клиент формирует диагностический пакет.
4. В пакет входят logs и sync metadata summary без раскрытия секретов.

## 11. Нефункциональные требования

- Поведение должно быть воспроизводимым между перезапусками.
- Схема БД должна поддерживать контролируемую эволюцию через migrations.
- Любая ошибка persistence должна быть диагностируема.
- Ошибки sync не должны приводить к запуску shell в частично разрушенном состоянии.
- Логи и diagnostics должны быть пригодны для root troubleshooting.
- Операции refresh должны иметь ограниченное время ожидания и явные статусы завершения.

## 12. Критерии приёмки

| # | Критерий | Ожидаемый результат |
|---|---|---|
| 1 | Persistent cache | Ключевые runtime-данные живут в `SQLite`, а не только в памяти |
| 2 | Startup after login | Shell открывается на базе persistent cache |
| 3 | Restart persistence | После перезапуска client state сохраняется |
| 4 | Sync states | Есть global sync state и dataset-level states |
| 5 | Manual refresh | Доступны `Refresh All` и dataset refresh |
| 6 | Bootstrap snapshot | Результат bootstrap sync сохранён persistently |
| 7 | Tool log | Tool log доступен после перезапуска |
| 8 | AI sessions | AI sessions не теряются между запусками |
| 9 | Drafts | Request drafts переживают перезапуск |
| 10 | Root admin | Root видит `Sync`, `AI`, `Local Users`, `Logs & Diagnostics` |
| 11 | Diagnostics export | Root может экспортировать logs и diagnostics snapshot |
| 12 | Безопасность | Секреты не попадают в `SQLite` и export в открытом виде |
| 13 | Failure safety | Ошибка refresh не стирает последний валидный cache |
| 14 | Build quality | Solution собирается без warning/error |

## 13. Тестовый контур

Минимальный тестовый контур этапа:

- unit tests:
  - migration runner
  - sync state reducer
  - dataset state transitions
  - repository CRUD
  - bootstrap snapshot persistence
  - refresh orchestration success/partial/failure
  - diagnostics export manifest
- integration tests:
  - login -> shell from persistent cache
  - restart preserves cache-backed state
  - refresh updates dataset timestamps
  - refresh failure preserves previous cache
  - root-only diagnostics visibility
  - export logs produces package
- manual smoke:
  - bootstrap -> login -> shell
  - restart with cache
  - startup without network
  - refresh all
  - refresh single dataset
  - export diagnostics

## 14. Зависимости

Этап опирается на уже готовые части:
- bootstrap + root setup
- local users + login + role-aware shell
- settings/secrets storage
- typed SyncServer clients

Для полного закрытия этапа потребуются:
- стабильная `SQLite` schema strategy
- формальные dataset contracts для incremental/full refresh
- согласованная retention policy для history/tool log

## 15. Риски и допущения

- Если schema/migration strategy будет неформальной, этап быстро накопит технический долг.
- Если sync states останутся только UI-представлением без persistent storage, дальнейшие этапы будут нестабильны.
- Если bootstrap snapshot не будет сохранён как отдельная сущность, root diagnostics останутся неполными.
- Если history retention не будет определён на этом этапе, локальное хранилище рискует неконтролируемо расти.

## 16. Результат этапа

Этап считается завершённым, если:
- клиент имеет рабочий `SQLite` persistent cache;
- shell после login опирается на persistent runtime state;
- manual refresh и sync metadata формализованы;
- bootstrap sync result сохранён persistently;
- root получает полноценный admin-контур для sync, AI, local users и diagnostics;
- клиент стабильно переживает перезапуск и кратковременную недоступность сети без потери рабочего состояния.
