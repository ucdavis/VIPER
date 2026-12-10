using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Viper.Areas.Effort;
using Viper.Areas.Effort.Models.Entities;
using Viper.Areas.Effort.Services;
using Viper.Classes.SQLContext;
using Viper.Models.Courses;
using static Viper.Areas.Effort.Services.CrossListService;

namespace Viper.test.Effort;

/// <summary>
/// Unit tests for cross-list matching: family grouping, parent selection, and child effort.
/// </summary>
public sealed class CrossListServiceTests : IDisposable
{
    private readonly EffortDbContext _context;
    private readonly CoursesContext _coursesContext;
    private readonly CrossListService _service;

    private const int TestTermCode = 202410;
    private const int PriorTermCode = 202403;

    private static readonly IReadOnlySet<int> NoParents = new HashSet<int>();

    public CrossListServiceTests()
    {
        _context = new EffortDbContext(new DbContextOptionsBuilder<EffortDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options);
        _coursesContext = new CoursesContext(new DbContextOptionsBuilder<CoursesContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);
        _service = new CrossListService(_context, _coursesContext,
            Substitute.For<IEffortAuditService>(), Substitute.For<ILogger<CrossListService>>());
    }

    public void Dispose()
    {
        _context.Dispose();
        _coursesContext.Dispose();
    }

    private static CrossListCourse Course(int id, string subj, string crse, int enrollment, string seq = "001") =>
        new(id, $"1000{id}", subj, crse, seq, enrollment);

    private static List<BannerCrossList> Banner(string group, params CrossListCourse[] courses) =>
        courses.Select(c => new BannerCrossList(c.Crn, group, c.CourseCode)).ToList();

    #region BuildLinks

    [Fact]
    public void BuildLinks_PrefersSvmSubject_OverHigherEnrollment()
    {
        var apc = Course(1, "APC", "100", 11);
        var npb = Course(2, "NPB", "123", 29);

        var link = Assert.Single(BuildLinks([apc, npb], Banner("A0", apc, npb), [], NoParents));

        Assert.Equal(apc, link.Parent);
        Assert.Equal(npb, link.Child);
        Assert.Equal(CrossListType, link.RelationshipType);
        Assert.Equal(ReasonSvmSubject, link.Reason);
    }

    [Fact]
    public void BuildLinks_UsesMostRecentPriorTermParent_OverSvmSubject()
    {
        var epi = Course(1, "EPI", "277", 3);
        var phr = Course(2, "PHR", "277", 5);
        List<PriorCrossList> prior =
        [
            new(202203, "PHR 277", "EPI 277"),
            new(PriorTermCode, "EPI 277", "PHR 277")
        ];

        var link = Assert.Single(BuildLinks([epi, phr], Banner("K5", epi, phr), prior, NoParents));

        Assert.Equal(epi, link.Parent);
        Assert.Equal(ReasonPriorTerm, link.Reason);
        Assert.Equal(PriorTermCode, link.PriorTermCode);
    }

    [Fact]
    public void BuildLinks_FallsBackToHighestEnrollment_WhenNoSvmSubjectOrHistory()
    {
        var ent = Course(1, "ENT", "002", 12);
        var eve = Course(2, "EVE", "002", 16);

        var link = Assert.Single(BuildLinks([ent, eve], Banner("E0", ent, eve), [], NoParents));

        Assert.Equal(eve, link.Parent);
        Assert.Equal(ReasonEnrollment, link.Reason);
    }

    [Fact]
    public void BuildLinks_CountsEachCrnOnce_WhenComparingEnrollment()
    {
        var ent = Course(1, "ENT", "002", 12);
        var entOtherUnits = ent with { Id = 9 };
        var eve = Course(2, "EVE", "002", 16);

        var links = BuildLinks([ent, entOtherUnits, eve], Banner("E0", ent, eve), [], NoParents);

        Assert.Equal(2, links.Count);
        Assert.All(links, l => Assert.Equal(eve, l.Parent));
    }

    [Fact]
    public void BuildLinks_KeepsExistingParent_OverEveryOtherRule()
    {
        var apc = Course(1, "APC", "100", 11);
        var npb = Course(2, "NPB", "123", 29);

        var link = Assert.Single(BuildLinks([apc, npb], Banner("A0", apc, npb), [], new HashSet<int> { npb.Id }));

        Assert.Equal(npb, link.Parent);
        Assert.Equal(ReasonExistingLink, link.Reason);
    }

    [Fact]
    public void BuildLinks_NeverMakesAnExistingParentAChild()
    {
        var apc1 = Course(1, "APC", "100", 11, "A01");
        var apc2 = Course(2, "APC", "100", 11, "A02");
        var npb = Course(3, "NPB", "123", 29);

        var link = Assert.Single(BuildLinks([apc1, apc2, npb], Banner("A0", apc1, apc2, npb), [], new HashSet<int> { apc1.Id, apc2.Id }));

        Assert.Equal((apc1, npb), (link.Parent, link.Child));
    }

    [Fact]
    public void BuildLinks_MergesSectionGroups_UnderLowestSectionOfParentCourse()
    {
        // Banner groups each section pair separately; staff link all of them to APC 100-A01.
        var apc1 = Course(1, "APC", "100", 11, "A01");
        var apc2 = Course(2, "APC", "100", 15, "A02");
        var npb1 = Course(3, "NPB", "123", 29, "A01");
        var npb2 = Course(4, "NPB", "123", 24, "A02");
        var banner = Banner("A0", apc1, npb1).Concat(Banner("A1", apc2, npb2)).ToList();

        var links = BuildLinks([npb2, apc2, npb1, apc1], banner, [], NoParents);

        Assert.All(links, l => Assert.Equal(apc1, l.Parent));
        Assert.Equal(
            [(apc2, SectionType), (npb1, CrossListType), (npb2, CrossListType)],
            links.Select(l => (l.Child, l.RelationshipType)));
    }

    [Fact]
    public void BuildLinks_SkipsFamily_WhenPartnerCourseIsNotInTerm()
    {
        var apc = Course(1, "APC", "100", 11);
        var npb = Course(2, "NPB", "123", 29);

        Assert.Empty(BuildLinks([apc], Banner("A0", apc, npb), [], NoParents));
    }

    [Fact]
    public void BuildLinks_DoesNotLinkUnitVariantsOfTheParentCrn()
    {
        var apc = Course(1, "APC", "100", 11);
        var apcOtherUnits = apc with { Id = 9 };
        var npb = Course(2, "NPB", "123", 29);

        var link = Assert.Single(BuildLinks([apc, apcOtherUnits, npb], Banner("A0", apc, npb), [], NoParents));

        Assert.Equal(npb, link.Child);
    }

    #endregion

    #region ApplyAsync

    [Fact]
    public async Task ApplyAsync_LinksCourses_AndLeavesNoMergeableEffortOnTheChild()
    {
        var ct = TestContext.Current.CancellationToken;
        var apc = AddCourse(1, "APC", "100");
        var npb = AddCourse(2, "NPB", "123");
        AddBanner(apc, "A0");
        AddBanner(npb, "A0");
        AddPerson(10);
        AddPerson(11);
        AddPerson(12);
        // Same on both courses: the child copy is dropped
        AddRecord(100, apc, 10, "VAR", hours: 0);
        AddRecord(101, npb, 10, "VAR", hours: 0);
        // Only on the child: moved to the parent
        AddRecord(102, npb, 11, "LEC", hours: 8);
        // Different hours on each: left for staff
        AddRecord(103, apc, 12, "VAR", hours: 20);
        AddRecord(104, npb, 12, "VAR", hours: 60);
        // Same effort but the child has its own notes: left for staff
        AddPerson(13);
        AddRecord(105, apc, 13, "VAR", hours: 5);
        AddRecord(106, npb, 13, "VAR", hours: 5, notes: "Guest lecture");
        await _context.SaveChangesAsync(ct);
        await _coursesContext.SaveChangesAsync(ct);

        var result = await _service.ApplyAsync(TestTermCode, ct: ct);

        var relationship = Assert.Single(_context.CourseRelationships);
        Assert.Equal((apc.Id, npb.Id, CrossListType),
            (relationship.ParentCourseId, relationship.ChildCourseId, relationship.RelationshipType));
        Assert.DoesNotContain(_context.Records, r => r.Id == 101);
        var moved = await _context.Records.AsNoTracking().SingleAsync(r => r.Id == 102, ct);
        Assert.Equal((apc.Id, apc.Crn), (moved.CourseId, moved.Crn));
        Assert.Equal(npb.Id, (await _context.Records.AsNoTracking().SingleAsync(r => r.Id == 104, ct)).CourseId);
        Assert.Equal(npb.Id, (await _context.Records.AsNoTracking().SingleAsync(r => r.Id == 106, ct)).CourseId);
        Assert.Equal(2, result.Conflicts.Count);
        Assert.All(result.Conflicts, c => Assert.Contains("VAR effort on NPB 123-001 differs from APC 100-001", c));
    }

    [Fact]
    public async Task ApplyAsync_IsIdempotent_AndHonorsOnlyCrn()
    {
        var ct = TestContext.Current.CancellationToken;
        var apc = AddCourse(1, "APC", "100");
        var npb = AddCourse(2, "NPB", "123");
        var epi = AddCourse(3, "EPI", "206");
        var mpm = AddCourse(4, "MPM", "206");
        AddBanner(apc, "A0");
        AddBanner(npb, "A0");
        AddBanner(epi, "U6");
        AddBanner(mpm, "U6");
        await _context.SaveChangesAsync(ct);
        await _coursesContext.SaveChangesAsync(ct);

        var first = await _service.ApplyAsync(TestTermCode, npb.Crn, ct: ct);
        var second = await _service.ApplyAsync(TestTermCode, npb.Crn, ct: ct);

        Assert.Equal(npb.Id, Assert.Single(first.Links).Child.Id);
        Assert.Empty(second.Links);
        Assert.Single(_context.CourseRelationships);
    }

    [Fact]
    public async Task ApplyAsync_WithOnlyCrn_LinksTheWholeFamily()
    {
        // APC 100-A01/A02 were imported first; importing NPB 123 must also link APC 100-A02 as a section.
        var ct = TestContext.Current.CancellationToken;
        var apc1 = AddCourse(1, "APC", "100", "A01");
        var apc2 = AddCourse(2, "APC", "100", "A02");
        var npb = AddCourse(3, "NPB", "123", "A01");
        AddBanner(apc1, "A0");
        AddBanner(npb, "A0");
        AddBanner(apc2, "A1");
        // NPB 123-A02 is in Banner but not imported yet
        AddBanner(new EffortCourse { Crn = "10004", SubjCode = "NPB", CrseNumb = "123", SeqNumb = "A02" }, "A1");
        await _context.SaveChangesAsync(ct);
        await _coursesContext.SaveChangesAsync(ct);

        var result = await _service.ApplyAsync(TestTermCode, npb.Crn, ct: ct);

        Assert.Equal([apc2.Id, npb.Id], result.Links.Select(l => l.Child.Id).Order());
        Assert.All(result.Links, l => Assert.Equal(apc1.Id, l.Parent.Id));
    }

    [Fact]
    public async Task ApplyAsync_WithOnlyCrn_ReportsEffortLeftOnAnEarlierLinkedChild()
    {
        // NPB 123-A01 was linked by an earlier import that left differing effort on it; importing A02 must still report it.
        var ct = TestContext.Current.CancellationToken;
        var apc1 = AddCourse(1, "APC", "100", "A01");
        var npb1 = AddCourse(2, "NPB", "123", "A01");
        var npb2 = AddCourse(3, "NPB", "123", "A02");
        AddBanner(apc1, "A0");
        AddBanner(npb1, "A0");
        AddBanner(npb2, "A0");
        _context.CourseRelationships.Add(new CourseRelationship
        {
            ParentCourseId = apc1.Id,
            ChildCourseId = npb1.Id,
            RelationshipType = CrossListType
        });
        AddPerson(10);
        AddPerson(11);
        AddRecord(100, apc1, 10, "VAR", hours: 20);
        AddRecord(101, npb1, 10, "VAR", hours: 60);
        // An identical copy is not a conflict
        AddRecord(102, apc1, 11, "LEC", hours: 8);
        AddRecord(103, npb1, 11, "LEC", hours: 8);
        // A record moved here from A02 takes the parent's role, so the A01 copy with the old role now differs
        AddPerson(12);
        AddRecord(104, apc1, 12, "CLI", hours: 0, roleId: 1);
        AddRecord(105, npb2, 12, "LEC", hours: 8, roleId: 2);
        AddRecord(106, npb1, 12, "LEC", hours: 8, roleId: 2);
        await _context.SaveChangesAsync(ct);
        await _coursesContext.SaveChangesAsync(ct);

        var result = await _service.ApplyAsync(TestTermCode, npb2.Crn, ct: ct);

        Assert.Equal(npb2.Id, Assert.Single(result.Links).Child.Id);
        Assert.Equal(2, result.Conflicts.Count);
        Assert.Contains(result.Conflicts, c => c.Contains("VAR effort on NPB 123-A01 differs from APC 100-A01"));
        Assert.Contains(result.Conflicts, c => c.Contains("LEC effort on NPB 123-A01"));
        Assert.Equal(npb1.Id, (await _context.Records.AsNoTracking().SingleAsync(r => r.Id == 101, ct)).CourseId);
        Assert.Equal(2, await _context.CourseRelationships.CountAsync(ct));
    }

    [Fact]
    public async Task ApplyAsync_MovedRecord_TakesParentRole_NewModifiedDate_AndClearsVerification()
    {
        var ct = TestContext.Current.CancellationToken;
        var apc = AddCourse(1, "APC", "100");
        var npb = AddCourse(2, "NPB", "123");
        AddBanner(apc, "A0");
        AddBanner(npb, "A0");
        AddPerson(10);
        _context.Persons.Local.Single().EffortVerified = DateTime.Now;
        AddRecord(100, apc, 10, "VAR", hours: 0, roleId: 1);
        // Only on the child, with another role: moves and takes the parent's role
        AddRecord(101, npb, 10, "LEC", hours: 8, roleId: 2);
        await _context.SaveChangesAsync(ct);
        await _coursesContext.SaveChangesAsync(ct);

        await _service.ApplyAsync(TestTermCode, ct: ct);

        var moved = await _context.Records.AsNoTracking().SingleAsync(r => r.Id == 101, ct);
        Assert.Equal((apc.Id, 1), (moved.CourseId, moved.RoleId));
        Assert.NotNull(moved.ModifiedDate);
        Assert.Null((await _context.Records.AsNoTracking().SingleAsync(r => r.Id == 100, ct)).ModifiedDate);
        Assert.Null((await _context.Persons.AsNoTracking().SingleAsync(ct)).EffortVerified);
    }

    [Fact]
    public async Task ApplyAsync_MatchesEffortTypeIgnoringCase_AndKeepsADifferentRoleOnTheChild()
    {
        var ct = TestContext.Current.CancellationToken;
        var apc = AddCourse(1, "APC", "100");
        var npb = AddCourse(2, "NPB", "123");
        AddBanner(apc, "A0");
        AddBanner(npb, "A0");
        AddPerson(10);
        AddPerson(11);
        AddRecord(100, apc, 10, "LEC", hours: 8, roleId: 1);
        AddRecord(101, npb, 10, "lec", hours: 8, roleId: 1);
        AddRecord(102, apc, 11, "LEC", hours: 8, roleId: 1);
        AddRecord(103, npb, 11, "LEC", hours: 8, roleId: 2);
        await _context.SaveChangesAsync(ct);
        await _coursesContext.SaveChangesAsync(ct);

        var result = await _service.ApplyAsync(TestTermCode, ct: ct);

        Assert.False(await _context.Records.AnyAsync(r => r.Id == 101, ct));
        Assert.Equal(npb.Id, (await _context.Records.AsNoTracking().SingleAsync(r => r.Id == 103, ct)).CourseId);
        Assert.Single(result.Conflicts);
    }

    [Fact]
    public async Task ApplyAsync_LeavesClinicalEffortOnTheChild()
    {
        var ct = TestContext.Current.CancellationToken;
        var apc = AddCourse(1, "APC", "100");
        var npb = AddCourse(2, "NPB", "123");
        AddBanner(apc, "A0");
        AddBanner(npb, "A0");
        AddPerson(10);
        AddRecord(100, npb, 10, "CLI", hours: 0);
        // The parent's CLI role still sets the role a moved record takes
        AddRecord(101, apc, 10, "CLI", hours: 0, roleId: 1);
        AddRecord(102, npb, 10, "LEC", hours: 8, roleId: 2);
        // Identical to the record just moved, whose role changed: still a duplicate, not a conflict
        var npb2 = AddCourse(3, "NPB", "123", "A02");
        AddBanner(npb2, "A0");
        AddRecord(103, npb2, 10, "LEC", hours: 8, roleId: 2);
        await _context.SaveChangesAsync(ct);
        await _coursesContext.SaveChangesAsync(ct);

        var result = await _service.ApplyAsync(TestTermCode, ct: ct);

        Assert.Equal(2, result.Links.Count);
        Assert.Empty(result.Conflicts);
        Assert.False(await _context.Records.AnyAsync(r => r.Id == 103, ct));
        Assert.Equal(npb.Id, (await _context.Records.AsNoTracking().SingleAsync(r => r.Id == 100, ct)).CourseId);
        var moved = await _context.Records.AsNoTracking().SingleAsync(r => r.Id == 102, ct);
        Assert.Equal((apc.Id, 1), (moved.CourseId, moved.RoleId));
    }

    private EffortCourse AddCourse(int id, string subj, string crse, string seq = "001")
    {
        var course = new EffortCourse
        {
            Id = id,
            Crn = $"1000{id}",
            TermCode = TestTermCode,
            SubjCode = subj,
            CrseNumb = crse,
            SeqNumb = seq,
            Enrollment = 10,
            Units = 4,
            CustDept = "APC"
        };
        _context.Courses.Add(course);
        return course;
    }

    private void AddBanner(EffortCourse course, string group) =>
        _coursesContext.Baseinfos.Add(new Baseinfo
        {
            BaseinfoPkey = course.Crn,
            BaseinfoTermCode = TestTermCode.ToString(),
            BaseinfoSubjCode = course.SubjCode,
            BaseinfoCrseNumb = course.CrseNumb,
            BaseinfoSeqNumb = course.SeqNumb,
            BaseinfoCrn = course.Crn,
            BaseinfoTitle = "Course",
            BaseinfoUnitType = "F",
            BaseinfoUnitLow = 4,
            BaseinfoUnitHigh = 4,
            BaseinfoCollCode = "VM",
            BaseinfoDeptCode = course.SubjCode,
            BaseinfoXlistFlag = "Y",
            BaseinfoXlistGroup = group
        });

    private void AddPerson(int personId) =>
        _context.Persons.Add(new EffortPerson
        {
            PersonId = personId,
            TermCode = TestTermCode,
            FirstName = "FIRST",
            LastName = $"LAST{personId}"
        });

    private void AddRecord(int id, EffortCourse course, int personId, string effortType, int hours,
        string? notes = null, int roleId = 1) =>
        _context.Records.Add(new EffortRecord
        {
            Id = id,
            CourseId = course.Id,
            PersonId = personId,
            TermCode = TestTermCode,
            EffortTypeId = effortType,
            RoleId = roleId,
            Hours = hours,
            Notes = notes,
            Crn = course.Crn
        });

    #endregion
}
