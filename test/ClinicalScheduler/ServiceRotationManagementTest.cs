using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.Logging.Abstractions;
using Viper.Areas.ClinicalScheduler.Models.DTOs.Requests;
using Viper.Areas.ClinicalScheduler.Services;
using Viper.Classes.SQLContext;
using Viper.Models.ClinicalScheduler;

namespace Viper.test.ClinicalScheduler
{
    /// <summary>
    /// Manage services (delete vs inactivate, chiefs, applying student limits) and rotations
    /// (service rules, weekly preferences, grade mode blocks and their audit).
    /// </summary>
    public sealed class ServiceRotationManagementTest : IDisposable
    {
        private const int Year = 2027;
        private readonly ClinicalSchedulerContext _context;
        private readonly ServiceManagementService _services;
        private readonly RotationManagementService _rotations;

        public ServiceRotationManagementTest()
        {
            _context = new ClinicalSchedulerContext(new DbContextOptionsBuilder<ClinicalSchedulerContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
                .Options);
            _services = new ServiceManagementService(_context);
            _rotations = new RotationManagementService(_context, new CoursesContext(new DbContextOptionsBuilder<CoursesContext>().Options), new ScheduleAuditService(_context, NullLogger<ScheduleAuditService>.Instance));

            _context.Services.AddRange(
                new Service { ServiceId = 1, ServiceName = "Surgery", Active = true },
                new Service { ServiceId = 2, ServiceName = "Unused", Active = true },
                new Service { ServiceId = 3, ServiceName = "Retired", Active = false });
            _context.Statuses.Add(new Status { GradYear = Year });
            _context.Rotations.Add(new Rotation { RotId = 10, ServiceId = 1, Name = "Surgery A", Abbreviation = "SA", Active = true });
            _context.ServiceChiefs.AddRange(
                new ServiceChief { Id = 1, ServiceId = 1, MothraId = "chief1" },
                new ServiceChief { Id = 2, ServiceId = 2, MothraId = "chief1" });
            _context.Persons.Add(new Person { IdsMothraId = "chief2", IdsMailId = "jdoe", PersonDisplayFullName = "Doe, Jane", PersonDisplayFirstName = "Jane", PersonDisplayLastName = "Doe" });

            // Weeks 1-4 of the year: blocks start at weeks 1 and 3
            for (var i = 1; i <= 4; i++)
            {
                var start = new DateTime(2026, 5, 4, 0, 0, 0, DateTimeKind.Local).AddDays(7d * (i - 1));
                _context.Weeks.Add(new Week { WeekId = i, DateStart = start, DateEnd = start.AddDays(6), StartWeek = i % 2 == 1 });
                _context.WeekGradYears.Add(new WeekGradYear { WeekId = i, GradYear = Year, WeekNum = i });
                _context.VWeeks.Add(new VWeek { WeekId = i, WeekNum = i, GradYear = Year, DateStart = start, DateEnd = start.AddDays(6), StartWeek = i % 2 == 1, WeekGradYearId = i });
                _context.RotationWeeklyPrefs.Add(new RotationWeeklyPref
                {
                    RotationWeeklyPrefsId = 100 + i,
                    RotId = 10,
                    WeekId = i,
                    MinStudents = 1,
                    MaxStudents = 2,
                    ModifiedBy = "x",
                    GradeMode = "letter",
                    GradeModeLevel = "rotation",
                });
            }
            _context.SaveChanges();
        }

        public void Dispose() => _context.Dispose();

        private static SaveServiceRequest ServiceRequest(string name) =>
            new() { ServiceName = $" {name} ", ShortName = name, MinConsecutiveWeeks = 1, MinStudents = 3, MaxStudents = 5, Active = true, Externship = true };

        [Fact]
        public async Task DeleteService_InactivatesAServiceInUse_AndKeepsItsChiefs()
        {
            var ct = TestContext.Current.CancellationToken;

            var used = await _services.DeleteServiceAsync(1, ct);
            var unused = await _services.DeleteServiceAsync(2, ct);

            Assert.Equal((ServiceDeleteResult.Inactivated, ServiceDeleteResult.Deleted), (used, unused));
            Assert.False((await _context.Services.AsNoTracking().SingleAsync(s => s.ServiceId == 1, ct)).Active);
            Assert.True(await _context.ServiceChiefs.AnyAsync(c => c.ServiceId == 1, ct));
            Assert.False(await _context.ServiceChiefs.AnyAsync(c => c.ServiceId == 2, ct));
        }

        [Theory]
        [InlineData(547, true)] // foreign key conflict with a table this service does not check
        [InlineData(1205, false)] // deadlock
        public async Task DeleteService_InactivatesOnlyWhenAnotherTableRefersToTheService(int errorNumber, bool inactivates)
        {
            var ct = TestContext.Current.CancellationToken;
            await using var context = new ToggleThrowContext(new DbContextOptionsBuilder<ClinicalSchedulerContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options);
            context.Services.Add(new Service { ServiceId = 1, ServiceName = "Linked", Active = true });
            context.ServiceChiefs.Add(new ServiceChief { Id = 1, ServiceId = 1, MothraId = "chief1" });
            await context.SaveChangesAsync(ct);
            context.SaveException = new DbUpdateException("save failed", SqlExceptionFactory.Create(errorNumber));
            var service = new ServiceManagementService(context);

            if (inactivates) Assert.Equal(ServiceDeleteResult.Inactivated, await service.DeleteServiceAsync(1, ct));
            else await Assert.ThrowsAsync<DbUpdateException>(() => service.DeleteServiceAsync(1, ct));

            Assert.Equal(!inactivates, (await context.Services.AsNoTracking().SingleAsync(ct)).Active);
            Assert.Equal(1, await context.ServiceChiefs.AsNoTracking().CountAsync(ct));
        }

        [Fact]
        public void RotationActive_IsAlwaysWritten_BecauseTheColumnDefaultsToInactive()
        {
            var active = _context.Model.FindEntityType(typeof(Rotation))!.FindProperty(nameof(Rotation.Active))!;

            Assert.Equal(ValueGenerated.Never, active.ValueGenerated);
        }

        [Fact]
        public async Task UpdateService_SavesSettings_AndCanApplyStudentLimitsToTheYear()
        {
            var ct = TestContext.Current.CancellationToken;
            var request = ServiceRequest("Surgery II");
            request.ApplyStudentLimitsToGradYear = Year;
            // Left alone: another service's rotation, an inactive rotation, and a week of another year
            _context.Rotations.AddRange(
                new Rotation { RotId = 11, ServiceId = 2, Name = "Other", Abbreviation = "O", Active = true },
                new Rotation { RotId = 12, ServiceId = 1, Name = "Old", Abbreviation = "OL", Active = false });
            _context.WeekGradYears.Add(new WeekGradYear { WeekId = 5, GradYear = Year + 1, WeekNum = 1 });
            _context.RotationWeeklyPrefs.AddRange(
                new RotationWeeklyPref { RotationWeeklyPrefsId = 201, RotId = 11, WeekId = 1, MinStudents = 1, MaxStudents = 2, ModifiedBy = "x" },
                new RotationWeeklyPref { RotationWeeklyPrefsId = 202, RotId = 12, WeekId = 1, MinStudents = 1, MaxStudents = 2, ModifiedBy = "x" },
                new RotationWeeklyPref { RotationWeeklyPrefsId = 203, RotId = 10, WeekId = 5, MinStudents = 1, MaxStudents = 2, ModifiedBy = "x" });
            await _context.SaveChangesAsync(ct);

            var service = await _services.UpdateServiceAsync(1, request, "mgr1", ct);

            Assert.NotNull(service);
            Assert.Equal(("Surgery II", true, "mgr1"), (service.ServiceName, service.Externship, service.ModifiedBy));
            Assert.Equal(1, (await _context.Services.AsNoTracking().SingleAsync(s => s.ServiceId == 1, ct)).Externship);
            var prefs = await _context.RotationWeeklyPrefs.AsNoTracking().ToListAsync(ct);
            request.ApplyStudentLimitsToGradYear = 2099;
            await Assert.ThrowsAsync<InvalidOperationException>(() => _services.UpdateServiceAsync(1, request, "mgr2", ct));
            Assert.Equal("mgr1", (await _context.Services.AsNoTracking().SingleAsync(s => s.ServiceId == 1, ct)).ModifiedBy);
            Assert.All(prefs.Where(p => p.RotationWeeklyPrefsId < 200), p => Assert.Equal((3, 5, "mgr1"), (p.MinStudents, p.MaxStudents, p.ModifiedBy)));
            Assert.All(prefs.Where(p => p.RotationWeeklyPrefsId > 200), p => Assert.Equal((1, 2, "x"), (p.MinStudents, p.MaxStudents, p.ModifiedBy)));
        }

        [Fact]
        public async Task AddChief_FindsThePersonByEmail_AndRejectsUnknownEmails()
        {
            var ct = TestContext.Current.CancellationToken;

            var service = await _services.AddChiefAsync(1, "jdoe@ucdavis.edu", ct);
            await Assert.ThrowsAsync<InvalidOperationException>(() => _services.AddChiefAsync(1, "nobody@ucdavis.edu", ct));

            Assert.Contains(service!.Chiefs, c => c.FullName == "Doe, Jane");
        }

        [Fact]
        public async Task Rotation_MayKeepItsInactiveService_ButNotMoveToOne()
        {
            var ct = TestContext.Current.CancellationToken;
            var request = new SaveRotationRequest { Name = "New", Abbreviation = "N", ServiceId = 3, Active = true };

            await Assert.ThrowsAsync<InvalidOperationException>(() => _rotations.CreateRotationAsync(request, ct));
            (await _context.Services.SingleAsync(s => s.ServiceId == 1, ct)).Active = false;
            await _context.SaveChangesAsync(ct);
            request.ServiceId = 1;
            var kept = await _rotations.UpdateRotationAsync(10, request, ct);

            Assert.Equal((1, false), (kept!.ServiceId, kept.ServiceActive));
        }

        [Fact]
        public async Task BlockGradeMode_OverridesTheBlock_AndSurvivesARotationChange()
        {
            var ct = TestContext.Current.CancellationToken;

            await _rotations.SetBlockGradeModeAsync(10, Year, 3, "pnp", "mgr1", ct);
            var prefs = await _rotations.SetRotationGradeModeAsync(10, Year, "any", "mgr1", ct);

            Assert.Equal("any", prefs!.GradeMode);
            Assert.Equal(["any", "any", "pnp", "pnp"], prefs.Weeks.Select(w => w.GradeMode));
            Assert.Equal(["rotation", "rotation", "week", "week"], prefs.Weeks.Select(w => w.GradeModeLevel));

            var audits = await _context.AdminAudits.AsNoTracking().OrderBy(a => a.AdminAuditId).ToListAsync(ct);
            Assert.Equal("Weekly Grade mode set to Pass/No Pass Only for rotation Surgery A year 2027 weeks 3 - 4.", audits[0].Message);
            Assert.All(audits, a => Assert.Equal((Year, 10, "gradeMode"), (a.GradYear!.Value, a.RotationId!.Value, a.Area)));

            var cleared = await _rotations.SetBlockGradeModeAsync(10, Year, 3, null, "mgr1", ct);
            Assert.All(cleared!.Weeks, w => Assert.Equal(("any", "rotation"), (w.GradeMode, w.GradeModeLevel)));
        }

        [Fact]
        public async Task GradeModes_ShowTheRotationMode_AndFlagOverridesAndDisagreement()
        {
            var ct = TestContext.Current.CancellationToken;

            await _rotations.SetBlockGradeModeAsync(10, Year, 3, "pnp", "mgr1", ct);
            var summary = Assert.Single(await _rotations.GetGradeModesAsync(Year, ct));
            Assert.Equal((10, true), (summary.RotId, summary.HasOtherWeekModes));
            Assert.Equal(["letter"], summary.GradeModes);

            // A rotation-level week that disagrees, which ColdFusion reports as needing the mode set again
            (await _context.RotationWeeklyPrefs.SingleAsync(p => p.WeekId == 1, ct)).GradeMode = "any";
            await _context.SaveChangesAsync(ct);
            Assert.Equal(["any", "letter"], (await _rotations.GetGradeModesAsync(Year, ct))[0].GradeModes.Order());

            Assert.Empty(await _rotations.GetGradeModesAsync(Year + 1, ct));
        }

        [Fact]
        public async Task BlockGradeMode_MustStartAtABlockStart()
        {
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                _rotations.SetBlockGradeModeAsync(10, Year, 2, "pnp", "mgr1", TestContext.Current.CancellationToken));
        }

        [Fact]
        public async Task GradeMode_WithNoWeeksToChange_FailsAndIsNotAudited()
        {
            var ct = TestContext.Current.CancellationToken;
            _context.Rotations.Add(new Rotation { RotId = 11, ServiceId = 1, Name = "Added mid-year", Abbreviation = "AM", Active = true });
            await _context.SaveChangesAsync(ct);

            await Assert.ThrowsAsync<InvalidOperationException>(() => _rotations.SetRotationGradeModeAsync(11, Year, "any", "mgr1", ct));
            await Assert.ThrowsAsync<InvalidOperationException>(() => _rotations.SetBlockGradeModeAsync(11, Year, 1, "any", "mgr1", ct));

            Assert.False(await _context.AdminAudits.AnyAsync(ct));
        }

        [Fact]
        public void SaveServiceRequest_RequiresConsecutiveWeeks_AndRejectsReversedLimits()
        {
            var request = ServiceRequest("Surgery");
            Assert.Empty(Errors(request));

            request.MinConsecutiveWeeks = null;
            Assert.Single(Errors(request));

            request.MinConsecutiveWeeks = 1;
            request.MinWeeks = 3;
            request.MaxWeeks = 2;
            request.HardMin = 5;
            request.HardMax = 4;
            Assert.Equal(2, Errors(request).Count);

            static List<ValidationResult> Errors(SaveServiceRequest request)
            {
                var results = new List<ValidationResult>();
                Validator.TryValidateObject(request, new ValidationContext(request), results, validateAllProperties: true);
                return results;
            }
        }

        [Fact]
        public async Task WeeklyPrefs_CarryTheServicesStudentLimits()
        {
            var ct = TestContext.Current.CancellationToken;
            var service = await _context.Services.SingleAsync(s => s.ServiceId == 1, ct);
            (service.MinStudents, service.MaxStudents, service.HardMin, service.HardMax) = (2, 4, 1, 6);
            await _context.SaveChangesAsync(ct);

            var limits = (await _rotations.GetWeeklyPrefsAsync(10, Year, ct))!.ServiceLimits!;

            Assert.Equal((2, 4, 1, 6), (limits.MinStudents, limits.MaxStudents, limits.HardMin, limits.HardMax));
            Assert.Null(await _rotations.GetWeeklyPrefsAsync(999, Year, ct));
        }

        [Fact]
        public async Task UpdateWeeklyPrefs_RejectsWeeksOfAnotherRotation()
        {
            var ct = TestContext.Current.CancellationToken;
            var update = new UpdateWeeklyPrefsRequest { Weeks = [new WeeklyPrefUpdate { RotationWeeklyPrefId = 101, MinStudents = 0, MaxStudents = 4, Closed = true }] };

            var prefs = await _rotations.UpdateWeeklyPrefsAsync(10, Year, update, "mgr1", ct);
            // Week 1 of another rotation
            _context.Rotations.Add(new Rotation { RotId = 11, ServiceId = 1, Name = "Surgery B", Abbreviation = "SB", Active = true });
            _context.RotationWeeklyPrefs.Add(new RotationWeeklyPref { RotationWeeklyPrefsId = 201, RotId = 11, WeekId = 1, MinStudents = 1, MaxStudents = 2, ModifiedBy = "x" });
            await _context.SaveChangesAsync(ct);
            update.Weeks[0].RotationWeeklyPrefId = 201;

            Assert.Equal((0, 4, true), (prefs!.Weeks[0].MinStudents, prefs.Weeks[0].MaxStudents, prefs.Weeks[0].Closed));
            await Assert.ThrowsAsync<InvalidOperationException>(() => _rotations.UpdateWeeklyPrefsAsync(10, Year, update, "mgr1", ct));
            var other = await _context.RotationWeeklyPrefs.AsNoTracking().SingleAsync(p => p.RotationWeeklyPrefsId == 201, ct);
            Assert.Equal((1, 2), (other.MinStudents, other.MaxStudents));
        }
    }
}
