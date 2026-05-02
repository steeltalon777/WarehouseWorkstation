using System.Collections.ObjectModel;
using System.Text;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Application.Models;
using WarehouseAIWorkstation.Application.Services;
using WarehouseAIWorkstation.Domain.AI;
using WarehouseAIWorkstation.Domain.Audit;
using WarehouseAIWorkstation.Domain.Chat;
using WarehouseAIWorkstation.Domain.Enums;
using WarehouseAIWorkstation.Domain.Settings;
using WarehouseAIWorkstation.Domain.Time;
using WarehouseAIWorkstation.Presentation.ViewModels.Evidence;
using WarehouseAIWorkstation.Presentation.ViewModels.Recommendations;
using WarehouseAIWorkstation.Presentation.ViewModels.Shell;

namespace WarehouseAIWorkstation.Presentation.ViewModels.Chat;

public sealed partial class ChatWorkspaceViewModel : PageViewModelBase
{
    private readonly IAiConversationService _aiConversationService;
    private readonly IDirectoryAuditService _directoryAuditService;
    private readonly ISettingsService _settingsService;
    private readonly IConversationRequestBuilder _conversationRequestBuilder;
    private readonly ITimeContextService _timeContextService;
    private readonly ITokenEstimatorService _tokenEstimatorService;
    private readonly IModelProfileService _modelProfileService;
    private readonly IPromptContextBuilder _promptContextBuilder;
    private readonly IChatSessionStore _chatSessionStore;
    private readonly StatusBarViewModel _statusBarViewModel;
    private readonly NotificationCenterViewModel _notificationCenterViewModel;
    private readonly RecommendationsPageViewModel _recommendationsPageViewModel;
    private readonly EvidencePageViewModel _evidencePageViewModel;
    private readonly ILogger<ChatWorkspaceViewModel> _logger;

    private AppSettings _settings = AppSettings.CreateDefault();
    private ModelProfile _profile = new();
    private TimeContext _timeContext = new();
    private TokenEstimate _tokenEstimate = new();
    private ChatSession? _currentSession;
    private CancellationTokenSource? _streamingCancellationTokenSource;
    private ChatMessageViewModel? _currentStreamingMessage;

    public ChatWorkspaceViewModel(
        IAiConversationService aiConversationService,
        IDirectoryAuditService directoryAuditService,
        ISettingsService settingsService,
        IConversationRequestBuilder conversationRequestBuilder,
        ITimeContextService timeContextService,
        ITokenEstimatorService tokenEstimatorService,
        IModelProfileService modelProfileService,
        IPromptContextBuilder promptContextBuilder,
        IChatSessionStore chatSessionStore,
        StatusBarViewModel statusBarViewModel,
        ILogger<ChatWorkspaceViewModel> logger,
        NotificationCenterViewModel notificationCenterViewModel,
        RecommendationsPageViewModel recommendationsPageViewModel,
        EvidencePageViewModel evidencePageViewModel) : base("AI Р§Р°С‚")
    {
        _aiConversationService = aiConversationService;
        _directoryAuditService = directoryAuditService;
        _settingsService = settingsService;
        _conversationRequestBuilder = conversationRequestBuilder;
        _timeContextService = timeContextService;
        _tokenEstimatorService = tokenEstimatorService;
        _modelProfileService = modelProfileService;
        _promptContextBuilder = promptContextBuilder;
        _chatSessionStore = chatSessionStore;
        _statusBarViewModel = statusBarViewModel;
        _logger = logger;
        _notificationCenterViewModel = notificationCenterViewModel;
        _recommendationsPageViewModel = recommendationsPageViewModel;
        _evidencePageViewModel = evidencePageViewModel;

        AvailableModes = new ObservableCollection<ChatMode>(Enum.GetValues<ChatMode>());
        AvailableResponseStyles = new ObservableCollection<ChatResponseStyle>(Enum.GetValues<ChatResponseStyle>());
        SessionHistory = new ObservableCollection<ChatSessionItemViewModel>();
        ChatMessages = new ObservableCollection<ChatMessageViewModel>();
        ChatAttachments = new ObservableCollection<ChatAttachmentViewModel>();

        CurrentContextSnapshot = new ConversationContextSnapshot();
        CurrentTurnRequest = new ConversationTurnRequest();
        _logger.LogInformation("Chat workspace created.");

        SetWorkspaceState(ChatWorkspaceState.PreparingContext, "РџРѕРґРіРѕС‚РѕРІРєР° chat workspace.");
        _ = InitializeAsync();
    }

    public ObservableCollection<ChatMode> AvailableModes { get; }

    public ObservableCollection<ChatResponseStyle> AvailableResponseStyles { get; }

    public ObservableCollection<ChatSessionItemViewModel> SessionHistory { get; }

    public ObservableCollection<ChatMessageViewModel> ChatMessages { get; }

    public ObservableCollection<ChatAttachmentViewModel> ChatAttachments { get; }

    public string CurrentModelName { get; private set; } = "-";

    public string CurrentProviderName { get; private set; } = "-";

    public bool SupportsVision { get; private set; }

    public bool SupportsToolCalling { get; private set; }

    public string SupportsVisionDisplay => SupportsVision ? "Р”Р°" : "РќРµС‚";

    public string SupportsToolCallingDisplay => SupportsToolCalling ? "Р”Р°" : "РќРµС‚";

    public string CurrentModeDisplay { get; private set; } = ToModeDisplay(ChatMode.GeneralAnalysis);

    public string CurrentResponseStyleDisplay { get; private set; } = ToResponseStyleDisplay(ChatResponseStyle.Standard);

    public string TimeContextDisplay { get; private set; } = "-";

    public string TokenUsageDisplay { get; private set; } = "~0 / 0";

    public string ContextWindowInfo { get; private set; } = "-";

    public string ContextHealthLabel { get; private set; } = "РќРёР·РєР°СЏ Р·Р°РіСЂСѓР·РєР°";

    public double ContextLoadPercent { get; private set; }

    public bool IsContextWarning { get; private set; }

    public bool IsContextCritical { get; private set; }

    private string _currentDraftText = string.Empty;
    public string CurrentDraftText
    {
        get => _currentDraftText;
        set
        {
            if (!SetProperty(ref _currentDraftText, value))
            {
                return;
            }

            SendMessageCommand.NotifyCanExecuteChanged();
        }
    }

    private ChatMode _selectedMode = ChatMode.GeneralAnalysis;
    public ChatMode SelectedMode
    {
        get => _selectedMode;
        set => SetProperty(ref _selectedMode, value);
    }

    private ChatResponseStyle _selectedResponseStyle = ChatResponseStyle.Standard;
    public ChatResponseStyle SelectedResponseStyle
    {
        get => _selectedResponseStyle;
        set => SetProperty(ref _selectedResponseStyle, value);
    }

    private ChatWorkspaceState _currentState = ChatWorkspaceState.Idle;
    public ChatWorkspaceState CurrentState
    {
        get => _currentState;
        private set => SetProperty(ref _currentState, value);
    }

    public string CurrentStateDisplay => CurrentState switch
    {
        ChatWorkspaceState.Idle => "РћР¶РёРґР°РЅРёРµ",
        ChatWorkspaceState.PreparingContext => "РџРѕРґРіРѕС‚РѕРІРєР° РєРѕРЅС‚РµРєСЃС‚Р°",
        ChatWorkspaceState.Sending => "РћС‚РїСЂР°РІРєР°",
        ChatWorkspaceState.WaitingForResponse => "РћР¶РёРґР°РЅРёРµ РѕС‚РІРµС‚Р°",
        ChatWorkspaceState.ResponseReady => "РћС‚РІРµС‚ РіРѕС‚РѕРІ",
        ChatWorkspaceState.Error => "РћС€РёР±РєР°",
        ChatWorkspaceState.Streaming => "РџРѕС‚РѕРєРѕРІР°СЏ РїРµСЂРµРґР°С‡Р°",
        _ => CurrentState.ToString()
    };

    private bool _isBusy;
    public bool IsBusy
    {
        get => _isBusy;
        private set => SetProperty(ref _isBusy, value);
    }

    private bool _isInputEnabled = true;
    public bool IsInputEnabled
    {
        get => _isInputEnabled;
        private set => SetProperty(ref _isInputEnabled, value);
    }

    private string _statusMessage = "Workspace РіРѕС‚РѕРІ.";
    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    private string _errorMessage = string.Empty;
    public string ErrorMessage
    {
        get => _errorMessage;
        private set => SetProperty(ref _errorMessage, value);
    }

    private ConversationContextSnapshot _currentContextSnapshot = new();
    public ConversationContextSnapshot CurrentContextSnapshot
    {
        get => _currentContextSnapshot;
        private set => SetProperty(ref _currentContextSnapshot, value);
    }

    private ConversationTurnRequest _currentTurnRequest = new();
    public ConversationTurnRequest CurrentTurnRequest
    {
        get => _currentTurnRequest;
        private set => SetProperty(ref _currentTurnRequest, value);
    }

    [RelayCommand]
    private Task NewSessionAsync() => ExecuteAsync(
        CreateNewSessionAsync,
        ChatWorkspaceState.PreparingContext,
        "РЎРѕР·РґР°РЅРёРµ РЅРѕРІРѕР№ AI-СЃРµСЃСЃРёРё.",
        "РќРѕРІР°СЏ СЃРµСЃСЃРёСЏ РіРѕС‚РѕРІР°.");

    [RelayCommand]
    private Task SwitchModeAsync(ChatMode? mode) => ExecuteAsync(
        () => SwitchModeInternalAsync(mode ?? SelectedMode),
        ChatWorkspaceState.PreparingContext,
        "РџРµСЂРµРєР»СЋС‡РµРЅРёРµ СЂРµР¶РёРјР°.",
        "Р РµР¶РёРј РѕР±РЅРѕРІР»С‘РЅ.");

    [RelayCommand]
    private Task SwitchResponseStyleAsync(ChatResponseStyle? responseStyle) => ExecuteAsync(
        () => SwitchResponseStyleInternalAsync(responseStyle ?? SelectedResponseStyle),
        ChatWorkspaceState.PreparingContext,
        "Updating response style.",
        "Response style updated.");

    [RelayCommand]
    private Task RefreshTimeContextAsync() => ExecuteAsync(
        async () =>
        {
            ApplyTimeContext();
            await RecalculateInternalAsync();
            _notificationCenterViewModel.Push("РљРѕРЅС‚РµРєСЃС‚ РІСЂРµРјРµРЅРё РѕР±РЅРѕРІР»С‘РЅ");
        },
        ChatWorkspaceState.PreparingContext,
        "РћР±РЅРѕРІР»РµРЅРёРµ time context.",
        "РљРѕРЅС‚РµРєСЃС‚ РІСЂРµРјРµРЅРё РѕР±РЅРѕРІР»С‘РЅ.");

    [RelayCommand]
    private Task RecalculateContextUsageAsync() => ExecuteAsync(
        RecalculateInternalAsync,
        ChatWorkspaceState.PreparingContext,
        "РџРµСЂРµСЃС‡С‘С‚ Р·Р°РіСЂСѓР·РєРё РєРѕРЅС‚РµРєСЃС‚Р°.",
        "РљРѕРЅС‚РµРєСЃС‚ РїРµСЂРµСЃС‡РёС‚Р°РЅ.");

    [RelayCommand]
    private Task SelectSessionAsync(ChatSessionItemViewModel? sessionItem) => ExecuteAsync(
        async () =>
        {
            if (sessionItem is null)
            {
                return;
            }

            await LoadSessionAsync(sessionItem.Session);
        },
        ChatWorkspaceState.PreparingContext,
        "Р—Р°РіСЂСѓР·РєР° СЃРµСЃСЃРёРё.",
        "РЎРµСЃСЃРёСЏ РѕС‚РєСЂС‹С‚Р°.");

    [RelayCommand]
    private Task CancelStreamingAsync()
    {
        if (_streamingCancellationTokenSource is not null && !_streamingCancellationTokenSource.IsCancellationRequested)
        {
            _logger.LogInformation("Cancelling streaming response.");
            _streamingCancellationTokenSource.Cancel();
            _streamingCancellationTokenSource.Dispose();
            _streamingCancellationTokenSource = null;
            
            SetWorkspaceState(ChatWorkspaceState.Idle, "Потоковая передача отменена.");
            _statusBarViewModel.SetFooter("Потоковая передача отменена");
        }
        
        return Task.CompletedTask;
    }

    [RelayCommand(CanExecute = nameof(CanSendMessage))]
    private async Task SendMessageAsync()
    {
        if (_currentSession is null)
        {
            SetWorkspaceState(ChatWorkspaceState.Error, "Нет активной сессии.", "Нет активной сессии");
            return;
        }

        var userText = CurrentDraftText.Trim();
        if (string.IsNullOrWhiteSpace(userText))
        {
            SetWorkspaceState(ChatWorkspaceState.Error, "Сообщение пустое.", "Сообщение пустое");
            return;
        }

        try
        {
            State = PageState.Loading;
            ErrorText = string.Empty;
            await LoadLatestSettingsAsync();

            var preflightError = await ValidateBeforeSendAsync();
            if (!string.IsNullOrWhiteSpace(preflightError))
            {
                State = PageState.Error;
                ErrorText = preflightError;
                SetWorkspaceState(ChatWorkspaceState.Error, "Ошибка конфигурации запроса.", preflightError);
                return;
            }

            SetWorkspaceState(ChatWorkspaceState.PreparingContext, "Подготовка контекста запроса.");
            ApplyTimeContext();
            await RecalculateInternalAsync();

            var requestResult = await _conversationRequestBuilder.BuildAsync(
                _currentSession,
                userText,
                SelectedMode,
                SelectedResponseStyle,
                CloneProfile(_profile),
                CloneTimeContext(_timeContext),
                CloneTokenEstimate(_tokenEstimate));
            if (!requestResult.IsSuccess || requestResult.Value is null)
            {
                var buildError = requestResult.Error ?? "Не удалось собрать контекст запроса.";
                State = PageState.Error;
                ErrorText = buildError;
                SetWorkspaceState(ChatWorkspaceState.Error, "Сборка контекста завершилась ошибкой.", buildError);
                return;
            }

            _logger.LogInformation(
                "Chat send requested. SessionId={SessionId}, Mode={Mode}, ResponseStyle={ResponseStyle}, Model={Model}, Provider={Provider}, DraftLength={DraftLength}, AttachmentCount={AttachmentCount}",
                _currentSession.Id,
                SelectedMode,
                SelectedResponseStyle,
                _profile.ModelName,
                _profile.ProviderType,
                userText.Length,
                ChatAttachments.Count);

            await AddMessageAsync(_currentSession, ChatMessageRole.User, userText, ChatAttachments.Count > 0);
            await RefreshCurrentSessionAsync();

            if (SelectedMode == ChatMode.DirectoryAudit)
            {
                await SendDirectoryAuditAsync(userText);
                return;
            }

            // Проверяем, включен ли streaming
            if (_settings.AiEnableStreaming)
            {
                await SendMessageWithStreamingAsync(requestResult.Value, userText);
            }
            else
            {
                await SendMessageWithoutStreamingAsync(requestResult.Value);
            }
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Chat send crashed. SessionId={SessionId}", _currentSession.Id);
            State = PageState.Error;
            ErrorText = exception.Message;
            SetWorkspaceState(ChatWorkspaceState.Error, "Запрос к модели завершился ошибкой.", exception.Message);
            _statusBarViewModel.SetFooter("Ошибка запроса к AI provider");
        }
    }

    private bool CanSendMessage() =>
        _currentSession is not null &&
        !IsBusy &&
        !string.IsNullOrWhiteSpace(CurrentDraftText);

    private async Task InitializeAsync()
    {
        try
        {
            _logger.LogInformation("Chat workspace initialization started.");
            State = PageState.Loading;
            SetWorkspaceState(ChatWorkspaceState.PreparingContext, "Р—Р°РіСЂСѓР·РєР° РЅР°СЃС‚СЂРѕРµРє Рё РєРѕРЅС‚РµРєСЃС‚Р°.");

            await LoadLatestSettingsAsync();
            await EnsureSessionAsync();
            _logger.LogInformation("Chat workspace initialization completed.");

            State = PageState.Data;
            SetWorkspaceState(ChatWorkspaceState.Idle, "Workspace РіРѕС‚РѕРІ Рє orchestration.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Chat workspace initialization failed.");
            State = PageState.Error;
            ErrorText = exception.Message;
            SetWorkspaceState(ChatWorkspaceState.Error, "РќРµ СѓРґР°Р»РѕСЃСЊ РёРЅРёС†РёР°Р»РёР·РёСЂРѕРІР°С‚СЊ chat workspace.", exception.Message);
            _statusBarViewModel.SetFooter("РћС€РёР±РєР° СЃС‚СЂР°РЅРёС†С‹ С‡Р°С‚Р°");
        }
    }

    private async Task EnsureSessionAsync()
    {
        var sessions = await _chatSessionStore.GetAllAsync();
        _logger.LogInformation("Ensuring chat session. ExistingSessionCount={SessionCount}", sessions.Count);
        if (sessions.Count == 0)
        {
            await CreateNewSessionAsync();
            return;
        }

        await ReloadSessionHistoryAsync();
        await LoadSessionAsync(sessions[0]);
    }

    private async Task CreateNewSessionAsync()
    {
        await LoadLatestSettingsAsync();

        var createdAt = DateTime.Now;
        var session = new ChatSession
        {
            Id = Guid.NewGuid(),
            Title = $"РЎРµСЃСЃРёСЏ {createdAt:dd.MM HH:mm}",
            CreatedAt = createdAt,
            LastActivityAt = createdAt,
            ModelProfileName = _profile.ProfileName,
            Mode = SelectedMode,
            ResponseStyle = SelectedResponseStyle,
            ContextWindowTokens = _profile.MaxContextTokens > 0 ? _profile.MaxContextTokens : _settings.DefaultContextWindowTokens
        };

        await _chatSessionStore.CreateSessionAsync(session);
        _logger.LogInformation("New chat session created. SessionId={SessionId}, Mode={Mode}, ResponseStyle={ResponseStyle}, ModelProfile={ModelProfile}, ContextWindowTokens={ContextWindowTokens}", session.Id, session.Mode, session.ResponseStyle, session.ModelProfileName, session.ContextWindowTokens);

        var systemText = _promptContextBuilder.BuildSystemContext(session.Mode, session.ResponseStyle, _profile, _timeContext);
        await AddMessageAsync(session, ChatMessageRole.System, systemText, false);
        await ReloadSessionHistoryAsync();
        await LoadSessionAsync(session);

        SetWorkspaceState(ChatWorkspaceState.ResponseReady, "РџРѕРґРіРѕС‚РѕРІР»РµРЅ СЃРёСЃС‚РµРјРЅС‹Р№ РєРѕРЅС‚РµРєСЃС‚ РЅРѕРІРѕР№ СЃРµСЃСЃРёРё.");
        _notificationCenterViewModel.Push("РЎРѕР·РґР°РЅР° РЅРѕРІР°СЏ AI-СЃРµСЃСЃРёСЏ");
    }

    private async Task SwitchModeInternalAsync(ChatMode mode)
    {
        SelectedMode = mode;

        if (_currentSession is null)
        {
            return;
        }

        _currentSession.Mode = mode;
        _currentSession.LastActivityAt = DateTime.Now;
        CurrentModeDisplay = ToModeDisplay(mode);
        _logger.LogInformation("Chat mode switched. SessionId={SessionId}, Mode={Mode}", _currentSession.Id, mode);

        await AddMessageAsync(_currentSession, ChatMessageRole.Status, $"Р РµР¶РёРј РїРµСЂРµРєР»СЋС‡С‘РЅ: {CurrentModeDisplay}", false);
        await RefreshCurrentSessionAsync();
        OnPropertyChanged(nameof(CurrentModeDisplay));
    }

    private async Task SwitchResponseStyleInternalAsync(ChatResponseStyle responseStyle)
    {
        SelectedResponseStyle = responseStyle;

        if (_currentSession is null)
        {
            return;
        }

        _currentSession.ResponseStyle = responseStyle;
        _currentSession.LastActivityAt = DateTime.Now;
        CurrentResponseStyleDisplay = ToResponseStyleDisplay(responseStyle);
        _logger.LogInformation("Chat response style switched. SessionId={SessionId}, ResponseStyle={ResponseStyle}", _currentSession.Id, responseStyle);

        await AddMessageAsync(_currentSession, ChatMessageRole.Status, $"Response style updated: {CurrentResponseStyleDisplay}", false);
        await RefreshCurrentSessionAsync();
        OnPropertyChanged(nameof(CurrentResponseStyleDisplay));
    }

    private async Task LoadSessionAsync(ChatSession session)
    {
        await LoadLatestSettingsAsync();

        _currentSession = session;
        SelectedMode = session.Mode;
        SelectedResponseStyle = session.ResponseStyle;
        CurrentModeDisplay = ToModeDisplay(session.Mode);
        CurrentResponseStyleDisplay = ToResponseStyleDisplay(session.ResponseStyle);
        _logger.LogInformation("Chat session loaded. SessionId={SessionId}, Mode={Mode}, ResponseStyle={ResponseStyle}, ModelProfileName={ModelProfileName}", session.Id, session.Mode, session.ResponseStyle, session.ModelProfileName);
        await RefreshCurrentSessionAsync();
        OnPropertyChanged(nameof(CurrentModeDisplay));
        OnPropertyChanged(nameof(CurrentResponseStyleDisplay));
    }

    private async Task ReloadSessionHistoryAsync()
    {
        var sessions = await _chatSessionStore.GetAllAsync();
        SessionHistory.Clear();
        foreach (var session in sessions)
        {
            SessionHistory.Add(new ChatSessionItemViewModel(session));
        }
    }

    private async Task RecalculateInternalAsync()
    {
        if (_currentSession is null)
        {
            return;
        }

        var messages = await _chatSessionStore.GetMessagesAsync(_currentSession.Id);
        _tokenEstimate = _tokenEstimatorService.EstimateSession(
            _currentSession,
            messages,
            _currentSession.ContextWindowTokens <= 0 ? _settings.DefaultContextWindowTokens : _currentSession.ContextWindowTokens,
            _settings.ContextWarningThresholdPercent,
            _settings.ContextCriticalThresholdPercent);

        _currentSession.EstimatedTokens = _tokenEstimate.EstimatedUsedTokens;
        _currentSession.ContextWindowTokens = _tokenEstimate.ContextWindowTokens;
        _currentSession.ContextLoadPercent = _tokenEstimate.LoadPercent;
        _logger.LogInformation("Chat context recalculated. SessionId={SessionId}, EstimatedTokens={EstimatedTokens}, ContextWindowTokens={ContextWindowTokens}, ContextLoadPercent={ContextLoadPercent}, IsWarning={IsWarning}, IsCritical={IsCritical}", _currentSession.Id, _tokenEstimate.EstimatedUsedTokens, _tokenEstimate.ContextWindowTokens, _tokenEstimate.LoadPercent, _tokenEstimate.IsWarning, _tokenEstimate.IsCritical);

        TokenUsageDisplay = _tokenEstimate.DisplayText;
        ContextWindowInfo = $"{_tokenEstimate.ContextWindowTokens:N0} С‚РѕРєРµРЅРѕРІ".Replace(",", " ");
        ContextLoadPercent = _tokenEstimate.LoadPercent;
        IsContextWarning = _tokenEstimate.IsWarning;
        IsContextCritical = _tokenEstimate.IsCritical;
        ContextHealthLabel = _tokenEstimate.HealthLabel;
        TimeContextDisplay = _timeContext.FormattedTimestamp;

        UpdateConversationArtifacts(messages);

        foreach (var sessionItem in SessionHistory.Where(item => item.Session.Id == _currentSession.Id))
        {
            sessionItem.Refresh();
        }

        _statusBarViewModel.ApplyModelProfile(_profile.ProfileName);
        _statusBarViewModel.ApplyContextUsage(_tokenEstimate);
        _statusBarViewModel.ApplyTimeContext(_timeContext);

        OnPropertyChanged(nameof(TokenUsageDisplay));
        OnPropertyChanged(nameof(ContextWindowInfo));
        OnPropertyChanged(nameof(ContextLoadPercent));
        OnPropertyChanged(nameof(IsContextWarning));
        OnPropertyChanged(nameof(IsContextCritical));
        OnPropertyChanged(nameof(ContextHealthLabel));
        OnPropertyChanged(nameof(TimeContextDisplay));
    }

    private void UpdateConversationArtifacts(IReadOnlyList<ChatMessage> messages)
    {
        if (_currentSession is null)
        {
            return;
        }

        var lastUserInput = messages.LastOrDefault(message => message.Role == ChatMessageRole.User)?.Text ?? string.Empty;
        var systemContext = _promptContextBuilder.BuildSystemContext(_currentSession.Mode, _currentSession.ResponseStyle, _profile, _timeContext);
        var runtimeContext = _promptContextBuilder.BuildRuntimeContext(_currentSession, _profile, _timeContext, _tokenEstimate);

        CurrentContextSnapshot = new ConversationContextSnapshot
        {
            SystemContext = systemContext,
            RuntimeContext = runtimeContext,
            UserInput = lastUserInput,
            EstimatedTokens = _tokenEstimate.EstimatedUsedTokens
        };

        CurrentTurnRequest = new ConversationTurnRequest
        {
            SessionId = _currentSession.Id,
            UserText = lastUserInput,
            Mode = _currentSession.Mode,
            ResponseStyle = _currentSession.ResponseStyle,
            ModelProfile = CloneProfile(_profile),
            TimeContext = CloneTimeContext(_timeContext),
            TokenEstimate = CloneTokenEstimate(_tokenEstimate),
            SystemContext = systemContext,
            RuntimeContext = runtimeContext,
            History = messages
                .Where(message => message.Role is ChatMessageRole.User or ChatMessageRole.Assistant)
                .ToArray()
        };
    }

    private void ApplyProfile()
    {
        CurrentModelName = _profile.ModelName;
        CurrentProviderName = _profile.ProviderType;
        SupportsVision = _profile.Capabilities.SupportsVision;
        SupportsToolCalling = _profile.Capabilities.SupportsToolCalling;

        _statusBarViewModel.ApplyModelProfile(_profile.ProfileName);

        OnPropertyChanged(nameof(CurrentModelName));
        OnPropertyChanged(nameof(CurrentProviderName));
        OnPropertyChanged(nameof(SupportsVision));
        OnPropertyChanged(nameof(SupportsToolCalling));
        OnPropertyChanged(nameof(SupportsVisionDisplay));
        OnPropertyChanged(nameof(SupportsToolCallingDisplay));
    }

    private void ApplyTimeContext()
    {
        _timeContext = _settings.EnableTimeContextInjection
            ? _timeContextService.GetCurrent(_settings.TimeZoneId, _settings.TimestampFormat)
            : _timeContextService.GetCurrent(TimeZoneInfo.Local.Id, _settings.TimestampFormat);
        _logger.LogInformation("Time context refreshed in chat workspace. TimeZoneId={TimeZoneId}, Timestamp={Timestamp}, TimeInjectionEnabled={TimeInjectionEnabled}", _timeContext.TimeZoneId, _timeContext.FormattedTimestamp, _settings.EnableTimeContextInjection);

        TimeContextDisplay = _timeContext.FormattedTimestamp;
        _statusBarViewModel.ApplyTimeContext(_timeContext);

        OnPropertyChanged(nameof(TimeContextDisplay));
    }

    private async Task LoadLatestSettingsAsync()
    {
        var settingsResult = await _settingsService.LoadAsync();
        if (settingsResult.IsSuccess && settingsResult.Value is not null)
        {
            _settings = settingsResult.Value;
        }
        else
        {
            _logger.LogWarning("Chat workspace settings load failed. ErrorCode={ErrorCode}, Error={Error}", settingsResult.ErrorCode, settingsResult.Error);
        }

        _statusBarViewModel.ApplySettings(_settings);
        _profile = _modelProfileService.BuildFromSettings(_settings);
        if (_currentSession is not null)
        {
            _currentSession.ModelProfileName = _profile.ProfileName;
            _currentSession.ContextWindowTokens = _profile.MaxContextTokens > 0
                ? _profile.MaxContextTokens
                : _settings.DefaultContextWindowTokens;
        }

        ApplyProfile();
        ApplyTimeContext();
        _logger.LogInformation("Chat workspace settings applied. Provider={Provider}, Model={Model}, ContextWindowTokens={ContextWindowTokens}", _profile.ProviderType, _profile.ModelName, _profile.MaxContextTokens > 0 ? _profile.MaxContextTokens : _settings.DefaultContextWindowTokens);
    }

    private async Task<string?> ValidateBeforeSendAsync()
    {
        if (string.IsNullOrWhiteSpace(_settings.AiBaseUrl))
        {
            return "Не задан AI Base URL";
        }

        if (string.IsNullOrWhiteSpace(_settings.AiModel))
        {
            return "Не выбрана модель";
        }

        if (string.IsNullOrWhiteSpace(_profile.ModelName))
        {
            return "Не выбрана модель";
        }

        var secretsResult = await _settingsService.LoadSecretsAsync();
        if (!secretsResult.IsSuccess || secretsResult.Value is null)
        {
            return secretsResult.Error ?? "Не задан AI API key";
        }

        if (string.IsNullOrWhiteSpace(secretsResult.Value.AiApiKey))
        {
            return "Не задан AI API key";
        }

        return null;
    }

    private async Task<string?> ValidateDirectoryAuditAsync()
    {
        if (string.IsNullOrWhiteSpace(_settings.SyncBaseUrl))
        {
            return "Не задан Sync Base URL";
        }

        var secretsResult = await _settingsService.LoadSecretsAsync();
        if (!secretsResult.IsSuccess || secretsResult.Value is null)
        {
            return secretsResult.Error ?? "Не задан AI Sync user token";
        }

        if (string.IsNullOrWhiteSpace(secretsResult.Value.AiSyncUserToken))
        {
            return "Не задан AI Sync user token";
        }

        return null;
    }

    private async Task RefreshCurrentSessionAsync()
    {
        if (_currentSession is null)
        {
            return;
        }

        var messages = await _chatSessionStore.GetMessagesAsync(_currentSession.Id);
        var attachments = await _chatSessionStore.GetAttachmentsAsync(_currentSession.Id);

        ChatMessages.Clear();
        foreach (var message in messages)
        {
            ChatMessages.Add(new ChatMessageViewModel(message));
        }

        ChatAttachments.Clear();
        foreach (var attachment in attachments)
        {
            ChatAttachments.Add(new ChatAttachmentViewModel(attachment));
        }

        await RecalculateInternalAsync();
        await ReloadSessionHistoryAsync();
        _logger.LogDebug("Current chat session refreshed. SessionId={SessionId}, MessageCount={MessageCount}, AttachmentCount={AttachmentCount}", _currentSession.Id, ChatMessages.Count, ChatAttachments.Count);
        SendMessageCommand.NotifyCanExecuteChanged();
    }

    private async Task SendDirectoryAuditAsync(string userText)
    {
        var auditPreflightError = await ValidateDirectoryAuditAsync();
        if (!string.IsNullOrWhiteSpace(auditPreflightError))
        {
            State = PageState.Error;
            ErrorText = auditPreflightError;
            _recommendationsPageViewModel.ShowError(auditPreflightError);
            _evidencePageViewModel.ShowError(auditPreflightError);
            SetWorkspaceState(ChatWorkspaceState.Error, "Ошибка конфигурации аудита.", auditPreflightError);
            return;
        }

        var auditRequest = CreateDirectoryAuditRequest(userText);
        _logger.LogInformation(
            "Directory audit send requested. SessionId={SessionId}, SearchHint={SearchHint}, CategoryId={CategoryId}, IncludeItems={IncludeItems}, IncludeCategories={IncludeCategories}, IncludeUnits={IncludeUnits}",
            auditRequest.SessionId,
            auditRequest.SearchHint,
            auditRequest.CategoryId,
            auditRequest.IncludeItems,
            auditRequest.IncludeCategories,
            auditRequest.IncludeUnits);

        SetWorkspaceState(ChatWorkspaceState.Sending, "Запуск аудита справочника.");
        SetWorkspaceState(ChatWorkspaceState.WaitingForResponse, "Сбор evidence и подготовка аналитического ответа.");
        var auditResult = await _directoryAuditService.RunAuditAsync(auditRequest);
        if (!auditResult.IsSuccess || auditResult.Value is null)
        {
            var errorMessage = auditResult.Error ?? "Не удалось выполнить аудит справочника.";
            _logger.LogWarning(
                "Directory audit failed. SessionId={SessionId}, ErrorCode={ErrorCode}, Error={Error}",
                _currentSession!.Id,
                auditResult.ErrorCode,
                auditResult.Error);
            State = PageState.Error;
            ErrorText = errorMessage;
            _recommendationsPageViewModel.ShowError(errorMessage);
            _evidencePageViewModel.ShowError(errorMessage);
            SetWorkspaceState(ChatWorkspaceState.Error, "Аудит справочника завершился ошибкой.", errorMessage);
            _statusBarViewModel.SetFooter("Ошибка аудита справочника");
            return;
        }

        await AddMessageAsync(
            _currentSession!,
            ChatMessageRole.Assistant,
            auditResult.Value.Summary,
            false);
        await RefreshCurrentSessionAsync();

        _recommendationsPageViewModel.ShowAuditResult(auditResult.Value);
        _evidencePageViewModel.ShowAuditResult(auditResult.Value);

        CurrentDraftText = string.Empty;
        State = PageState.Data;
        SetWorkspaceState(ChatWorkspaceState.ResponseReady, "Аудит справочника завершён.");
        _statusBarViewModel.SetFooter("Аудит справочника завершён");
        _notificationCenterViewModel.Push("Directory audit completed");
    }

    private DirectoryAuditRequest CreateDirectoryAuditRequest(string userText)
    {
        var lowered = userText.ToLowerInvariant();
        var includeUnits = ContainsAny(lowered, "единиц", "единицы", "unit", "units", "шт", "pcs");
        var includeCategories = ContainsAny(lowered, "катег", "category", "categories");
        var includeItems = ContainsAny(lowered, "тмц", "позици", "item", "items", "номенклат", "sku", "дубл");

        if (!includeUnits && !includeCategories && !includeItems)
        {
            includeUnits = true;
            includeCategories = true;
            includeItems = true;
        }

        return new DirectoryAuditRequest
        {
            SessionId = _currentSession!.Id,
            UserGoal = userText,
            SearchHint = TryExtractAuditSearchHint(userText),
            CategoryId = TryExtractCategoryId(userText),
            MaxItemsToInspect = 40,
            IncludeUnits = includeUnits,
            IncludeCategories = includeCategories,
            IncludeItems = includeItems
        };
    }

    private static bool ContainsAny(string value, params string[] markers)
    {
        return markers.Any(marker => value.Contains(marker, StringComparison.OrdinalIgnoreCase));
    }

    private static int? TryExtractCategoryId(string userText)
    {
        var match = System.Text.RegularExpressions.Regex.Match(userText, @"category[_\s-]?id\s*(=|:)?\s*(\d+)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        if (!match.Success)
        {
            return null;
        }

        return int.TryParse(match.Groups[2].Value, out var parsed) ? parsed : null;
    }

    private static string? TryExtractAuditSearchHint(string userText)
    {
        var lowered = userText.ToLowerInvariant();
        var markers = new[]
        {
            "по ",
            "по запросу ",
            "в категории ",
            "категории ",
            "для "
        };

        foreach (var marker in markers)
        {
            var index = lowered.IndexOf(marker, StringComparison.Ordinal);
            if (index < 0)
            {
                continue;
            }

            var value = userText[(index + marker.Length)..].Trim().Trim(' ', '.', ',', ':', ';', '"');
            if (!string.IsNullOrWhiteSpace(value) && value.Length <= 80)
            {
                return value;
            }
        }

        return null;
    }

    private async Task<ChatMessage> AddMessageAsync(ChatSession session, ChatMessageRole role, string text, bool hasAttachments, int? forcedTokens = null)
    {
        var estimatedTokens = forcedTokens ?? _tokenEstimatorService.EstimateText(
            text,
            _profile.MaxContextTokens > 0 ? _profile.MaxContextTokens : _settings.DefaultContextWindowTokens,
            _settings.ContextWarningThresholdPercent,
            _settings.ContextCriticalThresholdPercent).EstimatedUsedTokens;

        var message = new ChatMessage
        {
            Id = Guid.NewGuid(),
            SessionId = session.Id,
            Role = role,
            Text = text,
            CreatedAt = DateTime.Now,
            EstimatedTokens = estimatedTokens,
            HasAttachments = hasAttachments
        };

        await _chatSessionStore.AddMessageAsync(message);
        return message;
    }

    private async Task ExecuteAsync(
        Func<Task> action,
        ChatWorkspaceState busyState,
        string busyMessage,
        string completedMessage)
    {
        try
        {
            State = PageState.Loading;
            ErrorText = string.Empty;
            SetWorkspaceState(busyState, busyMessage);

            await action();

            State = PageState.Data;
            if (CurrentState != ChatWorkspaceState.ResponseReady)
            {
                SetWorkspaceState(ChatWorkspaceState.Idle, completedMessage);
            }

            _statusBarViewModel.SetFooter(completedMessage);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Chat workspace action failed. BusyState={BusyState}", busyState);
            State = PageState.Error;
            ErrorText = exception.Message;
            SetWorkspaceState(ChatWorkspaceState.Error, "РћРїРµСЂР°С†РёСЏ С‡Р°С‚Р° Р·Р°РІРµСЂС€РёР»Р°СЃСЊ РѕС€РёР±РєРѕР№.", exception.Message);
            _statusBarViewModel.SetFooter("РћС€РёР±РєР° СЃС‚СЂР°РЅРёС†С‹ С‡Р°С‚Р°");
        }
    }

    private void SetWorkspaceState(ChatWorkspaceState state, string statusMessage, string? errorMessage = null)
    {
        var previousState = CurrentState;
        CurrentState = state;
        IsBusy = state is ChatWorkspaceState.PreparingContext or ChatWorkspaceState.Sending or ChatWorkspaceState.WaitingForResponse;
        IsInputEnabled = !IsBusy;
        StatusMessage = statusMessage;
        if (errorMessage is not null)
        {
            ErrorMessage = errorMessage;
        }
        else if (state is ChatWorkspaceState.Idle or ChatWorkspaceState.ResponseReady)
        {
            ErrorMessage = string.Empty;
        }

        _logger.LogInformation("Chat state changed. PreviousState={PreviousState}, CurrentState={CurrentState}, IsBusy={IsBusy}, ErrorMessage={ErrorMessage}", previousState, state, IsBusy, errorMessage);

        OnPropertyChanged(nameof(CurrentStateDisplay));
        SendMessageCommand.NotifyCanExecuteChanged();
    }

    private static ModelProfile CloneProfile(ModelProfile profile)
    {
        return new ModelProfile
        {
            ProfileName = profile.ProfileName,
            ProviderType = profile.ProviderType,
            ModelName = profile.ModelName,
            MaxContextTokens = profile.MaxContextTokens,
            RecommendedForDocumentAnalysis = profile.RecommendedForDocumentAnalysis,
            RecommendedForHeavyReasoning = profile.RecommendedForHeavyReasoning,
            Capabilities = new ModelCapabilities
            {
                SupportsVision = profile.Capabilities.SupportsVision,
                SupportsToolCalling = profile.Capabilities.SupportsToolCalling,
                SupportsLargeContext = profile.Capabilities.SupportsLargeContext,
                SupportsSystemPrompt = profile.Capabilities.SupportsSystemPrompt,
                SupportsImages = profile.Capabilities.SupportsImages,
                SupportsFileContext = profile.Capabilities.SupportsFileContext
            }
        };
    }

    private static TimeContext CloneTimeContext(TimeContext timeContext)
    {
        return new TimeContext
        {
            LocalNow = timeContext.LocalNow,
            TimeZoneId = timeContext.TimeZoneId,
            FormattedTimestamp = timeContext.FormattedTimestamp,
            FormattedDate = timeContext.FormattedDate,
            DayOfWeekLabel = timeContext.DayOfWeekLabel,
            PromptBlock = timeContext.PromptBlock
        };
    }

    private static TokenEstimate CloneTokenEstimate(TokenEstimate tokenEstimate)
    {
        return new TokenEstimate
        {
            EstimatedUsedTokens = tokenEstimate.EstimatedUsedTokens,
            ContextWindowTokens = tokenEstimate.ContextWindowTokens,
            LoadPercent = tokenEstimate.LoadPercent,
            IsWarning = tokenEstimate.IsWarning,
            IsCritical = tokenEstimate.IsCritical,
            DisplayText = tokenEstimate.DisplayText,
            HealthLabel = tokenEstimate.HealthLabel
        };
    }

    public static string ToModeDisplay(ChatMode mode)
    {
        return mode switch
        {
            ChatMode.GeneralAnalysis => "РћР±С‰РёР№ Р°РЅР°Р»РёР·",
            ChatMode.DirectoryAudit => "РђСѓРґРёС‚ СЃРїСЂР°РІРѕС‡РЅРёРєРѕРІ",
            ChatMode.DocumentCheck => "РџСЂРѕРІРµСЂРєР° РґРѕРєСѓРјРµРЅС‚Р°",
            ChatMode.OperationSuggestion => "РџРѕРґСЃРєР°Р·РєР° РїРѕ РѕРїРµСЂР°С†РёРё",
            _ => mode.ToString()
        };
    }

    public static string ToResponseStyleDisplay(ChatResponseStyle responseStyle)
    {
        return responseStyle switch
        {
            ChatResponseStyle.ShortAnswer => "Short answer",
            ChatResponseStyle.DetailedAnalysis => "Detailed analysis",
            _ => "Standard"
        };
    }

    private async Task SendMessageWithoutStreamingAsync(ConversationTurnRequest request)
    {
        SetWorkspaceState(ChatWorkspaceState.Sending, "Отправка запроса в AI provider.");
        SetWorkspaceState(ChatWorkspaceState.WaitingForResponse, "Ожидание ответа от AI provider.");
        
        var turnResult = await _aiConversationService.SendTurnAsync(request);
        if (!turnResult.IsSuccess || turnResult.Value is null)
        {
            _logger.LogWarning(
                "Chat send failed. SessionId={SessionId}, ErrorCode={ErrorCode}, Error={Error}",
                _currentSession!.Id,
                turnResult.ErrorCode,
                turnResult.Error);
            var errorMessage = turnResult.Error ?? "AI provider не вернул ответ.";

            State = PageState.Error;
            ErrorText = errorMessage;
            SetWorkspaceState(ChatWorkspaceState.Error, "Запрос к модели завершился ошибкой.", errorMessage);
            _statusBarViewModel.SetFooter("Ошибка запроса к AI provider");
            return;
        }

        if (_currentSession is null)
        {
            _logger.LogError("Cannot add assistant message because current session is null");
            return;
        }
        
        await AddMessageAsync(
            _currentSession,
            ChatMessageRole.Assistant,
            turnResult.Value.AssistantText ?? string.Empty,
            false,
            turnResult.Value.CompletionEstimatedTokens);
        await RefreshCurrentSessionAsync();
        _logger.LogInformation(
            "Chat send completed. SessionId={SessionId}, FinishReason={FinishReason}, ProviderMessageId={ProviderMessageId}, PromptTokens={PromptTokens}, CompletionTokens={CompletionTokens}",
            _currentSession.Id,
            turnResult.Value.FinishReason,
            turnResult.Value.ProviderMessageId,
            turnResult.Value.PromptEstimatedTokens,
            turnResult.Value.CompletionEstimatedTokens);

        CurrentDraftText = string.Empty;
        State = PageState.Data;
        SetWorkspaceState(ChatWorkspaceState.ResponseReady, "Ответ модели получен.");
        _statusBarViewModel.SetFooter("Ответ модели получен");
        _notificationCenterViewModel.Push("AI provider вернул ответ");
    }

    private async Task SendMessageWithStreamingAsync(ConversationTurnRequest request, string userText)
    {
        try
        {
            SetWorkspaceState(ChatWorkspaceState.Sending, "Отправка запроса в AI provider.");
            SetWorkspaceState(ChatWorkspaceState.Streaming, "Потоковая передача ответа...");

            // Создаем сообщение-заглушку для assistant
            var assistantMessage = await AddMessageAsync(
                _currentSession!,
                ChatMessageRole.Assistant,
                "",
                false);
            
            // Добавляем в UI и сохраняем ссылку на текущее streaming сообщение
            var assistantVm = new ChatMessageViewModel(assistantMessage);
            ChatMessages.Add(assistantVm);
            _currentStreamingMessage = assistantVm;
            
            // Создаем CancellationTokenSource для возможности отмены
            _streamingCancellationTokenSource = new CancellationTokenSource();
            var ct = _streamingCancellationTokenSource.Token;

            var accumulatedText = new StringBuilder();
            var accumulatedTokens = 0;
            string? providerMessageId = null;
            string? finishReason = null;

            _logger.LogInformation(
                "Starting streaming response. SessionId={SessionId}, Model={Model}, Provider={Provider}",
                _currentSession!.Id,
                _profile.ModelName,
                _profile.ProviderType);

            await foreach (var chunk in _aiConversationService.SendTurnStreamAsync(request, ct))
            {
                if (ct.IsCancellationRequested)
                {
                    _logger.LogInformation("Streaming cancelled by user.");
                    break;
                }

                if (!string.IsNullOrEmpty(chunk.Delta))
                {
                    accumulatedText.Append(chunk.Delta);
                    accumulatedTokens += chunk.EstimatedTokens ?? 0;
                    
                    // Обновляем UI с новым текстом
                    if (_currentStreamingMessage is not null)
                    {
                        _currentStreamingMessage.Text = accumulatedText.ToString();
                        _currentStreamingMessage.EstimatedTokens = accumulatedTokens;
                    }
                }

                if (!string.IsNullOrEmpty(chunk.ProviderMessageId))
                {
                    providerMessageId = chunk.ProviderMessageId;
                }

                if (!string.IsNullOrEmpty(chunk.FinishReason))
                {
                    finishReason = chunk.FinishReason;
                }

                if (chunk.IsFinished)
                {
                    break;
                }
            }

            // Завершаем streaming
            _logger.LogInformation(
                "Streaming completed. SessionId={SessionId}, FinishReason={FinishReason}, ProviderMessageId={ProviderMessageId}, TotalTokens={TotalTokens}",
                _currentSession.Id,
                finishReason,
                providerMessageId,
                accumulatedTokens);

            // Обновляем сообщение в базе данных с финальным текстом
            if (assistantMessage is not null)
            {
                assistantMessage.Text = accumulatedText.ToString();
                assistantMessage.EstimatedTokens = accumulatedTokens;
                await _chatSessionStore.UpdateMessageAsync(assistantMessage);
            }

            await RefreshCurrentSessionAsync();

            CurrentDraftText = string.Empty;
            State = PageState.Data;
            SetWorkspaceState(ChatWorkspaceState.ResponseReady, "Потоковая передача завершена.");
            _statusBarViewModel.SetFooter("Потоковая передача завершена");
            _notificationCenterViewModel.Push("AI provider завершил потоковую передачу");
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Streaming was cancelled.");
            SetWorkspaceState(ChatWorkspaceState.Idle, "Потоковая передача отменена.");
            _statusBarViewModel.SetFooter("Потоковая передача отменена");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Streaming failed. SessionId={SessionId}", _currentSession!.Id);
            State = PageState.Error;
            ErrorText = exception.Message;
            SetWorkspaceState(ChatWorkspaceState.Error, "Потоковая передача завершилась ошибкой.", exception.Message);
            _statusBarViewModel.SetFooter("Ошибка потоковой передачи");
        }
        finally
        {
            // Очищаем ресурсы
            if (_streamingCancellationTokenSource is not null)
            {
                _streamingCancellationTokenSource.Dispose();
                _streamingCancellationTokenSource = null;
            }
            _currentStreamingMessage = null;
        }
    }
}


