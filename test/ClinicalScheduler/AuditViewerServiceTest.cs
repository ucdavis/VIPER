using Microsoft.EntityFrameworkCore;
using Viper.Areas.ClinicalScheduler.Services;
using Viper.Classes.SQLContext;
using Viper.Models.ClinicalScheduler;

namespace Viper.test.ClinicalScheduler
{
    /// <summary>
    /// Request, admin and externship request audit logs: the viewer queries.
    /// </summary>
    public sealed class AuditViewerServiceTest : IDisposable
    {
        private static readonly DateTime Day1 = new(2026, 3, 2, 9, 0, 0, DateTimeKind.Local);
        private static readonly DateTime Day2 = new(2026, 3, 3, 23, 30, 0, DateTimeKind.Local);

        private readonly ClinicalSchedulerContext _context;
        private readonly AuditViewerService _viewer;

        public AuditViewerServiceTest()
        {
            var options = new DbContextOptionsBuilder<ClinicalSchedulerContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            _context = new ClinicalSchedulerContext(options);
            _viewer = new AuditViewerService(_context);

            _context.Persons.Add(new Person { IdsMothraId = "stu1", PersonDisplayFullName = "Student, One", PersonDisplayLastName = "Student", PersonDisplayFirstName = "One" });
            _context.Persons.Add(new Person { IdsMothraId = "mgr1", PersonDisplayFullName = "Manager, One", PersonDisplayLastName = "Manager", PersonDisplayFirstName = "One" });
            _context.SaveChanges();
        }

        public void Dispose() => _context.Dispose();

        private void AddRequest(int id, string student, string section, string detail, DateTime time, string modBy = "mgr1") =>
            _context.RequestAudits.Add(new RequestAudit
            {
                RequestAuditId = id,
                StudentMothraId = student,
                Section = section,
                Action = "Update",
                Detail = detail,
                ModifiedBy = modBy,
                ModifiedTime = time,
            });

        [Fact]
        public async Task RequestAudit_NewestFirst_WithNamesAndRawIdFallback()
        {
            var ct = TestContext.Current.CancellationToken;
            AddRequest(1, "stu1", "Vacation", "a", Day1);
            AddRequest(2, "gone9", "Service", "b", Day2);
            await _context.SaveChangesAsync(ct);

            var rows = await _viewer.GetRequestAuditAsync(new RequestAuditFilter(null, null, null, null, null, null), ct);

            Assert.Equal([2, 1], rows.Select(r => r.Id));
            Assert.Equal("gone9", rows[0].StudentName);
            Assert.Equal("Student, One", rows[1].StudentName);
            Assert.Equal("Manager, One", rows[1].ModifiedByName);
        }

        [Fact]
        public async Task RequestAudit_ShowsNamesForDidacticAndEmphasisIds()
        {
            var ct = TestContext.Current.CancellationToken;
            _context.Didactics.Add(new Didactic { DidacticId = 103, Name = "Block A" });
            _context.Didactics.Add(new Didactic { DidacticId = 109, Name = "Selective B" });
            _context.PrimaryEmphases.Add(new PrimaryEmphasis { PrimaryEmphasisId = 1, Abbreviation = "SA" });
            _context.ClinicalEmphases.Add(new ClinicalEmphasis { ClinicalEmphasisId = 1, Name = "Equine" });
            AddRequest(1, "stu1", "Didactic", "Set didactic B: 103,105 SE: 109", Day1);
            AddRequest(2, "stu1", "Didactic", "Set Primary Emphasis: 1 and Holiday: Christmas", Day1.AddMinutes(1));
            AddRequest(3, "stu1", "ClinicalEmphasis", "Set Clinical Emphasis: 1", Day1.AddMinutes(2));
            AddRequest(4, "stu1", "Vacation", "Set Clinical Emphasis: 1", Day1.AddMinutes(3));
            await _context.SaveChangesAsync(ct);

            var rows = await _viewer.GetRequestAuditAsync(new RequestAuditFilter(null, null, null, null, null, null), ct);

            Assert.Equal(
                [
                    "Set Clinical Emphasis: 1",
                    "Set Clinical Emphasis: Equine",
                    "Set Primary Emphasis: SA and Holiday: Christmas",
                    "Set didactic B: Block A, 105 SE: Selective B",
                ],
                rows.Select(r => r.Detail));
        }

        [Fact]
        public async Task RequestAudit_SearchAndInclusiveEndDate_AreApplied()
        {
            var ct = TestContext.Current.CancellationToken;
            AddRequest(1, "stu1", "Vacation", "Guaranteed week", Day1);
            AddRequest(2, "stu1", "Vacation", "Research week", Day2);
            await _context.SaveChangesAsync(ct);

            var bySearch = await _viewer.GetRequestAuditAsync(new RequestAuditFilter(null, null, null, "Research", null, null), ct);
            var byEndDay = await _viewer.GetRequestAuditAsync(new RequestAuditFilter(null, null, null, null, Day2.Date, Day2.Date), ct);

            Assert.Equal([2], bySearch.Select(r => r.Id));
            Assert.Equal([2], byEndDay.Select(r => r.Id));
        }

        [Fact]
        public async Task AdminAudit_ShowsRotationName_AndFiltersByModifier()
        {
            var ct = TestContext.Current.CancellationToken;
            _context.Rotations.Add(new Rotation { RotId = 7, ServiceId = 1, Name = "Surgery A", Abbreviation = "SA", SubjectCode = "VET", CourseNumber = "1" });
            _context.AdminAudits.Add(new AdminAudit { Area = "gradeMode", RotationId = 7, Message = "Rotation Grade mode set", ModifiedBy = "mgr1" });
            _context.AdminAudits.Add(new AdminAudit { Area = "gradeMode", Message = "Other", ModifiedBy = "other" });
            await _context.SaveChangesAsync(ct);

            var rows = await _viewer.GetAdminAuditAsync(new AdminAuditFilter(null, null, "mgr1", null, null), ct);

            var row = Assert.Single(rows);
            Assert.Equal("Surgery A", row.RotationName);
            Assert.Equal("Manager, One", row.ModifiedByName);

            var byRotation = await _viewer.GetAdminAuditAsync(new AdminAuditFilter(null, 7, null, null, null), ct);
            var rotation = Assert.Single(await _viewer.GetAdminAuditRotationsAsync(ct));
            Assert.Equal("Surgery A", Assert.Single(byRotation).RotationName);
            Assert.Equal((7, "Surgery A"), (rotation.RotationId, rotation.Name));
        }

        [Fact]
        public async Task ExternalRequestAudit_FiltersByYearAndAction_AndListsThatYearsStudents()
        {
            var ct = TestContext.Current.CancellationToken;
            _context.ExternalRequestAudits.Add(new ExternalRequestAudit { GradYear = 2026, StudentMothraId = "stu1", Area = "ExternalRequest", Action = "Edit Request", ModifiedBy = "mgr1" });
            _context.ExternalRequestAudits.Add(new ExternalRequestAudit { GradYear = 2026, StudentMothraId = "stu1", Area = "Externship", Action = "Create", ModifiedBy = "mgr1" });
            _context.ExternalRequestAudits.Add(new ExternalRequestAudit { GradYear = 2025, StudentMothraId = "old1", Area = "ExternalRequest", Action = "Edit Request", ModifiedBy = "mgr1" });
            await _context.SaveChangesAsync(ct);

            var rows = await _viewer.GetExternalRequestAuditAsync(new ExternalRequestAuditFilter(2026, "ExternalRequest", "Edit Request", null, null, null), ct);
            var students = await _viewer.GetExternalRequestAuditStudentsAsync(2026, ct);

            var row = Assert.Single(rows);
            Assert.Equal("Student, One", row.StudentName);
            Assert.Equal(["stu1"], students.Select(s => s.MothraId));
        }
    }
}
