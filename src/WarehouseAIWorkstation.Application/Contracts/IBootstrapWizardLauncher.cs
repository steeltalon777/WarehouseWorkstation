namespace WarehouseAIWorkstation.Application.Contracts;

public interface IBootstrapWizardLauncher
{
    Task<bool> LaunchAsync(bool isReBootstrap, CancellationToken ct = default);
}
