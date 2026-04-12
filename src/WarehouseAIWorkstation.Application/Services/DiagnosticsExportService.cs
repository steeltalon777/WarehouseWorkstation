using System.Text.Json;
using Serilog;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Domain.Contracts;
using WarehouseAIWorkstation.Domain.Storage;
using WarehouseAIWorkstation.Domain.Sync;
using WarehouseAIWorkstation.Shared.IO;

#pragma warning disable CS8601 // Possible null reference assignment

namespace WarehouseAIWorkstation.Application.Services;

/// <summary>
/// Implementation of IDiagnosticsExportService.
/// Exports diagnostics package for root users.
/// </summary>
public sealed class DiagnosticsExportService : IDiagnosticsExportService
{
    private readonly ISyncStateService _syncStateService;
    private readonly IBootstrapSnapshotService _bootstrapService;
    private readonly IToolLogRepository _toolLogRepo;
    private readonly IStorageDiagnostics _storageDiagnostics;
    private readonly ILogger _logger;

    public DiagnosticsExportService(
        ISyncStateService syncStateService,
        IBootstrapSnapshotService bootstrapService,
        IToolLogRepository toolLogRepo,
        IStorageDiagnostics storageDiagnostics,
        ILogger logger)
    {
        _syncStateService = syncStateService;
        _bootstrapService = bootstrapService;
        _toolLogRepo = toolLogRepo;
        _storageDiagnostics = storageDiagnostics;
        _logger = logger.ForContext<DiagnosticsExportService>();
    }

    public async Task<DiagnosticsExportResult> ExportAsync(string? outputPath = null, CancellationToken ct = default)
    {
        try
        {
            outputPath ??= Path.Combine(
                AppDataPaths.RootDirectory,
                $"diagnostics_{DateTime.UtcNow:yyyyMMdd_HHmmss}.json");

            var sections = new List<string>();
            var exportData = new Dictionary<string, object>();

            // 1. Sync metadata
            try
            {
                var globalState = await _syncStateService.GetGlobalStateAsync(ct);
                var datasetStates = await _syncStateService.GetAllDatasetStatesAsync(ct);
                exportData["sync"] = new
                {
                    GlobalState = globalState.ToString(),
                    Datasets = datasetStates.Select(d => new
                    {
                        d.DatasetKey,
                        State = d.State.ToString(),
                        d.LastAttemptAt,
                        d.LastSuccessAt,
                        d.LastErrorAt,
                        d.LastErrorMessage
                    })
                };
                sections.Add("sync");
            }
            catch (Exception ex)
            {
                exportData["sync_error"] = ex.Message;
                _logger.Warning(ex, "Failed to collect sync diagnostics.");
            }

            // 2. Bootstrap snapshot
            try
            {
                var bootstrap = await _bootstrapService.GetSnapshotAsync(ct);
                exportData["bootstrap"] = bootstrap != null ? new
                {
                    bootstrap.ServerTime,
                    bootstrap.ProtocolVersion,
                    bootstrap.DeviceContext,
                    RootIdentitySummary = bootstrap.RootIdentitySummary ?? (string?)null,
                    bootstrap.LastSyncTimestamp,
                    LastSyncStatus = bootstrap.LastSyncStatus ?? "never"
                } : null;
                sections.Add("bootstrap");
            }
            catch (Exception ex)
            {
                exportData["bootstrap_error"] = ex.Message;
                _logger.Warning(ex, "Failed to collect bootstrap diagnostics.");
            }

            // 3. Storage state
            try
            {
                var storageState = await _storageDiagnostics.GetStorageStateAsync(ct);
                var schemaVersion = await _storageDiagnostics.GetCurrentSchemaAsync(ct);
                var migrationHistory = await _storageDiagnostics.GetMigrationHistoryAsync(ct);
                exportData["storage"] = new
                {
                    State = storageState.ToString(),
                    SchemaVersion = schemaVersion?.Version,
                    SchemaAppliedAt = schemaVersion?.AppliedAt,
                    MigrationHistory = migrationHistory.Select(m => new
                    {
                        m.Version,
                        m.Name,
                        m.AppliedAt,
                        m.Success,
                        m.ErrorMessage
                    })
                };
                sections.Add("storage");
            }
            catch (Exception ex)
            {
                exportData["storage_error"] = ex.Message;
                _logger.Warning(ex, "Failed to collect storage diagnostics.");
            }

            // 4. Recent tool log summary (last 50 entries)
            try
            {
                var recentLogs = await _toolLogRepo.GetRecentEntriesAsync(50, ct);
                exportData["tool_log_summary"] = recentLogs.Select(l => new
                {
                    l.ToolName,
                    Status = l.Status.ToString(),
                    l.Summary,
                    l.ErrorMessage,
                    l.LatencyMs,
                    l.ExecutedAt
                });
                sections.Add("tool_log");
            }
            catch (Exception ex)
            {
                exportData["tool_log_error"] = ex.Message;
                _logger.Warning(ex, "Failed to collect tool log diagnostics.");
            }

            // 5. Settings summary (non-secret only)
            try
            {
                exportData["settings_summary"] = new
                {
                    AppDataPath = AppDataPaths.RootDirectory,
                    DatabasePath = Path.Combine(AppDataPaths.RootDirectory, "warehouse.db"),
                    LogsPath = AppDataPaths.LogsDirectory
                    // No secrets included
                };
                sections.Add("settings");
            }
            catch (Exception ex)
            {
                exportData["settings_error"] = ex.Message;
                _logger.Warning(ex, "Failed to collect settings summary.");
            }

            // Write export file
            var json = JsonSerializer.Serialize(exportData, new JsonSerializerOptions
            {
                WriteIndented = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });

            await File.WriteAllTextAsync(outputPath, json, ct);

            _logger.Information("Diagnostics exported to {Path}. Sections: {Sections}.", outputPath, string.Join(", ", sections));
            return DiagnosticsExportResult.Ok(outputPath, sections);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to export diagnostics.");
            return DiagnosticsExportResult.Fail(ex.Message);
        }
    }
}
