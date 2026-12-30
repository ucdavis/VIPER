using System.ComponentModel.DataAnnotations;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Viper.Areas.ClinicalScheduler.Models.DTOs.Requests;
using Viper.Areas.ClinicalScheduler.Services;
using Viper.Classes.SQLContext;
using Viper.Models.ClinicalScheduler;
using Baseinfo = Viper.Models.Courses.Baseinfo;
using Terminfo = Viper.Models.Courses.Terminfo;

namespace Viper.test.ClinicalScheduler
{
    /// <summary>
    /// Year settings, the grad year rollover (ported from ColdFusion processForms.rollover) and week edits.
    /// </summary>
    public sealed class YearSettingsServiceTest : IDisposable
    {
        private const int CurrentYear = 2026;
        private const int NextYear = 2027;
        // The last week of 2026, shared into 2027 as its first week (the overlap)
        private static readonly DateTime OverlapStart = new(2026, 4, 27, 0, 0, 0, DateTimeKind.Local);

        private readonly DbContextOptions<ClinicalSchedulerContext> _options = new DbContextOptionsBuilder<ClinicalSchedulerContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        private readonly ClinicalSchedulerContext _context;
        private readonly CoursesContext _courses;
        private readonly YearSettingsService _service;

        public YearSettingsServiceTest()
        {
            _context = new ClinicalSchedulerContext(_options);
            _courses = new CoursesContext(new DbContextOptionsBuilder<CoursesContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options);
            _service = new YearSettingsService(_context, _courses);
            Seed(_context);

            _courses.Terminfos.Add(new Terminfo
            {
                TermCode = "202604",
                TermTermType = "S",
                TermStartDate = new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Local),
                TermEndDate = new DateTime(2026, 6, 30, 0, 0, 0, DateTimeKind.Local),
                TermAcademicYear = "2025",
                TermDesc = "Spring 2026",
                TermCollCode = "VM",
            });
            _courses.SaveChanges();
        }

        private static void Seed(ClinicalSchedulerContext context)
        {
            context.Statuses.Add(new Status
            {
                GradYear = CurrentYear,
                OpenDate = new DateTime(2025, 1, 10, 0, 0, 0, DateTimeKind.Local),
                CloseDate = new DateTime(2025, 2, 10, 0, 0, 0, DateTimeKind.Local),
                NumWeeks = 52,
                ExtRequestOpen = new DateTime(2025, 3, 1, 0, 0, 0, DateTimeKind.Local),
                ExtRequestDeadline = new DateTime(2025, 4, 1, 0, 0, 0, DateTimeKind.Local),
                ExtRequestReopen = new DateTime(2025, 5, 1, 0, 0, 0, DateTimeKind.Local),
                SAStreamCrn = "12345",
                DefaultGradYear = true,
                DefaultSelectionYear = true,
                PublishSchedule = true,
            });
            var overlap = new Week { WeekId = 10, DateStart = OverlapStart, DateEnd = OverlapStart.AddDays(6), TermCode = 202602, StartWeek = true };
            context.Weeks.Add(overlap);
            context.WeekGradYears.Add(new WeekGradYear { WeekId = 10, GradYear = CurrentYear, WeekNum = 52 });
            context.Didactics.Add(new Didactic { Name = "Block A", GradYear = CurrentYear, StartWeekId = 10, EndWeekId = 10, Requires = "", DidacticType = "B" });
            context.Didactics.Add(new Didactic { Name = "Retired", GradYear = CurrentYear, StartWeekId = 10, EndWeekId = 10, Active = false });
            context.Services.Add(new Service { ServiceId = 1, ServiceName = "Surgery", Active = true, MinStudents = 2, MaxStudents = 6 });
            context.Services.Add(new Service { ServiceId = 2, ServiceName = "Retired", Active = false });
            context.Rotations.Add(new Rotation { RotId = 100, ServiceId = 1, Name = "Surgery A", Abbreviation = "SA", SubjectCode = "VET", CourseNumber = "1", Active = true });
            context.Rotations.Add(new Rotation { RotId = 200, ServiceId = 2, Name = "Old", Abbreviation = "O", SubjectCode = "VET", CourseNumber = "2", Active = true });
            // Rotation 100 already has a pref for the overlap week; rollover must not duplicate it.
            context.RotationWeeklyPrefs.Add(new RotationWeeklyPref { RotId = 100, WeekId = 10, MinStudents = 1, MaxStudents = 1, ModifiedBy = "x", ModifiedDate = OverlapStart });
            context.SaveChanges();
        }

        public void Dispose()
        {
            _context.Dispose();
            _courses.Dispose();
        }

        private static RolloverRequest Rollover(int year, DateTime start, int weeks) =>
            new() { NewGradYear = year, StartDate = start, EndDate = start.AddDays(7d * (weeks - 1)) };

        [Fact]
        public async Task Rollover_CreatesTheNextYear_ReusingTheOverlapWeek()
        {
            var ct = TestContext.Current.CancellationToken;

            var result = await _service.RolloverAsync(Rollover(NextYear, OverlapStart, 3), "mgr1", ct);

            Assert.Equal((2, 1, 2, 2), (result.WeeksCreated, result.WeeksReused, result.DidacticsCopied, result.WeeklyPrefsCreated));

            var status = await _context.Statuses.AsNoTracking().SingleAsync(s => s.GradYear == NextYear, ct);
            Assert.Equal(new DateTime(2026, 1, 10, 0, 0, 0, DateTimeKind.Local), status.OpenDate);
            Assert.False(status.DefaultGradYear || status.DefaultSelectionYear || status.PublishSchedule);
            Assert.Equal(string.Empty, status.SAStreamCrn);

            var weeks = await _context.WeekGradYears.AsNoTracking().Where(wg => wg.GradYear == NextYear).Include(wg => wg.Week)
                .OrderBy(wg => wg.WeekNum).ToListAsync(ct);
            Assert.Equal([1, 2, 3], weeks.Select(w => w.WeekNum));
            Assert.Equal(10, weeks[0].WeekId);
            Assert.Equal([false, true], weeks.Skip(1).Select(w => w.Week.StartWeek));
            Assert.All(weeks.Skip(1), w => Assert.Equal(202604, w.Week.TermCode));

            var didactic = await _context.Didactics.AsNoTracking().SingleAsync(d => d.GradYear == NextYear && d.Name == "Block A", ct);
            Assert.False((await _context.Didactics.AsNoTracking().SingleAsync(d => d.GradYear == NextYear && d.Name == "Retired", ct)).Active);
            Assert.Equal((10, 10, null, true), (didactic.StartWeekId, didactic.EndWeekId, didactic.Requires, didactic.Active));

            var prefs = await _context.RotationWeeklyPrefs.AsNoTracking().Where(p => p.RotId == 100).ToListAsync(ct);
            Assert.Equal(3, prefs.Count);
            Assert.All(prefs.Where(p => p.WeekId != 10), p => Assert.Equal((2, 6, "letter", "mgr1"), (p.MinStudents, p.MaxStudents, p.GradeMode, p.ModifiedBy)));
            Assert.False(await _context.RotationWeeklyPrefs.AnyAsync(p => p.RotId == 200, ct));
        }

        [Fact]
        public async Task OldYears_LoadWithTheirBlankSettings()
        {
            var ct = TestContext.Current.CancellationToken;
            _context.Statuses.Add(new Status { GradYear = 2011, OpenDate = OverlapStart, CloseDate = OverlapStart, NumWeeks = 48 });
            _context.Weeks.Add(new Week { WeekId = 5, DateStart = OverlapStart, DateEnd = OverlapStart.AddDays(6) });
            _context.WeekGradYears.Add(new WeekGradYear { WeekId = 5, GradYear = 2011, WeekNum = 1 });
            await _context.SaveChangesAsync(ct);

            var year = (await _service.GetYearsAsync(ct)).Single(y => y.GradYear == 2011);
            var week = Assert.Single(await _service.GetWeeksAsync(2011, ct));

            Assert.Equal((null, null, null), (year.ExtRequestOpen, year.SAStreamCrn, year.LAStreamCrn));
            Assert.False(week.StartWeek || week.ForcedVacation);
        }

        [Fact]
        public async Task Expected_ReadsTheFallCrnsTwoYearsBefore_AndCountsTheWeeks()
        {
            var ct = TestContext.Current.CancellationToken;
            _courses.Baseinfos.AddRange(
                Section("202409", "433A", "001", "90474"),
                Section("202409", "433A", "002", "90999"),
                Section("202509", "433A", "001", "90475"),
                Section("202509", "434A", "001", "90477"));
            await _courses.SaveChangesAsync(ct);

            var current = await _service.GetExpectedAsync(CurrentYear, ct);
            var next = await _service.GetExpectedAsync(NextYear, ct);

            Assert.Equal(("90474", null, 1), (current.SAStreamCrn, current.LAStreamCrn, current.NumWeeks));
            Assert.Equal(("90475", "90477", null), (next.SAStreamCrn, next.LAStreamCrn, next.NumWeeks));
        }

        private static Baseinfo Section(string term, string course, string seq, string crn) => new()
        {
            BaseinfoPkey = term + crn,
            BaseinfoTermCode = term,
            BaseinfoCrn = crn,
            BaseinfoSubjCode = "VET",
            BaseinfoCrseNumb = course,
            BaseinfoSeqNumb = seq,
            BaseinfoTitle = "Stream",
            BaseinfoUnitType = "F",
            BaseinfoCollCode = "VM",
            BaseinfoDeptCode = "VM",
            BaseinfoXlistFlag = "",
            BaseinfoXlistGroup = "",
        };

        [Fact]
        public void RolloverRequest_RejectsDatesOutsideTheSupportedRange()
        {
            var request = Rollover(NextYear, new DateTime(9999, 12, 1, 0, 0, 0, DateTimeKind.Local), 1);
            var results = new List<ValidationResult>();
            Validator.TryValidateObject(request, new ValidationContext(request), results, validateAllProperties: true);
            Assert.Contains(results, r => r.ErrorMessage == "Choose dates between 2000 and 2100.");
        }

        [Fact]
        public async Task Rollover_OnlyCreatesTheYearAfterTheLatest()
        {
            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                _service.RolloverAsync(Rollover(CurrentYear, OverlapStart, 1), "mgr1", TestContext.Current.CancellationToken));
            Assert.Contains("2027", ex.Message);
        }

        [Fact]
        public async Task Rollover_NamesServicesWithoutStudentLimits()
        {
            var ct = TestContext.Current.CancellationToken;
            (await _context.Services.SingleAsync(s => s.ServiceId == 1, ct)).MaxStudents = null;
            await _context.SaveChangesAsync(ct);

            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                _service.RolloverAsync(Rollover(NextYear, OverlapStart, 2), "mgr1", ct));

            Assert.Contains("Surgery", ex.Message);
            Assert.False(await _context.Statuses.AnyAsync(s => s.GradYear == NextYear, ct));
        }

        [Fact]
        public async Task Rollover_RejectsAStartDateInsideAnExistingWeek()
        {
            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                _service.RolloverAsync(Rollover(NextYear, OverlapStart.AddDays(1), 2), "mgr1", TestContext.Current.CancellationToken));
            Assert.Contains("not the start of an existing week", ex.Message);
        }

        [Fact]
        public async Task Rollover_FailingOnTheLastSave_LeavesNothingBehind()
        {
            var ct = TestContext.Current.CancellationToken;
            // SQLite supports transactions, unlike the in-memory provider
            await using var connection = new SqliteConnection("Filename=:memory:");
            await connection.OpenAsync(ct);
            var options = new DbContextOptionsBuilder<ClinicalSchedulerContext>().UseSqlite(connection).Options;
            await using (var setup = new ClinicalSchedulerContext(options))
            {
                await setup.Database.EnsureCreatedAsync(ct);
                Seed(setup);
                // The preferences are in the last save, after the year and its weeks are written
                await setup.Database.ExecuteSqlRawAsync(
                    "CREATE TRIGGER FailPrefs BEFORE INSERT ON RotationWeeklyPref BEGIN SELECT RAISE(ABORT, 'test failure'); END", ct);
            }

            await using (var context = new ClinicalSchedulerContext(options))
            {
                await Assert.ThrowsAsync<DbUpdateException>(() =>
                    new YearSettingsService(context, _courses).RolloverAsync(Rollover(NextYear, OverlapStart, 3), "mgr1", ct));
            }

            await using var check = new ClinicalSchedulerContext(options);
            Assert.Equal(CurrentYear, (await check.Statuses.SingleAsync(ct)).GradYear);
            Assert.Equal(202602, (await check.Weeks.SingleAsync(ct)).TermCode);
            Assert.Equal(CurrentYear, (await check.WeekGradYears.SingleAsync(ct)).GradYear);
            Assert.Equal([CurrentYear, CurrentYear], await check.Didactics.Select(d => d.GradYear).ToListAsync(ct));
            Assert.Equal(1, (await check.RotationWeeklyPrefs.SingleAsync(ct)).MinStudents);
        }

        [Fact]
        public async Task UpdateYear_MakingADefault_ClearsItOnOtherYears()
        {
            var ct = TestContext.Current.CancellationToken;
            await _service.RolloverAsync(Rollover(NextYear, OverlapStart, 1), "mgr1", ct);

            var request = DefaultYearRequest();
            var updated = await _service.UpdateYearAsync(NextYear, request, ct);

            Assert.NotNull(updated);
            Assert.Equal("54321", updated.SAStreamCrn);
            var current = await _context.Statuses.AsNoTracking().SingleAsync(s => s.GradYear == CurrentYear, ct);
            Assert.False(current.DefaultGradYear);
            Assert.True(current.DefaultSelectionYear);

            // The only default grad year can be moved but not cleared
            request.DefaultGradYear = false;
            await Assert.ThrowsAsync<InvalidOperationException>(() => _service.UpdateYearAsync(NextYear, request, ct));
        }

        private static UpdateYearSettingsRequest DefaultYearRequest() =>
            new()
            {
                OpenDate = OverlapStart,
                CloseDate = OverlapStart.AddDays(30),
                NumWeeks = 52,
                SAStreamCrn = " 54321 ",
                ExtRequestOpen = OverlapStart,
                ExtRequestDeadline = OverlapStart.AddDays(10),
                ExtRequestReopen = OverlapStart.AddDays(20),
                DefaultGradYear = true,
            };

        [Fact]
        public async Task UpdateYear_BlankReopenDate_IsSavedAndRolledOver()
        {
            var ct = TestContext.Current.CancellationToken;
            var request = DefaultYearRequest();
            request.DefaultSelectionYear = true;
            request.SAStreamCrn = "54321";
            request.ExtRequestReopen = null;
            Assert.True(Validator.TryValidateObject(request, new ValidationContext(request), null, validateAllProperties: true));

            await _service.UpdateYearAsync(CurrentYear, request, ct);
            await _service.RolloverAsync(Rollover(NextYear, OverlapStart, 2), "mgr1", ct);

            var years = await _context.Statuses.AsNoTracking().ToListAsync(ct);
            Assert.Equal(2, years.Count);
            Assert.All(years, y => Assert.Null(y.ExtRequestReopen));
        }

        [Fact]
        public async Task UpdateYear_WhenAnotherRequestMovedTheDefault_IsRejected()
        {
            var ct = TestContext.Current.CancellationToken;
            _context.Statuses.AddRange(new Status { GradYear = NextYear }, new Status { GradYear = NextYear + 1 });
            await _context.SaveChangesAsync(ct);
            await using (var other = new ClinicalSchedulerContext(_options))
            {
                await new YearSettingsService(other, _courses).UpdateYearAsync(NextYear, DefaultYearRequest(), ct);
            }

            // _context still tracks the current year as the default
            await Assert.ThrowsAsync<InvalidOperationException>(() => _service.UpdateYearAsync(NextYear + 1, DefaultYearRequest(), ct));

            await using var check = new ClinicalSchedulerContext(_options);
            Assert.Equal(NextYear, (await check.Statuses.SingleAsync(s => s.DefaultGradYear, ct)).GradYear);
        }

        [Fact]
        public async Task UpdateYear_UnchangedDefault_WhenAnotherRequestMovedIt_IsRejected()
        {
            var ct = TestContext.Current.CancellationToken;
            _context.Statuses.Add(new Status { GradYear = NextYear });
            var current = await _context.Statuses.SingleAsync(s => s.GradYear == CurrentYear, ct);
            current.LAStreamCrn = "";
            await _context.SaveChangesAsync(ct);
            await using (var other = new ClinicalSchedulerContext(_options))
            {
                await new YearSettingsService(other, _courses).UpdateYearAsync(NextYear, DefaultYearRequest(), ct);
            }

            // Saves the current year exactly as _context still holds it, as the default
            var unchanged = new UpdateYearSettingsRequest
            {
                OpenDate = current.OpenDate,
                CloseDate = current.CloseDate,
                NumWeeks = current.NumWeeks,
                SAStreamCrn = current.SAStreamCrn,
                LAStreamCrn = current.LAStreamCrn,
                ExtRequestOpen = current.ExtRequestOpen,
                ExtRequestDeadline = current.ExtRequestDeadline,
                ExtRequestReopen = current.ExtRequestReopen,
                DefaultGradYear = true,
                DefaultSelectionYear = true,
                PublishSchedule = true,
            };
            await Assert.ThrowsAsync<InvalidOperationException>(() => _service.UpdateYearAsync(CurrentYear, unchanged, ct));

            await using var check = new ClinicalSchedulerContext(_options);
            Assert.Equal(NextYear, (await check.Statuses.SingleAsync(s => s.DefaultGradYear, ct)).GradYear);
        }

        [Fact]
        public async Task Weeks_ShowSharedYears_AndOnlyEditWeeksOfThatYear()
        {
            var ct = TestContext.Current.CancellationToken;
            await _service.RolloverAsync(Rollover(NextYear, OverlapStart, 2), "mgr1", ct);
            var edit = new UpdateWeekRequest { DateStart = OverlapStart, DateEnd = OverlapStart.AddDays(6), TermCode = 202603, StartWeek = true };

            var weeks = await _service.GetWeeksAsync(NextYear, ct);
            var notInYear = await _service.UpdateWeekAsync(CurrentYear, weeks[1].WeekId, edit, ct);
            var edited = await _service.UpdateWeekAsync(NextYear, 10, edit, ct);

            Assert.Equal([CurrentYear], weeks[0].SharedWithGradYears);
            Assert.Null(notInYear);
            Assert.Equal(202603, edited?.TermCode);
        }

        [Fact]
        public async Task UpdateWeek_KeepsWeekOneAStartWeek()
        {
            var ct = TestContext.Current.CancellationToken;
            await _service.RolloverAsync(Rollover(NextYear, OverlapStart, 2), "mgr1", ct);
            var weekOne = (await _service.GetWeeksAsync(NextYear, ct)).First(w => w.WeekNum == 1);
            var edit = new UpdateWeekRequest { DateStart = weekOne.DateStart, DateEnd = weekOne.DateEnd, TermCode = 202603, StartWeek = true };
            await _service.UpdateWeekAsync(NextYear, weekOne.WeekId, edit, ct);

            edit.StartWeek = false;

            await Assert.ThrowsAsync<InvalidOperationException>(() => _service.UpdateWeekAsync(NextYear, weekOne.WeekId, edit, ct));
        }
    }
}
