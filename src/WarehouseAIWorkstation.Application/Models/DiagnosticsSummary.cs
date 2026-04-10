using WarehouseAIWorkstation.Integrations.AI.Models;
using WarehouseAIWorkstation.Integrations.Sync.Models;

namespace WarehouseAIWorkstation.Application.Models;

public sealed class DiagnosticsSummary
{
    public SyncCheckResult? SyncHealth { get; set; }

    public SyncCheckResult? SyncReady { get; set; }

    public AiProviderCheckResult? AiProvider { get; set; }

    public SyncAuthIdentityResult? AiIdentity { get; set; }
}
