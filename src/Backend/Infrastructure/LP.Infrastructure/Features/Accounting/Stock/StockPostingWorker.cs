using LP.Application.Features.Accounting.Stock;
using LP.Application.Features.ControlPlane.Tenants.Contracts;
using LP.Domain.Shared.Contracts.Common;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace LP.Infrastructure.Features.Accounting.Stock;

/// <summary>
/// Runs the stock posting queue for every active workspace on this stamp that has Accounting enabled: new stock
/// occurrences enter the ledger without anyone pressing a button, and failed items retry once their cause is fixed.
/// </summary>
internal sealed partial class StockPostingWorker(
    IServiceScopeFactory scopes,
    TimeProvider clock,
    ILogger<StockPostingWorker> logger) : BackgroundService
{
    private const string Module = "accounting";

    // Tenant module assignments are stored as "Accounting"; module keys compare case-insensitively everywhere.
    internal static bool AccountingEnabled(IEnumerable<string> enabledModules)
        => enabledModules.Contains(Module, StringComparer.OrdinalIgnoreCase);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1), clock);
        // Disposing the timer ends an idle wait without throwing during shutdown.
        using var stopTimer = stoppingToken.Register(timer.Dispose);

        while (await timer.WaitForNextTickAsync(CancellationToken.None).ConfigureAwait(false)
            && !stoppingToken.IsCancellationRequested)
        {
            try
            {
                await SweepAsync(stoppingToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                LogSweepFailed(logger, exception.GetType().Name);
            }
        }
    }

    private async Task SweepAsync(CancellationToken ct)
    {
        IReadOnlyList<Guid> tenantIds;

        await using (var scope = scopes.CreateAsyncScope())
        {
            tenantIds = await scope.ServiceProvider.GetRequiredService<IHostedWorkspaceDirectory>()
                .ListActiveWorkspacesAsync(ct).ConfigureAwait(false);
        }

        foreach (var tenantId in tenantIds)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                scope.ServiceProvider.GetRequiredService<IWorkspaceTenantOverride>().TenantId = tenantId;
                var modules = await scope.ServiceProvider.GetRequiredService<ITenantModuleResolver>()
                    .GetEnabledModulesAsync(ct).ConfigureAwait(false);

                if (!AccountingEnabled(modules))
                {
                    continue;
                }

                var run = await scope.ServiceProvider.GetRequiredService<ISender>()
                    .Send(new ProcessStockPostingsCommand(), ct).ConfigureAwait(false);

                if (run.IsSuccess && run.Data is { } summary && (summary.Received > 0 || summary.Failed > 0))
                {
                    LogRun(logger, tenantId, summary.Received, summary.Posted, summary.Ignored, summary.Failed, summary.Waiting);
                }
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                // One workspace whose database is unreachable or not yet migrated must not hold back the others.
                LogTenantFailed(logger, tenantId, exception.GetType().Name);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Information,
        Message = "Workspace {TenantId} stock postings: {Received} received, {Posted} posted, {Ignored} ignored, {Failed} failed, {Waiting} waiting.")]
    private static partial void LogRun(ILogger logger, Guid tenantId, int received, int posted, int ignored, int failed, int waiting);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Workspace {TenantId} stock postings could not run ({FailureType}).")]
    private static partial void LogTenantFailed(ILogger logger, Guid tenantId, string failureType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The stock posting sweep failed ({FailureType}).")]
    private static partial void LogSweepFailed(ILogger logger, string failureType);
}
