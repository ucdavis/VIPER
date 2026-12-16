using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Viper.Areas.ReportBuilder;
using Viper.Areas.ReportBuilder.Models.Entities;
using Viper.Areas.ReportBuilder.Services;

namespace Viper.test.ReportBuilder;

/// <summary>
/// Runs the real purge against SQLite, which (unlike the in-memory provider the other
/// ReportBuilder tests use) supports <c>ExecuteDeleteAsync</c>, so this is the only place the
/// production bulk-delete path itself is exercised.
/// </summary>
public sealed class ReportRunLogMaintenanceServiceTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 12, 9, 9, 0, 0, TimeSpan.Zero);

    private readonly SqliteConnection _connection;
    private readonly ReportBuilderDbContext _context;
    private readonly ReportRunLogMaintenanceService _service;

    public ReportRunLogMaintenanceServiceTests()
    {
        _connection = new SqliteConnection("Filename=:memory:");
        _connection.Open();
        var options = new DbContextOptionsBuilder<ReportBuilderDbContext>().UseSqlite(_connection).Options;
        using (var create = new ReportBuilderDbContext(options))
        {
            create.Database.EnsureCreated();
        }
        _context = new ReportBuilderDbContext(options);
        _service = new ReportRunLogMaintenanceService(_context, new FixedClock());
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;

        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }

    private static ReportRunLog Run(int id, DateTime ranOn) => new() { Id = id, ReportId = 1, RanOn = ranOn };

    [Fact]
    public async Task PurgeOldRunsAsync_RemovesOnlyRowsOlderThanRetention()
    {
        DateTime cutoff = Now.DateTime.Date.AddDays(-ReportLimits.RunLogRetentionDays);
        _context.ReportRunLog.AddRange(
            Run(1, cutoff.AddDays(-1)),
            Run(2, cutoff),
            Run(3, cutoff.AddDays(1)));
        await _context.SaveChangesAsync(Ct);

        int purged = await _service.PurgeOldRunsAsync(ReportLimits.RunLogRetentionDays, Ct);

        Assert.Equal(1, purged);
        int[] remainingIds = [.. _context.ReportRunLog.AsNoTracking().OrderBy(r => r.Id).Select(r => r.Id)];
        Assert.Equal([2, 3], remainingIds);
    }
}
