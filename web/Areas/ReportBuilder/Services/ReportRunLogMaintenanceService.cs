using Microsoft.EntityFrameworkCore;

namespace Viper.Areas.ReportBuilder.Services;

/// <summary>Housekeeping for the run log: nothing else trims <c>report.report_runLog</c>.</summary>
public interface IReportRunLogMaintenanceService
{
    /// <summary>Deletes run-log rows older than <paramref name="retentionDays"/>. Returns the count removed.</summary>
    Task<int> PurgeOldRunsAsync(int retentionDays, CancellationToken ct);
}

public sealed class ReportRunLogMaintenanceService : IReportRunLogMaintenanceService
{
    private readonly ReportBuilderDbContext _context;
    private readonly TimeProvider _clock;

    public ReportRunLogMaintenanceService(ReportBuilderDbContext context, TimeProvider? clock = null)
    {
        _context = context;
        _clock = clock ?? TimeProvider.System;
    }

    public async Task<int> PurgeOldRunsAsync(int retentionDays, CancellationToken ct)
    {
        DateTime cutoff = _clock.GetLocalNow().DateTime.Date.AddDays(-retentionDays);
        return await _context.ReportRunLog
            .Where(log => log.RanOn != null && log.RanOn < cutoff)
            .ExecuteDeleteAsync(ct);
    }
}
