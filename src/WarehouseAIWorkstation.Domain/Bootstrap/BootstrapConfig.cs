using WarehouseAIWorkstation.Domain.Settings;

namespace WarehouseAIWorkstation.Domain.Bootstrap;

public sealed class BootstrapConfig
{
    public BootstrapState State { get; set; } = BootstrapState.NotCompleted;

    public string SyncServerUrl { get; set; } = string.Empty;

    public DateTimeOffset? CompletedAt { get; set; }

    public string? RootUserIdentity { get; set; }

    public int ProtocolVersion { get; set; } = 1;

    public static BootstrapConfig CreateNotCompleted() => new()
    {
        State = BootstrapState.NotCompleted
    };

    public BootstrapConfig MarkCompleted(string syncServerUrl, string? rootUserIdentity)
    {
        return new BootstrapConfig
        {
            State = BootstrapState.Completed,
            SyncServerUrl = syncServerUrl,
            CompletedAt = DateTimeOffset.UtcNow,
            RootUserIdentity = rootUserIdentity,
            ProtocolVersion = ProtocolVersion
        };
    }

    public bool IsCompleted => State == BootstrapState.Completed;

    public static BootstrapConfig FromSettings(AppSettings settings)
    {
        return new BootstrapConfig
        {
            State = settings.BootstrapState,
            SyncServerUrl = settings.SyncBaseUrl,
            CompletedAt = settings.BootstrapCompletedAt,
            RootUserIdentity = settings.BootstrapRootUserIdentity,
            ProtocolVersion = settings.BootstrapProtocolVersion
        };
    }

    public void ApplyTo(AppSettings settings)
    {
        settings.SyncBaseUrl = SyncServerUrl;
        settings.BootstrapState = State;
        settings.BootstrapCompletedAt = CompletedAt;
        settings.BootstrapRootUserIdentity = RootUserIdentity;
        settings.BootstrapProtocolVersion = ProtocolVersion;
    }
}
