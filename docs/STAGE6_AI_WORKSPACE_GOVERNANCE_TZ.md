# ТЗ: Этап 6 — AI Workspace + Governance

**Статус:** Draft  
**Дата:** 2026-04-12  
**Этап:** 6 — AI Workspace + Governance

## 1. Цель этапа

Сделать AI в desktop-клиенте не просто чатом, а управляемым рабочим контуром, в котором:
- все AI-сценарии запускаются только явно;
- результаты анализа сохраняются и переживают перезапуск клиента;
- AI может читать, анализировать, строить problem list и request drafts;
- AI не выполняет mutate silently;
- любое потенциальное действие проходит через execution control и approval guard;
- full-run остаётся управляемым, ограниченным и отменяемым.

Итоговое требование этапа:

> AI в клиенте должен быть persistent, наблюдаемым, управляемым и безопасным: он может собирать контекст, формировать рекомендации и черновики запросов, но не может незаметно менять рабочие данные без явного пользовательского запуска и подтверждения.

## 2. Почему этап идёт после Directory

Этот порядок обязателен по смыслу продукта:
- первый по-настоящему полезный AI-кейс завязан на справочники;
- directory recommendations уже дают реальную базу для AI analysis;
- persistent cache Stage 4 и heavy directory module Stage 5 создают рабочий контекст, который AI может анализировать;
- без production-grade directory workspace AI остаётся декоративным, а не рабочим инструментом.

## 3. Контекст входа в этап

Перед началом Stage 6 должны быть в рабочем состоянии:
- bootstrap и login flow;
- role-aware shell;
- persistent cache foundation;
- directory workspace с server-backed mutate и persistent cache;
- persistent storage для runtime-данных;
- базовые AI provider integration и настройки AI;
- logging/diagnostics foundation.

Этап 6 не должен компенсировать незакрытые runtime-дефекты Stage 5. Если directory workspace нестабилен, AI поверх него только увеличит хаос.

## 4. Scope этапа

### 4.1 Входит в этап

- AI Chat persistent
- AI Attachments persistent
- Evidence
- AI Recommendations persistent
- Tool Log persistent
- AI Diagnostics
- Execution Control
- AI modes:
  - `General Analysis`
  - `Directory Analysis`
  - `Document Check`
  - `Operation Suggestion`
  - `Full Run`
- Request Draft flow
- Approval Guard
- execution budget
- `STOP / cancel`
- full-run controls
- скрытие AI UI при глобальном отключении AI

### 4.2 Не входит в этап

- silent auto-mutate бизнес-данных
- fully autonomous agent без контроля пользователя
- серверный оркестратор multi-agent execution
- background AI runs без видимого пользователю execution context
- массовая автоматическая отправка request drafts в серверные mutate endpoints
- обход role/approval модели через AI path

## 5. Ключевые принципы этапа

### 5.1 Explicit run only

AI работает только по явному запуску пользователя.  
Никакой auto-run на открытие страницы, refresh datasets, login или navigation.

### 5.2 Read/Analyze first

По умолчанию AI:
- читает данные;
- анализирует;
- объясняет;
- формирует problem list;
- собирает evidence;
- предлагает request drafts.

По умолчанию AI не:
- отправляет mutate-запросы;
- не подтверждает сам себя;
- не скрывает tool usage;
- не запускает full-run silently.

### 5.3 Persistent audit trail

Все значимые результаты должны сохраняться:
- chat history
- attachments metadata
- evidence records
- recommendations
- request drafts
- tool log
- execution sessions
- diagnostics snapshots

### 5.4 Governance over convenience

Если между удобством и управляемостью есть конфликт, приоритет у governance:
- execution budget обязателен;
- cancel обязателен;
- approval guard обязателен;
- full-run controls обязателен;
- скрытые mutate-path недопустимы.

## 6. Термины

- **AI Workspace** — отдельный рабочий модуль клиента, в котором сосредоточены AI chat, context, attachments, evidence, recommendations, request drafts и execution controls.
- **Execution Session** — отдельный запуск AI, имеющий идентификатор, режим, статус, бюджет, историю tool calls и итоговые артефакты.
- **AI Mode** — формализованный профиль поведения AI с ограниченным набором целей, источников данных и разрешённых действий.
- **Evidence** — сохранённые факты, выдержки, ссылки на записи, документы, строки таблиц или результаты tool calls, на которые AI опирает вывод.
- **Recommendation** — AI-вывод о проблеме, риске или предлагаемом действии без немедленного mutate.
- **Request Draft** — структурированный черновик пользовательского запроса или операции, подготовленный AI для последующего review и явного подтверждения человеком.
- **Approval Guard** — механизм, который не позволяет перевести AI recommendation или draft в mutate-действие без явного пользовательского approval.
- **Execution Budget** — лимиты на AI run: количество tool calls, время, объём входных данных, число итераций, токены или иной вычислительный бюджет.
- **Full Run** — управляемый составной запуск AI, который может пройти через несколько шагов анализа и собрать набор артефактов, но не должен делать silent mutate.

## 7. Целевое поведение

### 7.1 При глобально отключенном AI

- AI workspace не показывается в shell;
- AI entry points не отображаются в navigation;
- кнопки AI в других модулях скрыты или disabled;
- existing persistent AI data не удаляются автоматически;
- diagnostics явно показывают, что AI disabled globally.

### 7.2 При включенном AI

Пользователь видит единый AI workspace, в котором может:
- вести persistent chat;
- прикладывать файлы и ссылки на внутренние сущности;
- запускать analysis в одном из поддерживаемых режимов;
- смотреть evidence;
- смотреть recommendations;
- смотреть tool log;
- останавливать run;
- переводить часть результатов в request draft;
- подтверждать только то, что явно reviewed.

### 7.3 После перезапуска клиента

Сохраняются и доступны:
- список AI sessions;
- история сообщений;
- attachment metadata;
- evidence;
- recommendations;
- tool log;
- execution statuses;
- request drafts;
- diagnostics summary последнего выполнения.

### 7.4 Во время выполнения run

Пользователь должен видеть:
- текущий режим;
- статус выполнения;
- сколько бюджета уже потрачено;
- какие tools были вызваны;
- какие данные были прочитаны;
- какие результаты уже сформированы;
- кнопку `STOP / Cancel`;
- если run находится в guard-required состоянии, явный статус `approval required`.

## 8. Функциональные требования

### FR-1. AI workspace как отдельный persistent модуль

Клиент должен иметь отдельный AI workspace, доступный только при глобально включенном AI.

Минимальный состав вкладок или секций:
- Chat
- Attachments
- Evidence
- Recommendations
- Request Drafts
- Tool Log
- Diagnostics

Обязательные свойства workspace:
- persistent history;
- восстановление последней активной session;
- явный список прошлых sessions;
- понятный статус текущего execution.

### FR-2. Persistent AI chat

AI chat должен сохранять:
- session id;
- timestamps;
- mode;
- user messages;
- assistant messages;
- system/guard messages;
- execution status markers;
- links на evidence / recommendations / drafts.

Требования:
- chat переживает перезапуск клиента;
- сообщения можно повторно открыть и просмотреть;
- новая session создаётся явно;
- старую session можно продолжить без потери контекста;
- chat нельзя silently очистить при новом запуске.

### FR-3. Persistent attachments

AI attachments должны иметь persistent metadata:
- attachment id;
- тип источника:
  - local file
  - internal entity reference
  - text snippet
  - document
- имя / label;
- путь или безопасный locator;
- размер;
- hash или fingerprint;
- статус доступности;
- связь с AI session.

Требования:
- attachment metadata сохраняется;
- недоступный позже файл не ломает сессию, а помечается как unavailable;
- attachment usage отражается в evidence/tool log.

### FR-4. Evidence model

AI должен уметь сохранять evidence как отдельные persistent записи.

Каждое evidence должно содержать:
- evidence id;
- session id;
- source type;
- source reference;
- краткий заголовок;
- краткое содержание;
- reason / why used;
- связь с recommendation или request draft;
- timestamp.

Требования:
- recommendation без evidence допустима только если явно помечена как weak / low confidence;
- для high-confidence выводов evidence обязательно;
- evidence должно открываться из recommendation/detail view.

### FR-5. Persistent recommendations

AI recommendations должны жить не только в памяти.

Для каждой recommendation сохраняется:
- id;
- session id;
- mode;
- problem type;
- title;
- summary;
- reason;
- confidence;
- status;
- linked evidence ids;
- linked entity ids;
- suggested next step;
- created at / updated at.

Статусы минимум:
- `new`
- `reviewed`
- `accepted`
- `rejected`
- `drafted`
- `expired`

Требования:
- recommendation можно открыть после перезапуска;
- recommendation может быть переведена в request draft;
- recommendation сама по себе не запускает mutate.

### FR-6. Tool log persistent

Каждый AI run должен писать persistent tool log.

Минимум фиксируется:
- session id;
- step number;
- tool name;
- tool intent;
- input summary;
- result summary;
- start/end time;
- status;
- error text при ошибке.

Требования:
- tool log виден пользователю;
- tool log можно фильтровать по session;
- tool log используется в diagnostics;
- hidden tool execution недопустим.

### FR-7. AI diagnostics

AI diagnostics должны показывать:
- AI globally enabled/disabled;
- выбранный provider/model;
- limits / budgets;
- последнее время успешного run;
- последнее время ошибки;
- количество cancelled runs;
- число guard-blocked attempts;
- ошибки загрузки attachments;
- ошибки tool execution;
- текущий health/availability state AI subsystem.

Требования:
- diagnostics доступны без запуска full-run;
- root или другой разрешённый role видит расширенную диагностику;
- пользователю доступны понятные сообщения, а не только raw exceptions.

### FR-8. Execution control

Каждый AI run должен быть явной execution session с управлением жизненным циклом.

Минимальные статусы:
- `idle`
- `queued`
- `running`
- `completed`
- `failed`
- `cancelled`
- `stopped_by_user`
- `approval_required`
- `budget_exhausted`

Обязательные controls:
- `Run`
- `Stop`
- `Cancel`
- `Retry`
- `Open tool log`
- `Open evidence`
- `Create request draft`

### FR-9. AI modes

Должны быть реализованы режимы с разным назначением и guardrails.

#### FR-9.1 General Analysis

Назначение:
- общий анализ вопроса пользователя;
- обзор данных;
- объяснение;
- построение problem list.

Разрешено:
- читать chat context;
- читать attachments;
- строить recommendations и evidence.

Не разрешено:
- запускать mutate;
- создавать request draft без явной команды пользователя.

#### FR-9.2 Directory Analysis

Назначение:
- анализ справочников;
- работа с directory recommendations;
- построение problem list по items/categories/units/tree.

Разрешено:
- читать directory cache;
- читать existing directory recommendations;
- формировать новые recommendations;
- собирать batch-ориентированные request drafts.

Не разрешено:
- silently применять batch;
- отправлять CRUD-mutate без approval path.

#### FR-9.3 Document Check

Назначение:
- проверка вложенного документа;
- извлечение замечаний;
- построение списка несоответствий и evidence.

Разрешено:
- читать attachment/document;
- строить structured findings;
- формировать request draft на исправление или уточнение.

#### FR-9.4 Operation Suggestion

Назначение:
- подготовка черновика операции или запроса на операцию;
- объяснение предлагаемых действий.

Разрешено:
- читать balances / reports / operation context;
- формировать request drafts;
- собирать evidence.

Не разрешено:
- submit operation silently;
- bypass role restrictions.

#### FR-9.5 Full Run

Назначение:
- управляемый составной run, который может пройти через несколько шагов анализа и собрать полный пакет артефактов.

Разрешено:
- multi-step analysis;
- generation of problem list;
- generation of recommendations;
- generation of request drafts;
- expanded tool log;
- explicit budget usage.

Не разрешено:
- silent mutate;
- auto-approval;
- скрытый переход из analysis в apply.

### FR-10. Request draft flow

AI должен уметь переводить результат анализа в request draft.

Request draft должен содержать:
- draft id;
- source session id;
- source mode;
- title;
- summary;
- target domain;
- proposed payload или structured intent;
- assumptions;
- risks;
- linked evidence ids;
- linked recommendation ids;
- status.

Статусы минимум:
- `new`
- `ready_for_review`
- `approved`
- `rejected`
- `applied`
- `cancelled`

Требования:
- draft создаётся явно;
- draft можно редактировать человеком;
- apply-path для draft должен быть отдельным и всегда требовать review;
- draft не должен незаметно превращаться в выполненный mutate.

### FR-11. Approval guard

Approval guard обязателен для любого перехода от AI analysis к потенциальному mutate.

Guard должен:
- явно маркировать результат как требующий подтверждения;
- показывать:
  - что будет сделано
  - почему
  - на основе каких evidence
  - какой риск
- блокировать применение без явного user action;
- писать событие в tool log / diagnostics.

Approval guard должен срабатывать минимум для:
- apply request draft;
- запусков, которые ведут к batch apply;
- operation submission;
- любых будущих AI-assisted mutate flows.

### FR-12. Execution budget

Каждый run должен иметь budget limits.

Минимум лимитируется:
- число шагов;
- число tool calls;
- время выполнения;
- объём входных артефактов;
- объём AI context;
- при наличии провайдера — token budget.

Требования:
- budget виден пользователю;
- budget configurable в settings;
- при исчерпании budget run не продолжает silently;
- статус `budget_exhausted` логируется и отображается.

### FR-13. STOP / cancel

Пользователь должен иметь возможность:
- остановить текущий run;
- отменить очередь или pending execution;
- видеть, был ли run остановлен корректно или принудительно.

Требования:
- `STOP` должен быть доступен во время `running`;
- отмена должна менять статус session;
- partial artifacts сохраняются, если они уже созданы;
- лог должен показывать, где выполнение было остановлено.

### FR-14. Full-run controls

Для `Full Run` требуются отдельные controls:
- выбор scope run;
- выбор режима глубины;
- budget preview;
- estimated impact summary;
- явный confirm before start;
- cancel during execution;
- post-run summary.

Требования:
- full-run не стартует по Enter в chat input;
- full-run визуально отличается от обычного chat question;
- full-run всегда пишет расширенный diagnostics trail.

### FR-15. AI hidden when globally disabled

Если AI globally disabled:
- AI workspace отсутствует в navigation;
- AI buttons в directory и других workspace не отображаются или disabled;
- deep links на AI workspace не должны работать;
- существующие AI persistent records не разрушаются;
- diagnostics фиксируют причину скрытия.

## 9. Persistence model

Для Stage 6 должны быть введены persistent сущности минимум следующего уровня:

- `AiSession`
- `AiMessage`
- `AiAttachment`
- `AiEvidence`
- `AiRecommendation`
- `AiRequestDraft`
- `AiToolLogEntry`
- `AiExecutionSession`
- `AiExecutionBudgetSnapshot`
- `AiDiagnosticsSnapshot`

Для каждой сущности обязательны:
- стабильный id;
- timestamps;
- связка с session/run;
- версия схемы или миграционная совместимость;
- безопасное восстановление после перезапуска.

## 10. Роли и безопасность

### 10.1 Общие правила

- AI не может расширять права пользователя.
- AI работает внутри уже существующей role model клиента.
- AI не должен видеть или использовать то, что недоступно текущему пользователю обычным путём.

### 10.2 Минимальные ограничения

- read-only роли могут запускать analysis modes, если это не нарушает policy;
- approve/apply path недоступен ролям без соответствующих прав;
- full-run с draft/apply intent должен учитывать role restrictions;
- AI identity не должна становиться обходным admin-путём.

### 10.3 Safety rules

- mutate without explicit approval запрещён;
- скрытые tool calls запрещены;
- скрытые attachments запрещены;
- скрытый escalation path запрещён;
- AI должен явно помечать assumptions и unknowns.

## 11. UX-требования

AI workspace должен быть рабочим инструментом, а не декоративным чатом.

Обязательные UX-свойства:
- persistent sessions list;
- видимый current mode;
- понятный run status;
- отдельный panel для evidence;
- отдельный panel для recommendations;
- отдельный panel для request drafts;
- заметный `STOP`;
- заметный `Approval required`;
- ясное разделение между:
  - analysis output
  - recommendation
  - request draft
  - actual apply

Недопустимо:
- смешивать AI narrative и executable intent в одном непрозрачном blob;
- скрывать пользователю, какие tools были использованы;
- автоматически очищать историю без явной команды.

## 12. Нефункциональные требования

### NFR-1. Надёжность

- клиент не теряет AI session при перезапуске;
- отменённый run не повреждает store;
- невалидный attachment не ломает весь workspace;
- partial failure одного артефакта не должен ронять весь AI module.

### NFR-2. Наблюдаемость

- каждый run имеет persistent trace;
- пользователь и разработчик могут понять, что произошло;
- diagnostics достаточны для разборов сбоев.

### NFR-3. Производительность

- открытие AI workspace должно использовать persistent cache, а не пересобирать всё из памяти;
- loading history должен быть инкрементальным или ограниченным;
- heavy full-run не должен блокировать UI thread.

### NFR-4. Безопасность данных

- локальные attachments и AI artifacts должны храниться предсказуемо;
- чувствительные данные не должны логироваться сверх необходимого;
- diagnostics export должен уметь исключать чувствительное содержимое.

## 13. Зависимости Stage 6

Этап 6 зависит от:
- закрытого remediation Stage 5;
- рабочего persistent store;
- настроенного AI provider/config;
- role-aware authorization rules;
- инструментов логирования и diagnostics;
- чётких правил хранения attachment metadata.

## 14. Риски этапа

Основные риски:
- AI превратится в скрытый mutate-channel;
- full-run станет неуправляемым по бюджету;
- chat останется декоративным и не будет связан с evidence/recommendations;
- persistent AI data будут несогласованными между session, draft и tool log;
- UI смешает analysis и approval path, что приведёт к ошибкам пользователя.

Для снижения рисков этап обязан с самого начала проектироваться вокруг execution control и approval guard, а не добавлять их постфактум.

## 15. Критерии приёмки

Stage 6 считается принятым только если одновременно выполнено всё ниже:

1. AI workspace существует как отдельный persistent модуль.
2. AI workspace скрыт при глобальном отключении AI.
3. Chat history сохраняется и переживает перезапуск.
4. Attachments metadata сохраняется и отображается повторно.
5. Evidence сохраняется и открывается из recommendations.
6. Recommendations persistent и имеют статусы.
7. Tool log persistent и доступен пользователю.
8. Diagnostics показывают состояние AI subsystem и execution history.
9. Поддерживаются режимы:
   - General Analysis
   - Directory Analysis
   - Document Check
   - Operation Suggestion
   - Full Run
10. Request draft flow существует как отдельный, явный и review-driven путь.
11. Approval guard блокирует любой mutate-like переход без явного подтверждения.
12. Есть execution budget и visible budget exhaustion behavior.
13. Есть `STOP / Cancel` для активного run.
14. Full-run имеет отдельные controls и не стартует скрыто.
15. AI не делает silent mutate.

## 16. Минимальный приёмочный сценарий

Перед закрытием Stage 6 нужно подтвердить хотя бы следующий сквозной сценарий:

1. Пользователь открывает AI workspace.
2. Создаёт новую AI session.
3. Выбирает `Directory Analysis`.
4. Прикладывает внутренние directory references и/или attachment.
5. Запускает analysis явно через `Run`.
6. Видит tool log, evidence и recommendations.
7. Переводит одну recommendation в request draft.
8. Видит, что draft требует review и approval.
9. Останавливает один дополнительный run через `STOP`.
10. Перезапускает клиент.
11. Повторно открывает ту же session и видит:
    - chat
    - attachments
    - evidence
    - recommendations
    - request draft
    - tool log
12. При globally disabled AI workspace скрывается из UI.

## 17. Результат этапа

После Stage 6 AI в клиенте перестаёт быть просто чатом и становится управляемым рабочим контуром:
- persistent;
- наблюдаемым;
- ограниченным по бюджету;
- явно запускаемым;
- безопасным по approval-модели;
- полезным для directory, document и operation-adjacent сценариев;
- пригодным для дальнейшего развития без silent-mutate anti-pattern.
