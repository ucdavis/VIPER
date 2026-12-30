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
    /// Visitors, external students and promoting an external student to their UC Davis account.
    /// </summary>
    public sealed class VisitingStudentServiceTest : IDisposable
    {
        private const int Year = 2027;
        private const string Manager = "mgr1";
        private readonly DbContextOptions<ClinicalSchedulerContext> _options = new DbContextOptionsBuilder<ClinicalSchedulerContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        private readonly ClinicalSchedulerContext _context;
        private readonly VisitingStudentService _service;

        public VisitingStudentServiceTest()
        {
            _context = new ClinicalSchedulerContext(_options);
            _service = new VisitingStudentService(_context, new ScheduleAuditService(_context, NullLogger<ScheduleAuditService>.Instance));

            for (var i = 1; i <= 3; i++)
            {
                _context.WeekGradYears.Add(new WeekGradYear { WeekId = i, GradYear = Year, WeekNum = i });
            }
            _context.WeekGradYears.Add(new WeekGradYear { WeekId = 9, GradYear = Year - 1, WeekNum = 1 });
            _context.Persons.Add(new Person { IdsMothraId = "stu1", IdsMailId = "jdoe", PersonDisplayFullName = "Doe, Jane", PersonDisplayFirstName = "Jane", PersonDisplayLastName = "Doe" });
            _context.ExternalStudents.AddRange(
                new ExternalStudent { ExternalStudentId = 1, FirstName = "Jane", LastName = "Doe", Email = "jane@vet.edu", GradYear = Year, StartWeekId = 1, EndWeekId = 2 },
                new ExternalStudent { ExternalStudentId = 2, FirstName = "Old", LastName = "Year", Email = "old@vet.edu", GradYear = Year - 1 });
            _context.StudentSchedules.AddRange(
                new StudentScheduleEntry { Id = 1, MothraId = "ESTUDENT", ExternalStudentId = 1 },
                new StudentScheduleEntry { Id = 2, MothraId = "ESTUDENT", ExternalStudentId = 1 });
            _context.SaveChanges();
        }

        public void Dispose() => _context.Dispose();

        [Fact]
        public async Task AddVisitor_ChecksWeeksAndDuplicates_AndAudits()
        {
            var ct = TestContext.Current.CancellationToken;

            var added = await _service.AddVisitorAsync(Year, new SaveVisitorRequest { MothraId = "stu1", StartWeekId = 1, EndWeekId = 3 }, Manager, ct);

            Assert.Equal(("Doe, Jane", 1, 3), (added!.FullName, added.StartWeekNum!.Value, added.EndWeekNum!.Value));
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                _service.AddVisitorAsync(Year, new SaveVisitorRequest { MothraId = "stu1", StartWeekId = 1, EndWeekId = 2 }, Manager, ct));
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                _service.UpdateVisitorAsync(Year, added.Id, new SaveVisitorRequest { StartWeekId = 9, EndWeekId = 2 }, Manager, ct));
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                _service.UpdateVisitorAsync(Year, added.Id, new SaveVisitorRequest { StartWeekId = 3, EndWeekId = 1 }, Manager, ct));
            var audit = await _context.AdminAudits.AsNoTracking().SingleAsync(ct);
            Assert.Equal(("visitingStudents", "stu1", Manager), (audit.Area, audit.MothraId, audit.ModifiedBy));
        }

        [Fact]
        public async Task Visitors_MissingFromAaud_StillShow()
        {
            var ct = TestContext.Current.CancellationToken;
            _context.Visitors.Add(new Visitor { Id = 7, MothraId = "gone", GradYear = Year, StartWeekId = 1, EndWeekId = 9, AddUser = Manager });
            await _context.SaveChangesAsync(ct);

            var visitor = Assert.Single(await _service.GetVisitorsAsync(Year, ct));

            Assert.Equal("gone", visitor.FullName);
            Assert.Null(visitor.EndWeekNum);
        }

        [Fact]
        public async Task ExternalStudents_ListTheGradYear_AndKeepItOnEdit()
        {
            var ct = TestContext.Current.CancellationToken;
            var edit = new SaveExternalStudentRequest { FirstName = " Jane ", LastName = "Doe", Email = "jane@vet.edu", StartWeekId = 1, EndWeekId = 3 };

            var students = await _service.GetExternalStudentsAsync(Year, includePromoted: false, ct);
            var notInYear = await _service.SaveExternalStudentAsync(Year, 2, edit, ct);
            var edited = await _service.SaveExternalStudentAsync(Year, 1, edit, ct);

            Assert.Equal([(1, 2)], students.Select(s => (s.ExternalStudentId, s.ScheduledWeeks)));
            Assert.Null(notInYear);
            Assert.Equal(("Jane", Year, 3), (edited!.FirstName, edited.GradYear, edited.EndWeekId!.Value));
        }

        [Fact]
        public async Task DeleteExternalStudent_RefusesWhileScheduled()
        {
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                _service.DeleteExternalStudentAsync(Year, 1, TestContext.Current.CancellationToken));
        }

        [Fact]
        public async Task Promote_AddsTheVisitor_AndMovesTheSchedule()
        {
            var ct = TestContext.Current.CancellationToken;

            // Schedules of another external student and of a campus student
            _context.StudentSchedules.AddRange(
                new StudentScheduleEntry { Id = 3, MothraId = "ESTUDENT", ExternalStudentId = 2 },
                new StudentScheduleEntry { Id = 4, MothraId = "stu2", ExternalStudentId = null });
            await _context.SaveChangesAsync(ct);

            var promoted = await _service.PromoteAsync(Year, 1, "jdoe@ucdavis.edu", Manager, ct);

            Assert.Equal(("stu1", "jdoe"), (promoted!.MothraId, promoted.MailId));
            var visitor = await _context.Visitors.AsNoTracking().SingleAsync(ct);
            Assert.Equal(("stu1", 1, 2, Manager), (visitor.MothraId, visitor.StartWeekId, visitor.EndWeekId, visitor.AddUser));
            var schedules = await _context.StudentSchedules.AsNoTracking().OrderBy(s => s.Id).ToListAsync(ct);
            Assert.Equal(["stu1", "stu1", "ESTUDENT", "stu2"], schedules.Select(s => s.MothraId));
            Assert.Equal([null, null, 2, null], schedules.Select(s => s.ExternalStudentId));
            var audit = await _context.AdminAudits.AsNoTracking().SingleAsync(ct);
            Assert.Equal(("visitingStudents", "stu1", Manager), (audit.Area, audit.MothraId, audit.ModifiedBy));
            Assert.Empty(await _service.GetExternalStudentsAsync(Year, includePromoted: false, ct));
            await Assert.ThrowsAsync<InvalidOperationException>(() => _service.PromoteAsync(Year, 1, "jdoe@ucdavis.edu", Manager, ct));
            var edit = new SaveExternalStudentRequest { FirstName = "Jane", LastName = "Doe", Email = "jane@vet.edu", StartWeekId = 1, EndWeekId = 3 };
            await Assert.ThrowsAsync<InvalidOperationException>(() => _service.SaveExternalStudentAsync(Year, 1, edit, ct));
            await Assert.ThrowsAsync<InvalidOperationException>(() => _service.DeleteExternalStudentAsync(Year, 1, ct));
        }

        [Fact]
        public async Task Promote_WhenAlreadyAVisitor_KeepsTheirWeeks_AndNeedsNoneOnTheStudent()
        {
            var ct = TestContext.Current.CancellationToken;
            _context.Visitors.Add(new Visitor { Id = 7, MothraId = "stu1", GradYear = Year, StartWeekId = 1, EndWeekId = 3, AddUser = Manager });
            var student = await _context.ExternalStudents.SingleAsync(s => s.ExternalStudentId == 1, ct);
            student.StartWeekId = null;
            student.EndWeekId = null;
            await _context.SaveChangesAsync(ct);

            var promoted = await _service.PromoteAsync(Year, 1, "jdoe@ucdavis.edu", Manager, ct);

            Assert.Equal("stu1", promoted!.MothraId);
            var visitor = await _context.Visitors.AsNoTracking().SingleAsync(ct);
            Assert.Equal((7, 1, 3), (visitor.Id, visitor.StartWeekId, visitor.EndWeekId));
            Assert.All(await _context.StudentSchedules.AsNoTracking().ToListAsync(ct),
                s => Assert.Equal(("stu1", null), (s.MothraId, s.ExternalStudentId)));
        }

        [Fact]
        public async Task Promote_RejectsStoredWeeksFromAnotherYear()
        {
            var ct = TestContext.Current.CancellationToken;
            (await _context.ExternalStudents.SingleAsync(s => s.ExternalStudentId == 1, ct)).EndWeekId = 9;
            await _context.SaveChangesAsync(ct);

            await Assert.ThrowsAsync<InvalidOperationException>(() => _service.PromoteAsync(Year, 1, "jdoe@ucdavis.edu", Manager, ct));

            Assert.Empty(await _context.Visitors.AsNoTracking().ToListAsync(ct));
        }

        [Fact]
        public async Task Promote_WhenAnotherRequestJustPromotedTheStudent_IsRejected()
        {
            var ct = TestContext.Current.CancellationToken;
            _context.Persons.Add(new Person { IdsMothraId = "stu9", IdsMailId = "other", PersonDisplayFullName = "Other, Amy", PersonDisplayFirstName = "Amy", PersonDisplayLastName = "Other" });
            await _context.SaveChangesAsync(ct);
            await using (var other = new ClinicalSchedulerContext(_options))
            {
                var service = new VisitingStudentService(other, new ScheduleAuditService(other, NullLogger<ScheduleAuditService>.Instance));
                await service.PromoteAsync(Year, 1, "jdoe@ucdavis.edu", Manager, ct);
            }

            // _context still tracks the student as not promoted
            await Assert.ThrowsAsync<InvalidOperationException>(() => _service.PromoteAsync(Year, 1, "other@ucdavis.edu", Manager, ct));

            await using var check = new ClinicalSchedulerContext(_options);
            Assert.Equal("stu1", (await check.ExternalStudents.SingleAsync(s => s.ExternalStudentId == 1, ct)).MothraId);
        }

        [Fact]
        public async Task Promote_WhenAnotherRequestJustDeletedTheStudent_AddsNoVisitor()
        {
            var ct = TestContext.Current.CancellationToken;
            await _context.ExternalStudents.SingleAsync(s => s.ExternalStudentId == 1, ct);
            await using (var other = new ClinicalSchedulerContext(_options))
            {
                other.ExternalStudents.Remove(await other.ExternalStudents.SingleAsync(s => s.ExternalStudentId == 1, ct));
                await other.SaveChangesAsync(ct);
            }

            // _context still tracks the deleted student. Deleting between the lookup and the transaction's reload
            // is caught by the Detached check, which the in-memory provider gives no way to reach mid-call
            Assert.Null(await _service.PromoteAsync(Year, 1, "jdoe@ucdavis.edu", Manager, ct));

            await using var check = new ClinicalSchedulerContext(_options);
            Assert.Empty(await check.Visitors.ToListAsync(ct));
        }

        [Fact]
        public async Task Promote_RejectsAnUnknownEmail()
        {
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                _service.PromoteAsync(Year, 1, "nobody@ucdavis.edu", Manager, TestContext.Current.CancellationToken));
        }
    }
}
