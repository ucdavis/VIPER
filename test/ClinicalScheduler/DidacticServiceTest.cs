using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using Viper.Areas.ClinicalScheduler.Models.DTOs.Requests;
using Viper.Areas.ClinicalScheduler.Services;
using Viper.Classes.SQLContext;
using Viper.Models.ClinicalScheduler;

namespace Viper.test.ClinicalScheduler
{
    /// <summary>
    /// Didactic dates and options of a grad year (ported from ColdFusion manage/inc_yearSettings).
    /// </summary>
    public sealed class DidacticServiceTest : IDisposable
    {
        private const int Year = 2027;
        private const string Manager = "mgr1";
        private readonly ClinicalSchedulerContext _context = new(new DbContextOptionsBuilder<ClinicalSchedulerContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options);
        private readonly DidacticService _service;

        public DidacticServiceTest()
        {
            _service = new DidacticService(_context, new ScheduleAuditService(_context, NullLogger<ScheduleAuditService>.Instance));
            _context.WeekGradYears.AddRange(
                new WeekGradYear { WeekId = 1, GradYear = Year, WeekNum = 1 },
                new WeekGradYear { WeekId = 2, GradYear = Year, WeekNum = 2 },
                new WeekGradYear { WeekId = 9, GradYear = Year - 1, WeekNum = 1 });
            _context.PrimaryEmphases.Add(new PrimaryEmphasis { PrimaryEmphasisId = 1, Name = "Equine", EmphasisType = "LA", Abbreviation = "EQ" });
            _context.ClinicalEmphases.Add(new ClinicalEmphasis { ClinicalEmphasisId = 3, Name = "Large Animal" });
            _context.Didactics.AddRange(
                new Didactic { DidacticId = 10, Name = "Retired", GradYear = Year, StartWeekId = 1, EndWeekId = 2, DidacticType = "SE", Requires = "", RequiresPrimaryEmphasis = "", Active = false },
                new Didactic { DidacticId = 11, Name = "Last year", GradYear = Year - 1, StartWeekId = 9, EndWeekId = 9, DidacticType = "B" });
            _context.StudentDidactics.Add(new StudentDidactic { Id = 1, DidacticId = 10 });
            _context.SaveChanges();
        }

        public void Dispose() => _context.Dispose();

        private static SaveDidacticRequest Request(Action<SaveDidacticRequest>? change = null)
        {
            var request = new SaveDidacticRequest { Name = " Equine Block ", CourseNum = "433A", DidacticType = "B", NumWeeks = 2, StartWeekId = 1, EndWeekId = 2, Requires = "LA", RequiresPrimaryEmphasis = "EQ", ForcesClinicalEmphasisId = 3 };
            change?.Invoke(request);
            return request;
        }

        [Fact]
        public async Task AddedDidactic_IsActive_Listed_AndAudited()
        {
            var ct = TestContext.Current.CancellationToken;

            var added = await _service.SaveDidacticAsync(Year, null, Request(), Manager, ct);
            var listed = await _service.GetDidacticsAsync(Year, ct);

            Assert.Equal(("Equine Block", "LA", "EQ", 3), (added!.Name, added.Requires, added.RequiresPrimaryEmphasis, added.ForcesClinicalEmphasisId!.Value));
            Assert.Equal([("Equine Block", 0), ("Retired", 1)], listed.Select(d => (d.Name, d.StudentCount)));
            Assert.True((await _context.Didactics.AsNoTracking().SingleAsync(d => d.DidacticId == added.DidacticId, ct)).Active);
            var audit = await _context.AdminAudits.AsNoTracking().SingleAsync(ct);
            Assert.Equal(("didactics", (int?)Year, Manager, "Added didactic Equine Block for 2027, weeks 1 - 2."), (audit.Area, audit.GradYear, audit.ModifiedBy, audit.Message));
        }

        [Fact]
        public async Task EditingADidactic_KeepsItInactive_AndClearsBlankRequirements()
        {
            var ct = TestContext.Current.CancellationToken;

            var edited = await _service.SaveDidacticAsync(Year, 10, Request(r => { r.Requires = ""; r.RequiresPrimaryEmphasis = " "; }), Manager, ct);
            var otherYear = await _service.SaveDidacticAsync(Year, 11, Request(), Manager, ct);

            Assert.Equal((null, null), (edited!.Requires, edited.RequiresPrimaryEmphasis));
            Assert.Null(otherYear);
            var saved = await _context.Didactics.AsNoTracking().SingleAsync(d => d.DidacticId == 10, ct);
            Assert.False(saved.Active);
            Assert.Null(saved.Requires);
        }

        public static TheoryData<string> InvalidRequests => ["other year's week", "end before start", "type", "emphasis", "clinical emphasis"];

        [Theory]
        [MemberData(nameof(InvalidRequests))]
        public async Task SaveDidactic_RefusesInvalidOptions(string problem)
        {
            var ct = TestContext.Current.CancellationToken;
            var request = Request(r =>
            {
                switch (problem)
                {
                    case "other year's week": r.StartWeekId = 9; break;
                    case "end before start": (r.StartWeekId, r.EndWeekId) = (2, 1); break;
                    case "type": r.Requires = "XX"; break;
                    case "emphasis": r.RequiresPrimaryEmphasis = "XXX"; break;
                    default: r.ForcesClinicalEmphasisId = 99; break;
                }
            });

            await Assert.ThrowsAsync<InvalidOperationException>(() => _service.SaveDidacticAsync(Year, 10, request, Manager, ct));

            Assert.Equal("Retired", (await _context.Didactics.AsNoTracking().SingleAsync(d => d.DidacticId == 10, ct)).Name);
        }

        [Fact]
        public async Task ADidacticStudentsChose_CannotBeDeleted()
        {
            var ct = TestContext.Current.CancellationToken;
            var unused = await _service.SaveDidacticAsync(Year, null, Request(), Manager, ct);

            await Assert.ThrowsAsync<InvalidOperationException>(() => _service.DeleteDidacticAsync(Year, 10, Manager, ct));

            Assert.True(await _service.DeleteDidacticAsync(Year, unused!.DidacticId, Manager, ct));
            Assert.False(await _service.DeleteDidacticAsync(Year, 11, Manager, ct));
            Assert.Equal(["Retired"], (await _service.GetDidacticsAsync(Year, ct)).Select(d => d.Name));
        }
    }
}
