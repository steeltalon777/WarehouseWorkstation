namespace WarehouseAIWorkstation.Domain.Settings;

public sealed class SecretSettings
{
    public string HumanUserToken { get; set; } = string.Empty;

    public string AiApiKey { get; set; } = string.Empty;

    public string AiSyncUserToken { get; set; } = string.Empty;

    public string AiSyncDeviceToken { get; set; } = string.Empty;

    public string RootUserToken { get; set; } = string.Empty;

    public string DeviceToken { get; set; } = string.Empty;

    public SecretSettings Clone()
    {
        return new SecretSettings
        {
            HumanUserToken = HumanUserToken,
            AiApiKey = AiApiKey,
            AiSyncUserToken = AiSyncUserToken,
            AiSyncDeviceToken = AiSyncDeviceToken,
            RootUserToken = RootUserToken,
            DeviceToken = DeviceToken
        };
    }
}
