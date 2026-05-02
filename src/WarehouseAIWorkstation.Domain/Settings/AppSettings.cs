using WarehouseAIWorkstation.Domain.Bootstrap;
using WarehouseAIWorkstation.Domain.Users;

namespace WarehouseAIWorkstation.Domain.Settings;

public sealed class AppSettings
{
    public string SyncBaseUrl { get; set; } = "https://sync.local";

    public int RequestTimeoutSeconds { get; set; } = 30;

    public string AiProviderType { get; set; } = "OpenAI-Compatible";

    public string AiBaseUrl { get; set; } = "https://api.local";

    public string AiModel { get; set; } = "gpt-4.1";

    public double AiTemperature { get; set; } = 0.2;

    public int AiMaxTokens { get; set; } = 4096;

    public int AiMaxSteps { get; set; } = 10;

    public int AiMaxToolCalls { get; set; } = 8;

    public int MaxToolCallsPerRequest { get; set; } = 8;

    public int MaxPagesToRead { get; set; } = 25;

    public bool EnableAttachments { get; set; } = true;

    public bool EnableImageAnalysis { get; set; } = true;

    public bool EnableOperationSuggestions { get; set; }

    public bool EnableDraftSuggestions { get; set; } = true;

    public int DefaultContextWindowTokens { get; set; } = 128000;

    public int ContextWarningThresholdPercent { get; set; } = 75;

    public int ContextCriticalThresholdPercent { get; set; } = 90;

    public bool EnableTimeContextInjection { get; set; } = true;

    public string TimeZoneId { get; set; } = TimeZoneInfo.Local.Id;

    public string TimestampFormat { get; set; } = "[dd.MM.yyyy | dddd | HH:mm]";

    public string PreferredPdfHandlingMode { get; set; } = "Hybrid";

    public bool EnableVisionRouting { get; set; } = true;

    public bool AiEnableStreaming { get; set; } = false;

    public BootstrapState BootstrapState { get; set; } = BootstrapState.NotCompleted;

    public DateTimeOffset? BootstrapCompletedAt { get; set; }

    public string? BootstrapRootUserIdentity { get; set; }

    public int BootstrapProtocolVersion { get; set; } = 1;

    /// <summary>
    /// Local user profiles stored on this workstation.
    /// </summary>
    public List<LocalUser> LocalUsers { get; set; } = new();

    /// <summary>
    /// Local user bindings (sync token metadata) — encrypted tokens stored in secret store.
    /// </summary>
    public List<LocalUserBinding> LocalUserBindings { get; set; } = new();

    public static AppSettings CreateDefault() => new();

    public AppSettings Clone()
    {
        return new AppSettings
        {
            SyncBaseUrl = SyncBaseUrl,
            RequestTimeoutSeconds = RequestTimeoutSeconds,
            AiProviderType = AiProviderType,
            AiBaseUrl = AiBaseUrl,
            AiModel = AiModel,
            AiTemperature = AiTemperature,
            AiMaxTokens = AiMaxTokens,
            AiMaxSteps = AiMaxSteps,
            AiMaxToolCalls = AiMaxToolCalls,
            MaxToolCallsPerRequest = MaxToolCallsPerRequest,
            MaxPagesToRead = MaxPagesToRead,
            EnableAttachments = EnableAttachments,
            EnableImageAnalysis = EnableImageAnalysis,
            EnableOperationSuggestions = EnableOperationSuggestions,
            EnableDraftSuggestions = EnableDraftSuggestions,
            DefaultContextWindowTokens = DefaultContextWindowTokens,
            ContextWarningThresholdPercent = ContextWarningThresholdPercent,
            ContextCriticalThresholdPercent = ContextCriticalThresholdPercent,
            EnableTimeContextInjection = EnableTimeContextInjection,
            TimeZoneId = TimeZoneId,
            TimestampFormat = TimestampFormat,
            PreferredPdfHandlingMode = PreferredPdfHandlingMode,
            EnableVisionRouting = EnableVisionRouting,
            AiEnableStreaming = AiEnableStreaming,
            BootstrapState = BootstrapState,
            BootstrapCompletedAt = BootstrapCompletedAt,
            BootstrapRootUserIdentity = BootstrapRootUserIdentity,
            BootstrapProtocolVersion = BootstrapProtocolVersion,
            LocalUsers = LocalUsers.Select(u => u.Clone()).ToList(),
            LocalUserBindings = LocalUserBindings.Select(b => b.Clone()).ToList()
        };
    }
}
