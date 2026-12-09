using Microsoft.Extensions.Logging;
using NSubstitute;
using Viper.Areas.ReportBuilder.Jobs;
using Viper.Areas.ReportBuilder.Services;
using Viper.Areas.Scheduler.Models;

namespace Viper.test.ReportBuilder;

public sealed class ReportRunLogPurgeScheduledJobTests
{
    private static ScheduledJobContext Context() => new(ScheduledJobContext.SchedulerActor);

    [Fact]
    public async Task RunAsync_PurgesAtTheConfiguredRetention()
    {
        var maintenance = Substitute.For<IReportRunLogMaintenanceService>();
        maintenance.PurgeOldRunsAsync(Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns(7);
        var job = new ReportRunLogPurgeScheduledJob(maintenance, Substitute.For<ILogger<ReportRunLogPurgeScheduledJob>>());

        await job.RunAsync(Context(), CancellationToken.None);

        await maintenance.Received(1).PurgeOldRunsAsync(ReportLimits.RunLogRetentionDays, Arg.Any<CancellationToken>());
    }
}
