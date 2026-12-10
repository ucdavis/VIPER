using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using NSubstitute;
using Viper.Areas.Effort;
using Viper.Areas.Effort.Constants;
using Viper.Areas.Effort.Models.DTOs.Responses;
using Viper.Areas.Effort.Models.Entities;
using Viper.Areas.Effort.Services;

namespace Viper.test.Effort;

/// <summary>
/// Tests for DashboardService course counting and NoInstructors alert logic.
/// Focused on R-course exclusion, termCode filtering, and department scoping.
/// </summary>
public sealed class DashboardServiceTests : IDisposable
{
    private readonly EffortDbContext _context;
    private readonly ITermService _termServiceMock;
    private readonly DashboardService _service;

    private const int TermCode = 202410;
    private const int OtherTermCode = 202504;

    public DashboardServiceTests()
    {
        var options = new DbContextOptionsBuilder<EffortDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        _context = new EffortDbContext(options);

        _termServiceMock = Substitute.For<ITermService>();
        _termServiceMock
            .GetTermAsync(Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns(new TermDto { TermCode = TermCode, TermName = "Fall 2024" });

        _service = new DashboardService(_context, _termServiceMock);

        SeedBasicData();
    }

    private void SeedBasicData()
    {
        _context.Terms.Add(new EffortTerm { TermCode = TermCode, OpenedDate = DateTime.Now });
        _context.SaveChanges();
    }

    /// <summary>
    /// Helper to add a course with sensible defaults.
    /// Use crseNumb ending in "R" to create an R-course.
    /// </summary>
    private void AddCourse(int id, string crseNumb, string custDept = "DVM", int termCode = TermCode)
    {
        _context.Courses.Add(new EffortCourse
        {
            Id = id,
            TermCode = termCode,
            Crn = $"{10000 + id}",
            SubjCode = custDept,
            CrseNumb = crseNumb,
            SeqNumb = "01",
            Enrollment = 20,
            Units = 4,
            CustDept = custDept
        });
    }

    private void AddRecord(int id, int courseId, int personId, int termCode = TermCode)
    {
        _context.Records.Add(new EffortRecord
        {
            Id = id,
            CourseId = courseId,
            PersonId = personId,
            TermCode = termCode,
            EffortTypeId = "LEC",
            RoleId = 1,
            Hours = 40,
            Crn = "12345"
        });
    }

    private void AddPerson(int personId, string dept = "DVM", int termCode = TermCode)
    {
        _context.Persons.Add(new EffortPerson
        {
            PersonId = personId,
            TermCode = termCode,
            FirstName = $"Person{personId}",
            LastName = "Test",
            EffortDept = dept
        });
    }

    // ── GetDashboardStatsAsync — course counting ──

    [Fact]
    public async Task TotalCourses_ExcludesRCourses()
    {
        AddCourse(1, "445");   // regular → counted
        AddCourse(2, "456R");  // R-course → excluded
        AddCourse(3, "410");   // regular → counted
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var stats = await _service.GetDashboardStatsAsync(TermCode, ct: TestContext.Current.CancellationToken);

        Assert.Equal(2, stats.TotalCourses);
    }

    [Fact]
    public async Task CoursesWithoutInstructors_ReturnsCorrectCount()
    {
        AddCourse(1, "445");
        AddCourse(2, "410");
        AddCourse(3, "420");
        AddRecord(1, courseId: 1, personId: 100);  // course 1 has a record
        AddPerson(100);
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var stats = await _service.GetDashboardStatsAsync(TermCode, ct: TestContext.Current.CancellationToken);

        Assert.Equal(2, stats.CoursesWithoutInstructors);
    }

    [Fact]
    public async Task CoursesWithoutInstructors_FiltersByTermCode()
    {
        AddCourse(1, "445");
        // Record exists but for a different term — should not count
        AddRecord(1, courseId: 1, personId: 100, termCode: OtherTermCode);
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var stats = await _service.GetDashboardStatsAsync(TermCode, ct: TestContext.Current.CancellationToken);

        // Course 1 has no records for TermCode, so it's "without instructors"
        Assert.Equal(1, stats.CoursesWithoutInstructors);
    }

    [Fact]
    public async Task CoursesWithoutInstructors_ExcludesRCourses()
    {
        AddCourse(1, "445");   // regular, no records → counted
        AddCourse(2, "456R");  // R-course, no records → NOT counted
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var stats = await _service.GetDashboardStatsAsync(TermCode, ct: TestContext.Current.CancellationToken);

        // Only the regular course counts as "without instructors"
        Assert.Equal(1, stats.CoursesWithoutInstructors);
    }

    [Fact]
    public async Task Stats_WithDepartmentFilter_OnlyCountsFilteredDept()
    {
        AddCourse(1, "445", custDept: "DVM");
        AddCourse(2, "410", custDept: "VME");
        AddPerson(100, dept: "DVM");
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var stats = await _service.GetDashboardStatsAsync(TermCode, ["DVM"], TestContext.Current.CancellationToken);

        Assert.Equal(1, stats.TotalCourses);
        Assert.Equal(1, stats.CoursesWithoutInstructors);
    }

    [Fact]
    public async Task Stats_WithEmptyDepartmentList_ReturnsEmptyDto()
    {
        AddCourse(1, "445");
        AddPerson(100);
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var stats = await _service.GetDashboardStatsAsync(TermCode, [], TestContext.Current.CancellationToken);

        Assert.Equal(0, stats.TotalCourses);
        Assert.Equal(0, stats.TotalInstructors);
    }

    // ── GetDataHygieneAlertsAsync — NoInstructors alerts ──

    [Fact]
    public async Task NoInstructorsAlerts_ExcludeRCourses()
    {
        AddCourse(1, "456R");  // R-course with no records → no alert
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var alerts = await _service.GetDataHygieneAlertsAsync(TermCode, ct: TestContext.Current.CancellationToken);

        Assert.DoesNotContain(alerts, a => a.AlertType == "NoInstructors");
    }

    [Fact]
    public async Task NoInstructorsAlerts_IncludeNonRCourses()
    {
        AddCourse(1, "445");  // regular course with no records → alert
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var alerts = await _service.GetDataHygieneAlertsAsync(TermCode, ct: TestContext.Current.CancellationToken);

        var noInstructorAlerts = alerts.Where(a => a.AlertType == "NoInstructors").ToList();
        Assert.Single(noInstructorAlerts);
        Assert.Equal("1", noInstructorAlerts[0].EntityId);
    }

    [Fact]
    public async Task NoInstructorsAlerts_SkipCoursesWithRecords()
    {
        AddCourse(1, "445");
        AddRecord(1, courseId: 1, personId: 100);
        AddPerson(100);
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var alerts = await _service.GetDataHygieneAlertsAsync(TermCode, ct: TestContext.Current.CancellationToken);

        Assert.DoesNotContain(alerts, a => a.AlertType == "NoInstructors");
    }

    [Fact]
    public async Task NoInstructorsAlerts_FiltersByTermCode()
    {
        AddCourse(1, "445");
        // Record exists but for a different term
        AddRecord(1, courseId: 1, personId: 100, termCode: OtherTermCode);
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var alerts = await _service.GetDataHygieneAlertsAsync(TermCode, ct: TestContext.Current.CancellationToken);

        // Course 1 has no records for TermCode → alert should fire
        Assert.Contains(alerts, a => a.AlertType == "NoInstructors" && a.EntityId == "1");
    }

    [Fact]
    public async Task NoInstructorsAlerts_WithDepartmentFilter()
    {
        AddCourse(1, "445", custDept: "DVM");  // DVM course, no records
        AddCourse(2, "410", custDept: "VME");  // VME course, no records
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var alerts = await _service.GetDataHygieneAlertsAsync(TermCode, ["DVM"], TestContext.Current.CancellationToken);

        var noInstructorAlerts = alerts.Where(a => a.AlertType == "NoInstructors").ToList();
        Assert.Single(noInstructorAlerts);
        Assert.Equal("DVM", noInstructorAlerts[0].DepartmentCode);
    }

    [Fact]
    public async Task Stats_NoCourses_ReturnsZeroCounts()
    {
        // No courses seeded — empty term
        var stats = await _service.GetDashboardStatsAsync(TermCode, ct: TestContext.Current.CancellationToken);

        Assert.Equal(0, stats.TotalCourses);
        Assert.Equal(0, stats.CoursesWithoutInstructors);
    }

    [Theory]
    [InlineData("CrossList")]
    [InlineData("Section")]
    public async Task MissingInstructorChecks_ExcludeLinkedChildren(string relationshipType)
    {
        var ct = TestContext.Current.CancellationToken;
        AddCourse(1, "445");
        AddCourse(2, "410");
        AddCourse(3, "420");
        AddPerson(100);
        AddRecord(1, courseId: 1, personId: 100);
        _context.CourseRelationships.Add(new CourseRelationship
        {
            ParentCourseId = 1,
            ChildCourseId = 2,
            RelationshipType = relationshipType
        });
        await _context.SaveChangesAsync(ct);

        var stats = await _service.GetDashboardStatsAsync(TermCode, ct: ct);
        var alerts = await _service.GetDataHygieneAlertsAsync(TermCode, ct: ct);

        Assert.Equal(3, stats.TotalCourses);
        Assert.Equal(1, stats.CoursesWithoutInstructors);
        Assert.Equal("3", Assert.Single(alerts, a => a.AlertType == "NoInstructors").EntityId);
    }

    // ── Cross-list alerts ──

    [Fact]
    public async Task CrossListAlerts_FlagEffortOnChild_ButNotClinicalEffort()
    {
        AddCourse(1, "100");
        AddCourse(2, "200");
        AddCourse(3, "300");
        _context.CourseRelationships.AddRange(
            new CourseRelationship { Id = 1, ParentCourseId = 1, ChildCourseId = 2, RelationshipType = "CrossList" },
            new CourseRelationship { Id = 2, ParentCourseId = 1, ChildCourseId = 3, RelationshipType = "CrossList" });
        AddPerson(100);
        AddRecord(1, courseId: 2, personId: 100);
        AddRecord(2, courseId: 3, personId: 100);
        _context.Records.Local.Single(r => r.Id == 2).EffortTypeId = "CLI";
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var alerts = await _service.GetDataHygieneAlertsAsync(TermCode, ct: TestContext.Current.CancellationToken);

        Assert.Equal("2", Assert.Single(alerts, a => a.AlertType == "CrossListChildEffort").EntityId);
    }

    [Fact]
    public async Task CrossListAlerts_FlagSelfImportLinks_ThatChangedEffort()
    {
        AddCourse(1, "100");
        AddCourse(2, "200");
        AddSelfImportLinkAudit(1, parentCourseId: 1, effortChanged: 2);
        AddSelfImportLinkAudit(2, parentCourseId: 2, effortChanged: 0);
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var alerts = await _service.GetDataHygieneAlertsAsync(TermCode, ct: TestContext.Current.CancellationToken);

        var alert = Assert.Single(alerts, a => a.AlertType == "CrossListSelfImport");
        Assert.Equal(("1", 2), (alert.EntityId, alert.RecordCount));
    }

    [Fact]
    public async Task CrossListAlerts_ShowNewSelfImportEffortAfterAnEarlierIgnore()
    {
        var ct = TestContext.Current.CancellationToken;
        AddCourse(1, "100");
        var earlier = DateTime.Now.AddHours(-1);
        AddSelfImportLinkAudit(1, parentCourseId: 1, effortChanged: 2, changedDate: earlier);
        await _context.SaveChangesAsync(ct);

        Assert.True(await _service.IgnoreAlertAsync(TermCode, "CrossListSelfImport", "1", ignoredBy: 100, ct: ct));
        var state = await _context.AlertStates.SingleAsync(ct);
        var later = state.IgnoredDate!.Value.AddMinutes(1);
        AddSelfImportLinkAudit(2, parentCourseId: 1, effortChanged: 0, changedDate: later);
        await _context.SaveChangesAsync(ct);

        var unchanged = await _service.GetDataHygieneAlertsAsync(TermCode, ct: ct);
        Assert.Equal("Ignored", Assert.Single(unchanged, a => a.AlertType == "CrossListSelfImport").Status);

        AddSelfImportLinkAudit(3, parentCourseId: 1, effortChanged: 1, changedDate: later);
        await _context.SaveChangesAsync(ct);

        var changed = await _service.GetDataHygieneAlertsAsync(TermCode, ct: ct);
        var alert = Assert.Single(changed, a => a.AlertType == "CrossListSelfImport");
        Assert.Equal(("Active", 3), (alert.Status, alert.RecordCount));
        Assert.Null(alert.ReviewedDate);
    }

    private void AddSelfImportLinkAudit(int id, int parentCourseId, int effortChanged, DateTime? changedDate = null) =>
        _context.Audits.Add(new Audit
        {
            Id = id,
            TableName = EffortAuditTables.Courses,
            RecordId = parentCourseId,
            TermCode = TermCode,
            Action = EffortAuditActions.CreateCourseRelationship,
            ChangedDate = changedDate ?? DateTime.Now,
            Changes = $$$"""{"Source":{"OldValue":null,"NewValue":"{{{CrossListService.SourceSelfImport}}}"},"EffortChanged":{"OldValue":null,"NewValue":"{{{effortChanged}}}"}}"""
        });

    public void Dispose()
    {
        _context.Dispose();
    }
}
