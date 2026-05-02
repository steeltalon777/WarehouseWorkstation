namespace WarehouseAIWorkstation.Presentation.Resources;

/// <summary>
/// Централизованный ресурсный слой для всех пользовательских строк UI.
/// Все строки, отображаемые в интерфейсе, должны храниться здесь.
/// </summary>
public static class UiStrings
{
    // ==================== NAVIGATION ====================

    public const string Nav_Dashboard = "Главная";
    public const string Nav_Chat = "AI Чат";
    public const string Nav_DirectoryWorkspace = "Справочники";
    public const string Nav_Attachments = "Вложения";
    public const string Nav_Evidence = "Анализ";
    public const string Nav_Recommendations = "Рекомендации";
    public const string Nav_ToolLog = "Журнал tools";
    public const string Nav_Diagnostics = "Диагностика";
    public const string Nav_Settings = "Настройки";
    public const string Nav_Balances = "Остатки";
    public const string Nav_Operations = "Операции";
    public const string Nav_DocumentsPrint = "Документы";
    public const string Shell_Navigation = "Навигация";
    public const string Shell_GlobalNotifications = "Глобальные уведомления";

    // ==================== DASHBOARD ====================

    public const string Dashboard_Connections = "Подключения";
    public const string Dashboard_LastActivity = "Последняя активность";
    public const string Dashboard_AiSummaries = "Краткие AI-сводки";
    public const string Dashboard_QuickActions = "Быстрые действия";
    public const string Dashboard_OpenChat = "Открыть чат";
    public const string Dashboard_UploadFile = "Загрузить файл";
    public const string Dashboard_OpenSettings = "Открыть настройки";
    public const string Dashboard_CheckConnections = "Проверить подключения";

    // ==================== CHAT ====================

    public const string Chat_Title = "AI Чат";
    public const string Chat_Sessions = "Сессии";
    public const string Chat_Messages = "Сообщения";
    public const string Chat_ContextAndAttachments = "Контекст и вложения";
    public const string Chat_Provider = "Провайдер";
    public const string Chat_Model = "Модель";
    public const string Chat_Vision = "Vision";
    public const string Chat_Tools = "Tools";
    public const string Chat_ChatMode = "Режим чата";
    public const string Chat_ResponseStyle = "Стиль ответа";
    public const string Chat_TimeContext = "Временной контекст";
    public const string Chat_ContextUsage = "Использование контекста";
    public const string Chat_ApplyMode = "Применить режим";
    public const string Chat_ApplyResponseStyle = "Применить стиль ответа";
    public const string Chat_NewSession = "Новая сессия";
    public const string Chat_RefreshTime = "Обновить время";
    public const string Chat_RecalculateContext = "Пересчитать контекст";
    public const string Chat_Open = "Открыть";
    public const string Chat_RequestHint = "Будет использован сохранённый провайдер и модель для следующего запроса.";
    public const string Chat_SendToModel = "Отправить модели";
    public const string Chat_SessionAttachments = "Вложения сессии";
    public const string Chat_ActiveResponseStyle = "Активный стиль ответа: {0}";

    // ==================== DIRECTORY WORKSPACE ====================

    public const string Directory_Title = "Справочники";
    public const string Directory_Subtitle = "Ручное управление, batch-операции, просмотр дерева и AI-рекомендации по очистке справочников";
    public const string Directory_Tab_Items = "Номенклатура";
    public const string Directory_Tab_Categories = "Категории";
    public const string Directory_Tab_Units = "Единицы";
    public const string Directory_Tab_Tree = "Дерево";
    public const string Directory_Tab_Batch = "Batch";
    public const string Directory_Tab_Recommendations = "AI Рекомендации";
    public const string Directory_Refresh = "Обновить";
    public const string Directory_RefreshAll = "Обновить всё";
    public const string Directory_SyncToBatch = "В batch";
    public const string Directory_New = "Новая";
    public const string Directory_Save = "Сохранить";
    public const string Directory_Deactivate = "Деактивировать";
    public const string Directory_DeleteInactive = "Удалить inactive";
    public const string Directory_LoadCache = "Загрузить cache";
    public const string Directory_RunAnalysis = "Запустить анализ";
    public const string Directory_OnlyActive = "Только активные";
    public const string Directory_Col_Selected = "Выб";
    public const string Directory_Col_Name = "Наименование";
    public const string Directory_Col_Sku = "Артикул";
    public const string Directory_Col_Category = "Категория";
    public const string Directory_Col_Unit = "Ед. изм.";
    public const string Directory_Col_Description = "Описание";
    public const string Directory_Col_AiFlags = "AI флаги";
    public const string Directory_Col_Active = "Активна";
    public const string Directory_Col_Code = "Код";
    public const string Directory_Col_Level = "Уровень";
    public const string Directory_Col_Detail = "Деталь";
    public const string Directory_Col_ChildCategories = "Подкат.";
    public const string Directory_ItemDetails = "Детали позиции";
    public const string Directory_CategoryDetails = "Детали категории";
    public const string Directory_UnitDetails = "Детали единицы";
    public const string Directory_RefreshTree = "Обновить дерево";
    public const string Directory_Col_Node = "Узел";
    public const string Directory_Col_Type = "Тип";
    public const string Directory_Col_Items = "Позиций";
    public const string Directory_Batch_Selection = "Текущее выделение";
    public const string Directory_Batch_Preview = "Предпросмотр";
    public const string Directory_Batch_Warnings = "Предупреждения и валидация";
    public const string Directory_Batch_EntityType = "Тип сущности";
    public const string Directory_Batch_Action = "Операция";
    public const string Directory_Batch_FieldName = "Поле";
    public const string Directory_Batch_FieldValue = "Значение";
    public const string Directory_Batch_DraftRows = "Draft rows";
    public const string Directory_Col_Entity = "Сущность";
    public const string Directory_Col_Change = "Изменение";
    public const string Directory_Col_Warning = "Предупреждение";
    public const string Directory_Col_Issue = "Проблема";
    public const string Directory_Batch_PreviewBtn = "Предпросмотр";
    public const string Directory_Batch_Apply = "Применить";
    public const string Directory_Batch_Clear = "Очистить";
    public const string Directory_RecommendationDetails = "Детали рекомендации";
    public const string Directory_Accept = "Принять";
    public const string Directory_Reject = "Отклонить";
    public const string Directory_Col_Symbol = "Обозначение";
    public const string Directory_Col_Sort = "Сорт.";
    public const string Directory_Col_Parent = "Родитель";
    public const string Directory_Parent = "Родитель";
    public const string Directory_SkuPrefix = "Артикул: {0}";
    public const string Directory_CategoryPrefix = "Категория: {0}";
    public const string Directory_UnitPrefix = "Ед. изм.: {0}";
    public const string Directory_AiPrefix = "AI: {0}";
    public const string Directory_SymbolPrefix = "Обозначение: {0}";
    public const string Directory_SortPrefix = "Сорт.: {0}";

    // ==================== ATTACHMENTS ====================

    public const string Attachments_Title = "Вложения";
    public const string Attachments_AddFile = "Добавить файл";
    public const string Attachments_Remove = "Удалить";
    public const string Attachments_Classify = "Классифицировать";
    public const string Attachments_GenerateSummary = "Создать сводку";
    public const string Attachments_RefreshSummary = "Обновить сводку";
    public const string Attachments_List = "Вложения текущей сессии";
    public const string Attachments_Card = "Карточка вложения";
    public const string Attachments_Col_FileName = "Имя файла";
    public const string Attachments_Col_Type = "Тип";
    public const string Attachments_Col_Size = "Размер";
    public const string Attachments_Col_Route = "Маршрут";
    public const string Attachments_Col_Support = "Поддержка";
    public const string Attachments_Col_Status = "Статус";
    public const string Attachments_Col_Summary = "Сводка";
    public const string Attachments_Name = "Имя";
    public const string Attachments_Type = "Тип";
    public const string Attachments_Size = "Размер";
    public const string Attachments_Route = "Маршрут";
    public const string Attachments_Status = "Статус";
    public const string Attachments_Support = "Поддержка";
    public const string Attachments_Supported = "Поддерживается";
    public const string Attachments_Summary = "Краткая сводка";
    public const string Attachments_NameFmt = "Имя: {0}";
    public const string Attachments_TypeFmt = "Тип: {0}";
    public const string Attachments_SizeFmt = "Размер: {0}";
    public const string Attachments_RouteFmt = "Маршрут: {0}";
    public const string Attachments_StatusFmt = "Статус: {0}";
    public const string Attachments_SupportFmt = "Поддержка: {0}";
    public const string Attachments_SupportedFmt = "Поддерживается: {0}";
    public const string Attachments_SummaryFmt = "Краткая сводка: {0}";

    // ==================== EVIDENCE ====================

    public const string Evidence_Title = "Анализ";
    public const string Evidence_InspectedEntities = "Инспектированные сущности";
    public const string Evidence_UsedTools = "Использованные tools";
    public const string Evidence_EvidenceLines = "Линии доказательств";
    public const string Evidence_Items = "Позиции";
    public const string Evidence_Categories = "Категории";
    public const string Evidence_Units = "Единицы";
    public const string Evidence_ItemsFmt = "Позиции: {0}";
    public const string Evidence_CategoriesFmt = "Категории: {0}";
    public const string Evidence_UnitsFmt = "Единицы: {0}";

    // ==================== RECOMMENDATIONS ====================

    public const string Recommendations_Title = "Итог аудита";
    public const string Recommendations_Findings = "Находки";
    public const string Recommendations_Actions = "Рекомендуемые действия";
    public const string Recommendations_Severity = "Серьёзность";
    public const string Recommendations_Confidence = "Уверенность";
    public const string Recommendations_Type = "Тип";
    public const string Recommendations_Description = "Описание";
    public const string Recommendations_Evidence = "Доказательства";
    public const string Recommendations_Recommendations = "Рекомендации";
    public const string Recommendations_SeverityFmt = "Серьёзность: {0}";
    public const string Recommendations_ConfidenceFmt = "Уверенность: {0}";
    public const string Recommendations_TypeFmt = "Тип: {0}";

    // ==================== TOOL LOG ====================

    public const string ToolLog_Title = "Журнал tools";
    public const string ToolLog_Refresh = "Обновить";
    public const string ToolLog_AvailableTools = "Доступные read-only tools";
    public const string ToolLog_History = "История вызовов tools";
    public const string ToolLog_Details = "Детали записи";
    public const string ToolLog_Col_Timestamp = "Время";
    public const string ToolLog_Col_Session = "Сессия";
    public const string ToolLog_Col_Tool = "Tool";
    public const string ToolLog_Col_Source = "Источник";
    public const string ToolLog_Col_Endpoint = "Конечная точка";
    public const string ToolLog_Col_Status = "Статус";
    public const string ToolLog_Col_Duration = "Длительность";
    public const string ToolLog_Col_Summary = "Краткий результат";
    public const string ToolLog_ToolFmt = "Tool: {0}";
    public const string ToolLog_EndpointFmt = "Конечная точка: {0}";
    public const string ToolLog_StatusFmt = "Статус: {0}";
    public const string ToolLog_LatencyFmt = "Задержка мс: {0}";
    public const string ToolLog_SummaryFmt = "Краткий результат: {0}";
    public const string ToolLog_ReadOnlyFmt = "Read-only: {0}";

    // ==================== DIAGNOSTICS ====================

    public const string Diagnostics_Title = "Диагностика";
    public const string Diagnostics_CheckSync = "Проверить SyncServer";
    public const string Diagnostics_CheckAi = "Проверить AI Provider";
    public const string Diagnostics_CheckIdentity = "Проверить AI Identity";
    public const string Diagnostics_CheckAll = "Проверить всё";
    public const string Diagnostics_SyncHealth = "SyncServer health";
    public const string Diagnostics_SyncReady = "SyncServer ready";
    public const string Diagnostics_AiProvider = "AI Provider";
    public const string Diagnostics_AiIdentity = "AI Identity";
    public const string Diagnostics_Available = "Доступен";
    public const string Diagnostics_StatusCode = "Код ответа";
    public const string Diagnostics_Latency = "Задержка";
    public const string Diagnostics_Message = "Сообщение";
    public const string Diagnostics_Authorized = "Авторизован";
    public const string Diagnostics_Username = "Имя пользователя";
    public const string Diagnostics_Role = "Роль";
    public const string Diagnostics_IsRoot = "Root";
    public const string Diagnostics_AllowedTools = "Разрешённые tools";
    public const string Diagnostics_StateFmt = "Состояние: {0}";
    public const string Diagnostics_AvailableFmt = "Доступен: {0}";
    public const string Diagnostics_StatusCodeFmt = "Код ответа: {0}";
    public const string Diagnostics_LatencyFmt = "Задержка: {0} мс";
    public const string Diagnostics_MessageFmt = "Сообщение: {0}";
    public const string Diagnostics_AuthorizedFmt = "Авторизован: {0}";
    public const string Diagnostics_UsernameFmt = "Имя пользователя: {0}";
    public const string Diagnostics_RoleFmt = "Роль: {0}";
    public const string Diagnostics_IsRootFmt = "Root: {0}";
    public const string Diagnostics_AllowedToolsFmt = "Разрешённые tools: {0}";

    // ==================== SETTINGS ====================

    public const string Settings_Title = "Настройки";
    public const string Settings_Save = "Сохранить";
    public const string Settings_Reload = "Перезагрузить";
    public const string Settings_Reset = "Сбросить по умолчанию";
    public const string Settings_Section_Sync = "A. SyncServer";
    public const string Settings_Section_Human = "B. Сессия пользователя";
    public const string Settings_Section_AiProvider = "C. AI провайдер";
    public const string Settings_Section_AiIdentity = "D. Идентификация AI sync";
    public const string Settings_Section_AiBehavior = "E. Поведение AI";
    public const string Settings_Section_Context = "F. Контекст и время";
    public const string Settings_Section_Routing = "G. Маршрутизация";
    public const string Settings_Section_RootSetup = "H. Root Setup";
    public const string Settings_BaseUrl = "Базовый URL";
    public const string Settings_RequestTimeout = "Таймаут запроса, сек.";
    public const string Settings_HumanUserToken = "Токен пользователя";
    public const string Settings_SecretSaved = "Секрет сохранён";
    public const string Settings_ProviderType = "Тип провайдера";
    public const string Settings_ApiKey = "API-ключ";
    public const string Settings_Model = "Модель";
    public const string Settings_Temperature = "Температура / Макс. токенов";
    public const string Settings_LoadingModels = "Загрузка списка...";
    public const string Settings_LoadModels = "Обновить список моделей";
    public const string Settings_TokenLimitHint = "Фактический лимит токенов дополнительно сужается выбранным стилем ответа и правилами провайдера.";
    public const string Settings_AiSyncUserToken = "Токен AI sync пользователя";
    public const string Settings_AiDeviceToken = "Токен AI device";
    public const string Settings_MaxToolCalls = "Макс. вызовов tools на запрос";
    public const string Settings_MaxPages = "Макс. страниц для чтения";
    public const string Settings_EnableAttachments = "Включить вложения";
    public const string Settings_EnableImageAnalysis = "Включить анализ изображений";
    public const string Settings_EnableOperationSuggestions = "Включить подсказки по операциям";
    public const string Settings_EnableDraftSuggestions = "Включить предложения черновиков";
    public const string Settings_ContextWindow = "Окно контекста по умолчанию";
    public const string Settings_ContextWarning = "Порог предупреждения, %";
    public const string Settings_ContextCritical = "Порог критический, %";
    public const string Settings_TimeZone = "Часовой пояс";
    public const string Settings_TimestampFormat = "Формат времени";
    public const string Settings_EnableTimeContext = "Включить инъекцию временного контекста";
    public const string Settings_PdfMode = "Режим обработки PDF";
    public const string Settings_EnableVision = "Включить маршрутизацию vision";
    public const string Settings_StateFmt = "Состояние: {0}";
    public const string Settings_SecretSavedFmt = "Секрет сохранён: {0}";
    public const string Settings_LoadModelsHint = "Нажмите «Обновить список моделей», когда будут указаны provider, Base URL и API-ключ.";
    public const string Settings_ModelsReceivedFmt = "Получено моделей: {0}.";
    public const string Settings_SyncManagedByRootSetup = "SyncServer URL управляется через Root Setup и не меняется из общих настроек.";
    public const string Settings_BootstrapState = "Состояние Bootstrap";
    public const string Settings_BootstrapCompletedAt = "Последний успешный Bootstrap";
    public const string Settings_BootstrapRootIdentity = "Последняя root identity";
    public const string Settings_RunRootSetup = "Запустить Root Setup повторно";
    public const string Settings_RootSetupHint = "Повторный Bootstrap доступен только из этого раздела и требует подтверждения.";
    public const string Settings_BootstrapNotCompleted = "Bootstrap не завершён";
    public const string Settings_BootstrapCompleted = "Bootstrap завершён";
    public const string Settings_RootSetupCompleted = "Root Setup завершён";
    public const string Settings_RootSetupCancelled = "Root Setup отменён";
    public const string Settings_RootSetupFailed = "Не удалось запустить Root Setup.";
    public const string Settings_RootEligibilityUnknown = "Статус root-доступа не определён.";
    public const string Settings_RootEligibilityAllowed = "Root-доступ подтверждён.";
    public const string Settings_RootEligibilityDenied = "Root-доступ не подтверждён. Повторный bootstrap недоступен.";
    public const string Settings_RootEligibilityError = "Ошибка при проверке root-доступа.";

    // ==================== BOOTSTRAP ====================

    public const string Bootstrap_Title_FirstRun = "Bootstrap";
    public const string Bootstrap_Title_ReBootstrap = "Root Setup";
    public const string Bootstrap_Subtitle_FirstRun = "Shell остаётся заблокированным, пока не завершён обязательный первичный bootstrap.";
    public const string Bootstrap_Subtitle_ReBootstrap = "Новая bootstrap-конфигурация станет активной только после полного успешного завершения Root Setup.";
    public const string Bootstrap_SyncServerUrl = "SyncServer URL";
    public const string Bootstrap_RootUserToken = "Root User Token";
    public const string Bootstrap_DeviceToken = "Device Token";
    public const string Bootstrap_Validate = "Проверить";
    public const string Bootstrap_Run = "Запустить Bootstrap";
    public const string Bootstrap_RunReBootstrap = "Применить Root Setup";
    public const string Bootstrap_Cancel = "Отмена";
    public const string Bootstrap_State = "Текущее состояние";
    public const string Bootstrap_Results = "Статусы шагов";
    public const string Bootstrap_Ready = "Проверки завершены. Можно запускать bootstrap.";
    public const string Bootstrap_Success = "Bootstrap завершён успешно.";
    public const string Bootstrap_Pending = "Ожидание";
    public const string Bootstrap_Step_LocalValidation = "Локальная валидация";
    public const string Bootstrap_Step_ServerHealth = "Проверка /health";
    public const string Bootstrap_Step_ServerReady = "Проверка /ready";
    public const string Bootstrap_Step_RootToken = "Проверка Root User Token";
    public const string Bootstrap_Step_DeviceToken = "Проверка Device Token";
    public const string Bootstrap_Step_SavePreparedConfig = "Сохранение bootstrap config";
    public const string Bootstrap_Step_BootstrapSync = "Bootstrap sync";
    public const string Bootstrap_Step_CompleteState = "Фиксация Completed";
    public const string Bootstrap_State_Editing = "Редактирование";
    public const string Bootstrap_State_Validating = "Валидация";
    public const string Bootstrap_State_CheckingServer = "Проверка доступности сервера";
    public const string Bootstrap_State_CheckingRootToken = "Проверка Root User Token";
    public const string Bootstrap_State_CheckingDeviceToken = "Проверка Device Token";
    public const string Bootstrap_State_Saving = "Сохранение";
    public const string Bootstrap_State_Syncing = "Bootstrap sync";
    public const string Bootstrap_State_Completed = "Завершено";
    public const string Bootstrap_State_Failed = "Ошибка";
    public const string Bootstrap_ReBootstrapConfirmTitle = "Подтверждение Root Setup";
    public const string Bootstrap_ReBootstrapConfirmMessage = "Будет запущен повторный Bootstrap клиента. Активная конфигурация останется прежней, пока новый Root Setup не завершится успешно.";

    // ==================== LOGIN ====================

    public const string Login_Title = "Вход в систему";
    public const string Login_Username = "Логин";
    public const string Login_Password = "Пароль";
    public const string Login_Login = "Войти";
    public const string Login_Bootstrap = "Bootstrap";
    public const string Login_Cancel = "Отмена";
    public const string Login_Error_EmptyFields = "Введите логин и пароль";
    public const string Login_NoUsers = "Нет доступных пользователей. Обратитесь к администратору.";
    public const string Login_LastLoginFmt = "Последний вход: {0}";
    public const string Login_NeverLoggedIn = "Никогда не входил";

    // ==================== STATUS BAR ====================

    public const string StatusBar_Unknown = "неизвестно";
    public const string StatusBar_Online = "онлайн";
    public const string StatusBar_Error = "ошибка";
    public const string StatusBar_Waiting = "ожидание";
    public const string StatusBar_Ok = "ok";
    public const string StatusBar_Warning = "warning";
    public const string StatusBar_SyncFmt = "Sync: {0}";
    public const string StatusBar_AiFmt = "AI: {0}";
    public const string StatusBar_ModelFmt = "Модель: {0}";
    public const string StatusBar_ProviderFmt = "Провайдер: {0}";
    public const string StatusBar_ModeFmt = "Режим: {0}";
    public const string StatusBar_ToolsFmt = "Identity: {0}";
    public const string StatusBar_FooterReady = "Готово";
    public const string StatusBar_ProfileFmt = "Профиль: {0}";
    public const string StatusBar_ContextFmt = "Контекст: {0}";
    public const string StatusBar_TimeFmt = "Время: {0}";
    public const string StatusBar_DiagnosticsUpdatedFmt = "Диагностика обновлена: {0}";
    public const string StatusBar_ModeAnalysis = "анализ";
    public const string StatusBar_ModeAnalysisWithHints = "анализ + подсказки";

    // ==================== CHAT STATES ====================

    public const string ChatState_Idle = "Ожидание";
    public const string ChatState_PreparingContext = "Подготовка контекста";
    public const string ChatState_Sending = "Отправка";
    public const string ChatState_WaitingForResponse = "Ожидание ответа";
    public const string ChatState_ResponseReady = "Ответ готов";
    public const string ChatState_Error = "Ошибка";

    // ==================== CHAT MODES ====================

    public const string ChatMode_GeneralAnalysis = "Общий анализ";
    public const string ChatMode_DirectoryAudit = "Аудит справочника";

    // ==================== RESPONSE STYLES ====================

    public const string ResponseStyle_DetailedAnalysis = "Подробный анализ";
    public const string ResponseStyle_Standard = "Стандартный";

    // ==================== MESSAGE ROLES ====================

    public const string Role_System = "Система";
    public const string Role_User = "Пользователь";
    public const string Role_Assistant = "Ассистент";
    public const string Role_Tool = "Tool";
    public const string Role_Status = "Статус";

    // ==================== ATTACHMENT STATUSES ====================

    public const string AttachmentStatus_Pending = "В очереди";
    public const string AttachmentStatus_Classified = "Классифицировано";
    public const string AttachmentStatus_Ready = "Готово к обработке";
    public const string AttachmentStatus_Unsupported = "Не поддерживается";
    public const string AttachmentStatus_Failed = "Ошибка обработки";

    // ==================== ATTACHMENT SUPPORT BADGES ====================

    public const string AttachmentSupport_Text = "Текстовый маршрут";
    public const string AttachmentSupport_Vision = "Vision маршрут";
    public const string AttachmentSupport_Partial = "Частично поддерживается";
    public const string AttachmentSupport_NotSupported = "Пока не поддерживается";

    // ==================== ATTACHMENT INTAKE MODES ====================

    public const string IntakeMode_Unknown = "Не определён";
    public const string IntakeMode_DirectText = "Прямой текст";
    public const string IntakeMode_Spreadsheet = "Табличный маршрут";
    public const string IntakeMode_PdfText = "PDF через текст";
    public const string IntakeMode_PdfVision = "PDF через vision";
    public const string IntakeMode_ImageVision = "Изображение через vision";
    public const string IntakeMode_BinaryUnsupported = "Не поддерживается";

    // ==================== YES/NO ====================

    public const string Yes = "Да";
    public const string No = "Нет";
    public const string Dash = "-";

    // ==================== NOTIFICATIONS ====================

    public const string Notification_DiagnosticsUpdated = "Диагностика обновлена";
    public const string Notification_HighPriorityRecommendations = "Найдены рекомендации с приоритетом warning";
    public const string Notification_SettingsSaved = "Настройки сохранены";
    public const string Notification_SettingsReset = "Настройки сброшены к значениям по умолчанию";
    public const string Notification_ModelsUpdatedFmt = "Список моделей AI обновлен: {0}";
    public const string Notification_TimeContextUpdated = "Контекст времени обновлён";
    public const string Notification_AiResponseReceived = "AI provider вернул ответ";
    public const string Notification_NewSessionCreated = "Создана новая AI-сессия";
    public const string Notification_DirectoryAuditCompleted = "Directory audit completed";
    public const string Notification_AttachmentAddedFmt = "Добавлено вложение: {0}";
    public const string Notification_AttachmentRemoved = "Вложение удалено";

    // ==================== SETTINGS FEEDBACK ====================

    public const string SettingsFeedback_ValidationFailed = "Ошибка валидации настроек";
    public const string SettingsFeedback_SaveError = "Ошибка сохранения настроек";
    public const string SettingsFeedback_Saved = "Настройки сохранены";
    public const string SettingsFeedback_Loaded = "Настройки загружены";
    public const string SettingsFeedback_Reset = "Настройки сброшены";
    public const string SettingsFeedback_CatalogNotLoaded = "Список моделей AI не загружен";
    public const string SettingsFeedback_CatalogUpdated = "Список моделей AI обновлен";
    public const string SettingsFeedback_CatalogError = "Ошибка загрузки списка моделей AI";
    public const string SettingsFeedback_PageError = "Ошибка страницы настроек";

    // ==================== SETTINGS ERRORS ====================

    public const string SettingsError_Validation = "Настройки не прошли валидацию.";
    public const string SettingsError_Save = "Не удалось сохранить настройки.";
    public const string SettingsError_Load = "Не удалось загрузить настройки.";
    public const string SettingsError_Secrets = "Не удалось загрузить секреты.";
    public const string SettingsError_Reset = "Не удалось сбросить настройки.";
    public const string SettingsError_Models = "Не удалось загрузить список моделей.";
    public const string SettingsError_ModelsLoadFmt = "Ошибка загрузки списка моделей: {0}";

    // ==================== DIAGNOSTICS FEEDBACK ====================

    public const string DiagnosticsFeedback_SyncCompleted = "Диагностика SyncServer завершена";
    public const string DiagnosticsFeedback_AiCompleted = "Диагностика AI Provider завершена";
    public const string DiagnosticsFeedback_IdentityCompleted = "Диагностика AI Identity завершена";
    public const string DiagnosticsFeedback_Failed = "Диагностика завершилась с ошибкой";
    public const string DiagnosticsFeedback_Exception = "Диагностика завершилась исключением";
    public const string DiagnosticsFeedback_Updated = "Диагностика обновлена";

    // ==================== DIAGNOSTICS ERRORS ====================

    public const string DiagnosticsError_Sync = "Проверка SyncServer завершилась с ошибкой.";
    public const string DiagnosticsError_SyncFallback = "Ошибка проверки SyncServer.";
    public const string DiagnosticsError_Ai = "Проверка AI provider завершилась с ошибкой.";
    public const string DiagnosticsError_AiFallback = "Ошибка проверки AI provider.";
    public const string DiagnosticsError_Identity = "Проверка AI identity завершилась с ошибкой.";
    public const string DiagnosticsError_IdentityFallback = "Ошибка проверки AI identity.";
    public const string DiagnosticsError_Full = "Полная диагностика завершилась с ошибкой.";
    public const string DiagnosticsError_FullFallback = "Ошибка полной диагностики.";
    public const string DiagnosticsError_Success = "Полная диагностика завершена.";
    public const string DiagnosticsError_Exception = "Диагностика завершилась исключением.";

    // ==================== CHAT FEEDBACK ====================

    public const string ChatFeedback_WorkspaceReady = "Workspace готов.";
    public const string ChatFeedback_Preparing = "Подготовка chat workspace.";
    public const string ChatFeedback_Loading = "Загрузка настроек и контекста.";
    public const string ChatFeedback_ReadyForOrchestration = "Workspace готов к orchestration.";
    public const string ChatFeedback_NewSessionPreparing = "Создание новой AI-сессии.";
    public const string ChatFeedback_NewSessionReady = "Новая сессия готова.";
    public const string ChatFeedback_ModeSwitching = "Переключение режима.";
    public const string ChatFeedback_ModeSwitched = "Режим обновлён.";
    public const string ChatFeedback_StyleSwitching = "Обновление стиля ответа.";
    public const string ChatFeedback_StyleSwitched = "Стиль ответа обновлён.";
    public const string ChatFeedback_TimeUpdating = "Обновление временного контекста.";
    public const string ChatFeedback_TimeUpdated = "Контекст времени обновлён.";
    public const string ChatFeedback_ContextRecalculating = "Пересчёт загрузки контекста.";
    public const string ChatFeedback_ContextRecalculated = "Контекст пересчитан.";
    public const string ChatFeedback_SessionLoading = "Загрузка сессии.";
    public const string ChatFeedback_SessionOpened = "Сессия открыта.";
    public const string ChatFeedback_ContextPreparing = "Подготовка контекста запроса.";
    public const string ChatFeedback_Sending = "Отправка запроса в AI provider.";
    public const string ChatFeedback_Waiting = "Ожидание ответа от AI provider.";
    public const string ChatFeedback_ResponseReceived = "Ответ модели получен.";
    public const string ChatFeedback_FooterError = "Ошибка запроса к AI provider";
    public const string ChatFeedback_FooterResponse = "Ответ модели получен";
    public const string ChatFeedback_PageError = "Ошибка страницы чата";
    public const string ChatFeedback_ModeSwitchedFmt = "Режим переключён: {0}";
    public const string ChatFeedback_StyleUpdatedFmt = "Response style updated: {0}";
    public const string ChatFeedback_TokensFmt = "{0} токенов";

    // ==================== CHAT ERRORS ====================

    public const string ChatError_NoSession = "Нет активной сессии.";
    public const string ChatError_EmptyMessage = "Сообщение пустое.";
    public const string ChatError_Config = "Ошибка конфигурации запроса.";
    public const string ChatError_ContextBuild = "Не удалось собрать контекст запроса.";
    public const string ChatError_ContextAssembly = "Сборка контекста завершилась ошибкой.";
    public const string ChatError_ModelRequest = "Запрос к модели завершился ошибкой.";
    public const string ChatError_NoResponse = "AI provider не вернул ответ.";
    public const string ChatError_Init = "Не удалось инициализировать chat workspace.";
    public const string ChatError_InitError = "Не удалось инициализировать chat workspace.";

    // ==================== DIRECTORY AUDIT (via chat) ====================

    public const string AuditError_Config = "Ошибка конфигурации аудита.";
    public const string AuditFeedback_Starting = "Запуск аудита справочника.";
    public const string AuditFeedback_InProgress = "Сбор evidence и подготовка аналитического ответа.";
    public const string AuditFeedback_Error = "Аудит справочника завершился ошибкой.";
    public const string AuditFeedback_Success = "Аудит справочника завершён.";
    public const string AuditFooter_Error = "Ошибка аудита справочника";
    public const string AuditFooter_Success = "Аудит справочника завершён";

    // ==================== ATTACHMENTS FEEDBACK ====================

    public const string AttachmentsFeedback_Updated = "Состояние вложений обновлено";
    public const string AttachmentsFeedback_PageError = "Ошибка страницы вложений";

    // ==================== EVIDENCE ====================

    public const string EvidenceFeedback_NotCollected = "Evidence ещё не собран.";
    public const string EvidenceFeedback_Unavailable = "Evidence недоступен.";

    // ==================== RECOMMENDATIONS ====================

    public const string RecommendationsFeedback_NotStarted = "Аудит ещё не запускался.";
    public const string RecommendationsFeedback_Error = "Аудит завершился ошибкой.";

    // ==================== DIRECTORY ERRORS ====================

    public const string DirectoryError_Tree = "Не удалось построить дерево.";
    public const string DirectoryError_Items = "Не удалось загрузить номенклатуру.";
    public const string DirectoryError_Categories = "Не удалось загрузить категории.";
    public const string DirectoryError_Units = "Не удалось загрузить единицы измерения.";

    // ==================== BATCH ====================

    public const string BatchFeedback_NotBuilt = "Batch preview не построен.";
    public const string BatchError_Preview = "Не удалось построить batch preview.";
    public const string BatchError_Apply = "Не удалось применить batch.";
    public const string Batch_PreviewRowsFmt = "Строк предпросмотра: {0}";
    public const string Batch_Applied = "Batch применён.";
    public const string Batch_Cleared = "Выделение очищено.";

    // ==================== DIRECTORY RECOMMENDATIONS ====================

    public const string DirRecommendations_NotLoaded = "Рекомендации не загружены.";
    public const string DirRecommendations_Error = "Не удалось получить рекомендации.";
    public const string DirRecommendations_DefaultGoal = "Проведи аудит справочника";
    public const string DirRecommendations_GoalWithHintFmt = "Проведи аудит справочника по {0}";

    // ==================== SESSION TITLES ====================

    public const string Session_TitleFmt = "Сессия {0}";
    public const string Session_Attachments = "Сессия вложений";

    // ==================== CONTEXT ====================

    public const string Context_LowLoad = "Низкая загрузка";


    // ==================== STORAGE STATES ====================

    public const string Storage_NotInitialized = "Хранилище не инициализировано";
    public const string Storage_Initialized = "Хранилище инициализировано";
    public const string Storage_MigrationRequired = "Требуется миграция";
    public const string Storage_MigrationFailed = "Ошибка миграции";
    public const string Storage_Ready = "Хранилище готово";
    public const string Storage_Incompatible = "Несовместимая версия хранилища";

    // ==================== FILE SIZE FORMATS ====================

    public const string FileSize_MbFmt = "{0:F1} MB";
    public const string FileSize_KbFmt = "{0:F1} KB";
    public const string FileSize_BFmt = "{0} B";

    // ==================== SETTINGS STATE ====================

    public const string SettingsState_Error = "Ошибка страницы настроек";
    public const string SettingsState_CatalogLoading = "Загружаю список моделей у провайдера...";
}
