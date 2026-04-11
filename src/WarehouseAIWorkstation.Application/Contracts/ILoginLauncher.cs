namespace WarehouseAIWorkstation.Application.Contracts;

public interface ILoginLauncher
{
    /// <summary>
    /// Shows the login window. Returns true if login was successful.
    /// </summary>
    Task<bool> LaunchAsync(CancellationToken ct = default);
}
