namespace WarehouseAIWorkstation.Shared.IO;

public static class AppDataPaths
{
    public static string RootDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "WarehouseAIWorkstation");

    public static string SettingsFilePath => Path.Combine(RootDirectory, "settings.json");

    public static string SecretsFilePath => Path.Combine(RootDirectory, "secrets.dat");

    public static string LogsDirectory => Path.Combine(RootDirectory, "logs");
}
