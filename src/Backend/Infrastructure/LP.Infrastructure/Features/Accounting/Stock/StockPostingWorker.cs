using LP.Application.Features.Accounting.Assets;
using LP.Application.Features.Accounting.Receivables;
using LP.Application.Features.Accounting.Stock;
using LP.Application.Features.ControlPlane.Tenants.Contracts;
using LP.Domain.Shared.Contracts.Common;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace LP.Infrastructure.Features.Accounting.Stock;

/// <summary>
/// Runs the posting queues for every active workspace on this stamp that has Accounting enabled: sales, settlements and new
/// stock occurrences enter the ledger without anyone pressing a button, and failed items retry once their cause is fixed. Depreciation
/// posts the same way once a month has ended.
/// </summary>
internal sealed partial class StockPostingWorker(
    IServiceScopeFactory scopes,
    TimeProvider clock,
    ILogger<StockPostingWorker> logger) : BackgroundService
{
    private const string Module = "accounting";

    // Module keys compare case-insensitively in memory, whatever form the resolver returns.
    internal static bool AccountingEnabled(IEnumerable<string> enabledModules)
    {
        return enabledModules.Contains(Module, StringComparer.OrdinalIgnoreCase);
    }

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

                var sender = scope.ServiceProvider.GetRequiredService<ISender>();
                var sources = await sender.Send(new ProcessSourcePostingsCommand(), ct).ConfigureAwait(false);

                if (sources.IsSuccess && sources.Data is { } source && (source.Posted > 0 || source.Failed > 0))
                {
                    LogSources(logger, tenantId, source.Posted, source.Failed);
                }

                var run = await sender.Send(new ProcessStockPostingsCommand(), ct).ConfigureAwait(false);

                if (run.IsSuccess && run.Data is { } summary && (summary.Received > 0 || summary.Failed > 0))
                {
                    LogRun(logger, tenantId, summary.Received, summary.Posted, summary.Ignored, summary.Failed, summary.Waiting);
                }

                var depreciation = await sender.Send(new ProcessDepreciationCommand(), ct).ConfigureAwait(false);

                if (depreciation.IsSuccess && depreciation.Data is { } months && (months.Posted > 0 || months.Failed > 0))
                {
                    LogDepreciation(logger, tenantId, months.Posted, months.Failed);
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

    [LoggerMessage(Level = LogLevel.Information, Message = "Workspace {TenantId} sales and settlements: {Posted} posted, {Failed} failed.")]
    private static partial void LogSources(ILogger logger, Guid tenantId, int posted, int failed);

    [LoggerMessage(Level = LogLevel.Information, Message = "Workspace {TenantId} depreciation: {Posted} month(s) posted, {Failed} set(s) of books failed.")]
    private static partial void LogDepreciation(ILogger logger, Guid tenantId, int posted, int failed);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Workspace {TenantId} stock postings could not run ({FailureType}).")]
    private static partial void LogTenantFailed(ILogger logger, Guid tenantId, string failureType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The stock posting sweep failed ({FailureType}).")]
    private static partial void LogSweepFailed(ILogger logger, string failureType);
}
