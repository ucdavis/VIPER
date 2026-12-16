using Viper.Areas.ReportBuilder.Services;
using Viper.Areas.Scheduler.Models;
using Viper.Areas.Scheduler.Services;

namespace Viper.Areas.ReportBuilder.Jobs;

/// <summary>
/// Nightly purge of <c>report.report_runLog</c>: without it the table grows forever, and the
/// failures page's own query (filtered on <c>ran</c>, within <see cref="ReportLimits.MaxFailureDays"/>)
/// scans more of it on every call than it needs to.
/// </summary>
[ScheduledJob(id: "report-builder:run-log-purge", cron: "0 4 * * *")]
public sealed class ReportRunLogPurgeScheduledJob : IScheduledJob
{
    private readonly IReportRunLogMaintenanceService _maintenance;
    private readonly ILogger<ReportRunLogPurgeScheduledJob> _logger;

    public ReportRunLogPurgeScheduledJob(IReportRunLogMaintenanceService maintenance, ILogger<ReportRunLogPurgeScheduledJob> logger)
    {
        _maintenance = maintenance;
        _logger = logger;
    }

    public async Task RunAsync(ScheduledJobContext context, CancellationToken ct)
    {
        context.WriteLine($"Report run-log purge starting (retention={ReportLimits.RunLogRetentionDays}d, modBy={context.ModBy})");
        var purged = await _maintenance.PurgeOldRunsAsync(ReportLimits.RunLogRetentionDays, ct);
        context.WriteLine($"Purged {purged} run-log row(s) older than {ReportLimits.RunLogRetentionDays} days.");
        _logger.LogInformation(
            "Report run-log purge removed {Count} row(s) older than {Days} days", purged, ReportLimits.RunLogRetentionDays);
    }
}
