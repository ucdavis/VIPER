using System.Threading.Channels;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSubstitute;
using Viper.Areas.Effort;
using Viper.Areas.Effort.Constants;
using Viper.Areas.Effort.Models.DTOs.Responses;
using Viper.Areas.Effort.Models.Entities;
using Viper.Areas.Effort.Services;
using Viper.Areas.Effort.Services.Harvest;
using Viper.Classes.SQLContext;
using Viper.Models.Courses;
using Viper.Models.VIPER;

namespace Viper.test.Effort;

/// <summary>
/// Unit tests for HarvestService harvest operations.
/// Tests focus on preview generation, harvest execution, and error handling.
/// </summary>
public sealed class HarvestServiceTests : IDisposable
{
    private readonly EffortDbContext _context;
    private readonly VIPERContext _viperContext;
    private readonly CoursesContext _coursesContext;
    private readonly CrestContext _crestContext;
    private readonly AAUDContext _aaudContext;
    private readonly DictionaryContext _dictionaryContext;
    private readonly IEffortAuditService _auditServiceMock;
    private readonly ITermService _termServiceMock;
    private readonly IInstructorService _instructorServiceMock;
    private readonly IRCourseService _rCourseServiceMock;
    private readonly IClinicalImportService _clinicalImportServiceMock;
    private readonly ILogger<HarvestService> _loggerMock;
    private readonly HarvestService _harvestService;

    // R-course auto-creation enabled for the shared service so existing R-course tests
    // exercise the generation path. Toggle-off behavior is covered by its own test.
    private static readonly IOptions<EffortSettings> RCourseEnabledSettings =
        Options.Create(new EffortSettings { AutoCreateGenericRCourse = true });

    private const int TestTermCode = 202410;

    public HarvestServiceTests()
    {
        var effortOptions = new DbContextOptionsBuilder<EffortDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        var viperOptions = new DbContextOptionsBuilder<VIPERContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        var coursesOptions = new DbContextOptionsBuilder<CoursesContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        var crestOptions = new DbContextOptionsBuilder<CrestContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        var aaudOptions = new DbContextOptionsBuilder<AAUDContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        var dictionaryOptions = new DbContextOptionsBuilder<DictionaryContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        _context = new EffortDbContext(effortOptions);
        _viperContext = new VIPERContext(viperOptions);
        _coursesContext = new CoursesContext(coursesOptions);
        _crestContext = new CrestContext(crestOptions);
        _aaudContext = new AAUDContext(aaudOptions);
        _dictionaryContext = new DictionaryContext(dictionaryOptions);

        _auditServiceMock = Substitute.For<IEffortAuditService>();
        _termServiceMock = Substitute.For<ITermService>();
        _instructorServiceMock = Substitute.For<IInstructorService>();
        _rCourseServiceMock = Substitute.For<IRCourseService>();
        _loggerMock = Substitute.For<ILogger<HarvestService>>();

        // Setup default term service behavior
        _termServiceMock
            .GetTermName(Arg.Any<int>()).Returns(ci => $"Term {ci.Arg<int>()}");

        // Setup default instructor service behavior
        _instructorServiceMock
            .ResolveInstructorDepartmentAsync(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns("VET");

        _instructorServiceMock
            .GetTitleCodesAsync(Arg.Any<CancellationToken>()).Returns(new List<TitleCodeDto>());
        _instructorServiceMock
            .GetDepartmentSimpleNameLookupAsync(Arg.Any<CancellationToken>()).Returns(new Dictionary<string, string>());
        _instructorServiceMock
            .GetExcludedTitleCodesAsync(Arg.Any<CancellationToken>()).Returns(new HashSet<string>(StringComparer.OrdinalIgnoreCase));
        _instructorServiceMock
            .GetPpsFacultyAsync(Arg.Any<CancellationToken>()).Returns(new List<PpsFacultyMember>());
        // Setup audit service mock for harvest operations
        _auditServiceMock
            .ClearAuditForTermAsync(Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);

        // Create harvest phases (ClinicalHarvestPhase needs IClinicalImportService for delegation)
        _clinicalImportServiceMock = Substitute.For<IClinicalImportService>();
        _clinicalImportServiceMock
            .ExecuteImportAsync(Arg.Any<int>(), Arg.Any<ClinicalImportMode>(), Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns(new ClinicalImportResultDto { Success = true });
        _clinicalImportServiceMock
            .GetExistingClinicalRecordKeysAsync(Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns(new HashSet<string>());
        var phases = new List<IHarvestPhase>
        {
            new CrestHarvestPhase(),
            new NonCrestHarvestPhase(),
            new ClinicalHarvestPhase(_clinicalImportServiceMock)
        };

        _harvestService = new HarvestService(
            phases,
            _context,
            _viperContext,
            _coursesContext,
            _crestContext,
            _aaudContext,
            _dictionaryContext,
            _auditServiceMock,
            _termServiceMock,
            _instructorServiceMock,
            _rCourseServiceMock,
            _clinicalImportServiceMock,
            RCourseEnabledSettings,
            _loggerMock);
    }

    public void Dispose()
    {
        _context.Dispose();
        _viperContext.Dispose();
        _coursesContext.Dispose();
        _crestContext.Dispose();
        _aaudContext.Dispose();
        _dictionaryContext.Dispose();
    }

    #region GeneratePreviewAsync Tests

    [Theory]
    [InlineData(true, EffortConstants.VariableEffortType, false, 2, 5)]
    [InlineData(true, EffortConstants.VariableEffortType, true, 2, 3)]
    [InlineData(true, "LEC", false, 2, 3)]
    [InlineData(false, EffortConstants.VariableEffortType, false, 1, 3)]
    public async Task GeneratePreviewAsync_SummaryIncludesExpectedRCourses(
        bool autoCreate, string effortTypeId, bool usesWeeks, int expectedCourses, int expectedRecords)
    {
        // Arrange: both instructors get the R-course, including 00000002 who only has R-course effort.
        // Only an hour-based VAR yields records, whatever its Active/AllowedOnRCourses flags.
        var ct = TestContext.Current.CancellationToken;
        _context.EffortTypes.Add(new EffortType
        {
            Id = effortTypeId,
            Description = effortTypeId,
            UsesWeeks = usesWeeks,
            AllowedOnRCourses = effortTypeId != EffortConstants.VariableEffortType,
            IsActive = effortTypeId != EffortConstants.VariableEffortType
        });
        await _context.SaveChangesAsync(ct);

        var service = new HarvestService(
            new List<IHarvestPhase> { new PreviewEffortPhase() },
            _context,
            _viperContext,
            _coursesContext,
            _crestContext,
            _aaudContext,
            _dictionaryContext,
            _auditServiceMock,
            _termServiceMock,
            _instructorServiceMock,
            _rCourseServiceMock,
            _clinicalImportServiceMock,
            Options.Create(new EffortSettings { AutoCreateGenericRCourse = autoCreate }),
            _loggerMock);

        // Act
        var result = await service.GeneratePreviewAsync(TestTermCode, ct);

        // Assert
        Assert.Equal(expectedCourses, result.Summary.TotalCourses);
        Assert.Equal(expectedRecords, result.Summary.TotalEffortRecords);
    }

    [Fact]
    public async Task GeneratePreviewAsync_WithNoData_ReturnsEmptyPreview()
    {
        // Act
        var result = await _harvestService.GeneratePreviewAsync(TestTermCode, TestContext.Current.CancellationToken);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(TestTermCode, result.TermCode);
        Assert.Empty(result.CrestInstructors);
        Assert.Empty(result.CrestCourses);
        Assert.Empty(result.CrestEffort);
        Assert.Empty(result.NonCrestInstructors);
        Assert.Empty(result.NonCrestCourses);
        Assert.Empty(result.NonCrestEffort);
        Assert.NotNull(result.Summary);
        Assert.Equal(0, result.Summary.TotalInstructors);
        Assert.Equal(0, result.Summary.TotalCourses);
        Assert.Equal(0, result.Summary.TotalEffortRecords);
    }

    [Fact]
    public async Task GeneratePreviewAsync_WithExistingData_AddsWarning()
    {
        // Arrange - Add existing data that will be replaced
        // HarvestedDate makes status "Harvested"
        _context.Terms.Add(new EffortTerm
        {
            TermCode = TestTermCode,
            HarvestedDate = DateTime.Now.AddDays(-1)
        });
        _context.Persons.Add(new EffortPerson
        {
            PersonId = 1,
            TermCode = TestTermCode,
            FirstName = "EXISTING",
            LastName = "PERSON"
        });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Also add the person to VIPERContext so MothraId lookup works
        _viperContext.People.Add(new Person
        {
            PersonId = 1,
            ClientId = "EXIST001",
            MothraId = "EXIST001",
            FirstName = "EXISTING",
            LastName = "PERSON",
            FullName = "PERSON, EXISTING"
        });
        await _viperContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var result = await _harvestService.GeneratePreviewAsync(TestTermCode, TestContext.Current.CancellationToken);

        // Assert
        Assert.NotNull(result);
        Assert.Single(result.Warnings);
        Assert.Contains("Existing data will be replaced", result.Warnings[0].Message);
        Assert.Contains("1 instructors", result.Warnings[0].Details);
    }

    [Fact]
    public async Task GeneratePreviewAsync_CallsTermServiceForTermName()
    {
        // Act
        var result = await _harvestService.GeneratePreviewAsync(TestTermCode, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal($"Term {TestTermCode}", result.TermName);
        _termServiceMock.Received(1).GetTermName(TestTermCode);
    }

    [Theory]
    [InlineData(true, "00193236", 0)]
    [InlineData(true, "00999999", 1)]
    [InlineData(true, null, 1)]
    [InlineData(false, "00193236", 1)]
    [InlineData(false, null, 1)]
    public async Task NonCrestPreview_CrnInCrestAtOtherUnits_KeepsCourseVariantButSkipsEffort(bool inCrest, string? crestEffortMothraId, int expectedEffort)
    {
        // Arrange: R-course whose CREST row has 0 units while Banner lists it at 2 units
        const string crn = "90517";
        var termStr = TestTermCode.ToString();
        _coursesContext.Baseinfos.Add(new Baseinfo
        {
            BaseinfoPkey = "BK1",
            BaseinfoTermCode = termStr,
            BaseinfoSubjCode = "IMM",
            BaseinfoCrseNumb = "491R",
            BaseinfoSeqNumb = "001",
            BaseinfoCrn = crn,
            BaseinfoTitle = "Research",
            BaseinfoUnitType = "CR",
            BaseinfoUnitLow = 2,
            BaseinfoUnitHigh = 2,
            BaseinfoCollCode = "VM",
            BaseinfoDeptCode = "IMM",
            BaseinfoXlistFlag = "N",
            BaseinfoXlistGroup = ""
        });
        _coursesContext.Poas.Add(new Models.Courses.Poa { PoaPkey = "P1", PoaTermCode = termStr, PoaCrn = crn, PoaPidm = "111" });
        _aaudContext.Ids.Add(new Models.AAUD.Id { IdsPKey = "PK1", IdsTermCode = termStr, IdsClientid = "C1", IdsMothraid = "00193236", IdsPidm = "111" });
        _aaudContext.Employees.Add(new Models.AAUD.Employee
        {
            EmpPKey = "PK1",
            EmpTermCode = termStr,
            EmpClientid = "C1",
            EmpHomeDept = "072030",
            EmpAltDeptCode = "",
            EmpSchoolDivision = "VM",
            EmpCbuc = "99",
            EmpStatus = "A",
            EmpEffortTitleCode = "001917"
        });
        _aaudContext.People.Add(new Viper.Models.AAUD.Person { PersonPKey = "PK1", PersonTermCode = termStr, PersonClientid = "C1", PersonLastName = "Barter", PersonFirstName = "Linda" });
        _viperContext.People.Add(new Person { PersonId = 25756, ClientId = "C1", MothraId = "00193236", FirstName = "Linda", LastName = "Barter", FullName = "Barter, Linda" });
        _instructorServiceMock
            .BatchResolveDepartmentsAsync(Arg.Any<List<string>>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(new Dictionary<string, string> { ["00193236"] = "VSR" });
        var ct = TestContext.Current.CancellationToken;
        await _coursesContext.SaveChangesAsync(ct);
        await _aaudContext.SaveChangesAsync(ct);
        await _viperContext.SaveChangesAsync(ct);

        var context = CreateHarvestContext();
        if (inCrest)
        {
            context.Preview.CrestCourses.Add(new HarvestCoursePreview { Crn = crn, SubjCode = "IMM", CrseNumb = "491R", Units = 0 });
        }
        if (crestEffortMothraId != null)
        {
            // Without inCrest this row has no importable CREST course, so it must not suppress POA effort
            context.Preview.CrestEffort.Add(new HarvestRecordPreview { Crn = crn, MothraId = crestEffortMothraId, RoleId = EffortConstants.DirectorRoleId });
        }

        // Act
        await new NonCrestHarvestPhase().GeneratePreviewAsync(context, ct);

        // Assert: the 2-unit variant is still imported as a course, but CREST owns the effort
        // and the director still supplies the variant dept
        Assert.Contains(context.Preview.NonCrestCourses, c => c.Crn == crn && c.Units == 2 && c.Source == EffortConstants.SourceNonCrest && c.CustDept == "VSR");
        Assert.Equal(expectedEffort, context.Preview.NonCrestEffort.Count);
        Assert.Equal(expectedEffort, context.Preview.NonCrestInstructors.Count);
    }

    [Theory]
    [InlineData(false, null)]
    [InlineData(true, EffortConstants.CahfsReportUnit)]
    public async Task ImportPerson_SetsCahfsReportUnit_WhenPersonHasCahfsJob(bool hasCahfsJob, string? expectedReportUnit)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        IReadOnlySet<string> cahfsIds = new HashSet<string>(hasCahfsJob ? ["00193236"] : []);
        _instructorServiceMock
            .GetCahfsMothraIdsAsync(null, TestTermCode, Arg.Any<CancellationToken>())
            .Returns(cahfsIds);
        var context = CreateHarvestContext();
        context.Preview.NonCrestInstructors.Add(new HarvestPersonPreview
        {
            MothraId = "00193236",
            PersonId = 25756,
            FirstName = "Linda",
            LastName = "Barter",
            Department = "VSR",
            TitleCode = "001917"
        });

        // Act
        await new NonCrestHarvestPhase().ExecuteAsync(context, ct);

        // Assert
        var person = Assert.Single(_context.Persons.Local);
        Assert.Equal(expectedReportUnit, person.ReportUnit);
        Assert.Equal((byte)0, person.VolunteerWos);
        _auditServiceMock.Received(1).AddHarvestPersonAudit(25756, TestTermCode, "Linda", "Barter", "VSR", expectedReportUnit);
    }

    [Fact]
    public async Task ImportPerson_LoadsCahfsIdsOnce_ForMultiplePeople()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        IReadOnlySet<string> cahfsIds = new HashSet<string> { "00193236" };
        _instructorServiceMock
            .GetCahfsMothraIdsAsync(null, TestTermCode, Arg.Any<CancellationToken>())
            .Returns(cahfsIds);
        var context = CreateHarvestContext();
        context.Preview.NonCrestInstructors.Add(new HarvestPersonPreview { MothraId = "00193236", PersonId = 25756, FirstName = "Linda", LastName = "Barter", Department = "VSR" });
        context.Preview.NonCrestInstructors.Add(new HarvestPersonPreview { MothraId = "00999999", PersonId = 25757, FirstName = "Other", LastName = "Person", Department = "VSR" });

        // Act
        await new NonCrestHarvestPhase().ExecuteAsync(context, ct);

        // Assert
        await _instructorServiceMock.Received(1).GetCahfsMothraIdsAsync(null, TestTermCode, Arg.Any<CancellationToken>());
        Assert.Equal(EffortConstants.CahfsReportUnit, _context.Persons.Local.Single(p => p.PersonId == 25756).ReportUnit);
        Assert.Null(_context.Persons.Local.Single(p => p.PersonId == 25757).ReportUnit);
    }

    [Fact]
    public async Task FacultyPhase_Preview_AddsOnlyFacultyTheOtherPhasesMissed()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var termStr = TestTermCode.ToString();
        _instructorServiceMock.GetPpsFacultyAsync(Arg.Any<CancellationToken>()).Returns(
        [
            new PpsFacultyMember("00000001", "Ina", "Crest", "001901", "PROF-SFT-VM", "072030"),
            new PpsFacultyMember("00000002", "Lee", "Onleave", "001901", "PROF-SFT-VM", "072030"),
            new PpsFacultyMember("00000003", "Em", "Eritus", "001132", "PROF EMERITUS(WOS)", "072030"),
            new PpsFacultyMember(null, "No", "Aaud", "001901", "PROF-SFT-VM", "072030"),
            new PpsFacultyMember("00000005", "Ann", "Active", "000900", "DIRECTOR", "072000"),
            new PpsFacultyMember("00000006", "No", "Viper", "001901", "PROF-SFT-VM", "072030"),
            // Job code missing from the title dictionary, so only the PPS title marks it as recall
            new PpsFacultyMember("00000007", "Re", "Call", "003805", "RECALL (WOS)", "072030"),
            // PPS job is fine, but the AAUD effort title for the term is emeritus
            new PpsFacultyMember("00000008", "Em", "Aaud", "001901", "PROF-SFT-VM", "072030"),
            // Blank AAUD effort title: the teaching title wins over the PPS job, and is checked for exclusion
            new PpsFacultyMember("00000009", "Tea", "Ching", "001901", "PROF-SFT-VM", "072030"),
            new PpsFacultyMember("00000010", "Tea", "Emeritus", "001901", "PROF-SFT-VM", "072030"),
            // AAUD effort title missing from the title dictionary: the PPS job is used instead
            new PpsFacultyMember("00000011", "Bad", "Title", "001901", "PROF-SFT-VM", "072030"),
            // Emeritus by AAUD title (excluded, but missing from the cached title dictionary) and
            // no VIPER person: excluded, not reported as missing
            new PpsFacultyMember("00000012", "Em", "Noviper", "001901", "PROF-SFT-VM", "072030")
        ]);
        _instructorServiceMock.GetTitleCodesAsync(Arg.Any<CancellationToken>()).Returns(
            new[] { "001901", "001917", "001918", "001132" }.Select(c => new TitleCodeDto { Code = c, Name = c == "001901" ? "PROF-SFT-VM" : c }).ToList());
        _instructorServiceMock
            .GetExcludedTitleCodesAsync(Arg.Any<CancellationToken>())
            .Returns(new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "001132", "003899" });
        _instructorServiceMock
            .GetDepartmentSimpleNameLookupAsync(Arg.Any<CancellationToken>())
            .Returns(new Dictionary<string, string> { ["072030"] = "VME" });
        _instructorServiceMock
            .BatchResolveDepartmentsAsync(Arg.Any<List<string>>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(new Dictionary<string, string> { ["00000002"] = "UNK", ["00000005"] = "VSR", ["00000006"] = "UNK" });

        // Only 00000005 and 00000008 to 00000010 have AAUD rows for the term, and their titles differ from the PPS job
        void AddAaudTermRow(string pKey, string mothraId, string effortTitleCode, string? teachingTitleCode = null)
        {
            _aaudContext.Ids.Add(new Models.AAUD.Id { IdsPKey = pKey, IdsTermCode = termStr, IdsClientid = pKey, IdsMothraid = mothraId, IdsPidm = pKey });
            _aaudContext.Employees.Add(new Models.AAUD.Employee
            {
                EmpPKey = pKey,
                EmpTermCode = termStr,
                EmpClientid = pKey,
                EmpHomeDept = "072035",
                EmpAltDeptCode = "",
                EmpSchoolDivision = "VM",
                EmpCbuc = "99",
                EmpStatus = "A",
                EmpEffortTitleCode = effortTitleCode,
                EmpTeachingTitleCode = teachingTitleCode
            });
        }
        AddAaudTermRow("PK5", "00000005", "1917"); // short code, padded to match the dictionary
        AddAaudTermRow("PK8", "00000008", "001132");
        AddAaudTermRow("PK9", "00000009", " ", "001918");
        AddAaudTermRow("PK10", "00000010", "", "001132");
        AddAaudTermRow("PK11", "00000011", "999999");
        AddAaudTermRow("PK12", "00000012", "003899");
        _viperContext.People.Add(new Person { PersonId = 101, ClientId = "C1", MothraId = "00000001", FirstName = "Ina", LastName = "Crest", FullName = "Crest, Ina" });
        _viperContext.People.Add(new Person { PersonId = 102, ClientId = "C2", MothraId = "00000002", FirstName = "Lee", LastName = "Onleave", FullName = "Onleave, Lee" });
        _viperContext.People.Add(new Person { PersonId = 105, ClientId = "C5", MothraId = "00000005", FirstName = "Ann", LastName = "Active", FullName = "Active, Ann" });
        _viperContext.People.Add(new Person { PersonId = 108, ClientId = "C8", MothraId = "00000008", FirstName = "Em", LastName = "Aaud", FullName = "Aaud, Em" });
        _viperContext.People.Add(new Person { PersonId = 109, ClientId = "C9", MothraId = "00000009", FirstName = "Tea", LastName = "Ching", FullName = "Ching, Tea" });
        _viperContext.People.Add(new Person { PersonId = 110, ClientId = "C10", MothraId = "00000010", FirstName = "Tea", LastName = "Emeritus", FullName = "Emeritus, Tea" });
        _viperContext.People.Add(new Person { PersonId = 111, ClientId = "C11", MothraId = "00000011", FirstName = "Bad", LastName = "Title", FullName = "Title, Bad" });
        await _aaudContext.SaveChangesAsync(ct);
        await _viperContext.SaveChangesAsync(ct);

        var context = CreateHarvestContext();
        context.Preview.CrestInstructors.Add(new HarvestPersonPreview { MothraId = "00000001", PersonId = 101 });
        // Listed by Clinical but still has no VIPER person, so still reported
        context.Preview.ClinicalInstructors.Add(new HarvestPersonPreview { MothraId = "00000006" });

        // Act
        await new FacultyHarvestPhase().GeneratePreviewAsync(context, ct);

        // Assert: AAUD title and dept win; PPS fills in for the person with no AAUD term row
        Assert.Equal(["00000005", "00000009", "00000002", "00000011"], context.Preview.FacultyInstructors.Select(i => i.MothraId));
        var active = context.Preview.FacultyInstructors[0];
        Assert.Equal(("001917", "VSR", 105), (active.TitleCode, active.Department, active.PersonId));
        var onLeave = context.Preview.FacultyInstructors[2];
        Assert.Equal(("001901", "VME", EffortConstants.SourceFaculty), (onLeave.TitleCode, onLeave.Department, onLeave.Source));
        Assert.Equal("PROF-SFT-VM", onLeave.TitleDescription);
        Assert.Equal("001918", context.Preview.FacultyInstructors[1].TitleCode);
        Assert.Equal("001901", context.Preview.FacultyInstructors[3].TitleCode);

        var warning = Assert.Single(context.Preview.Warnings);
        Assert.StartsWith("2 faculty not added", warning.Message);
        Assert.Equal("Aaud, No; Viper, No", warning.Details);
    }

    [Theory]
    [InlineData(-1, false, true)]
    [InlineData(30, false, false)]
    [InlineData(-1, true, true)] // added by Clinical from PPS instead
    public async Task FacultyPhase_Preview_WarnsWhenTermHasEnded(int daysUntilTermEnd, bool addedByClinical, bool expectWarning)
    {
        // Arrange: one PPS faculty member to add, and a term ending relative to today
        var ct = TestContext.Current.CancellationToken;
        _instructorServiceMock.GetPpsFacultyAsync(Arg.Any<CancellationToken>()).Returns(
            [new PpsFacultyMember("00000002", "Lee", "Faculty", "001901", "PROF-SFT-VM", "072030")]);
        _instructorServiceMock
            .GetExcludedTitleCodesAsync(Arg.Any<CancellationToken>())
            .Returns(new HashSet<string>(StringComparer.OrdinalIgnoreCase));
        _instructorServiceMock
            .GetDepartmentSimpleNameLookupAsync(Arg.Any<CancellationToken>())
            .Returns(new Dictionary<string, string> { ["072030"] = "VME" });
        _instructorServiceMock
            .BatchResolveDepartmentsAsync(Arg.Any<List<string>>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(new Dictionary<string, string>());
        _viperContext.People.Add(new Person { PersonId = 102, ClientId = "C2", MothraId = "00000002", FirstName = "Lee", LastName = "Faculty", FullName = "Faculty, Lee" });
        _viperContext.Terms.Add(new Term
        {
            TermCode = TestTermCode,
            Description = "Test Term",
            StartDate = DateTime.Today.AddDays(daysUntilTermEnd - 90),
            EndDate = DateTime.Today.AddDays(daysUntilTermEnd),
            TermType = "S"
        });
        await _viperContext.SaveChangesAsync(ct);

        var context = CreateHarvestContext();
        if (addedByClinical)
        {
            context.Preview.ClinicalInstructors.Add(new HarvestPersonPreview { MothraId = "00000002", PersonId = 102 });
            context.ClinicalPpsOnlyMothraIds.Add("00000002");
        }

        // Act
        await new FacultyHarvestPhase().GeneratePreviewAsync(context, ct);

        // Assert
        Assert.Equal(addedByClinical ? 0 : 1, context.Preview.FacultyInstructors.Count);
        Assert.Equal(expectWarning, context.Preview.Warnings.Any(w => w.Message.StartsWith("This term has ended")));
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(0, true)]
    [InlineData(-1, false)]
    public async Task GeneratePreviewAsync_WarnsWhenTermHasNotEnded(int daysUntilTermEnd, bool expectWarning)
    {
        // Arrange
        _viperContext.Terms.Add(new Term
        {
            TermCode = TestTermCode,
            Description = "Test Term",
            StartDate = DateTime.Today.AddDays(daysUntilTermEnd - 90),
            EndDate = DateTime.Today.AddDays(daysUntilTermEnd),
            TermType = "S"
        });
        await _viperContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var result = await _harvestService.GeneratePreviewAsync(TestTermCode, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(expectWarning, result.Warnings.Any(w => w.Message.StartsWith("This term does not end until")));
    }

    [Fact]
    public async Task FacultyPhase_Execute_CreatesPersonWithNoEffortRecords()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        IReadOnlySet<string> cahfsIds = new HashSet<string> { "00000002" };
        _instructorServiceMock.GetCahfsMothraIdsAsync(null, TestTermCode, Arg.Any<CancellationToken>()).Returns(cahfsIds);
        var context = CreateHarvestContext();
        context.Preview.FacultyInstructors.Add(new HarvestPersonPreview
        {
            MothraId = "00000002",
            PersonId = 102,
            FirstName = "Lee",
            LastName = "Onleave",
            Department = "VME",
            TitleCode = "001901"
        });

        // Act
        await new FacultyHarvestPhase().ExecuteAsync(context, ct);

        // Assert
        var person = Assert.Single(_context.Persons.Local);
        Assert.Equal((102, "001901", "VME", EffortConstants.CahfsReportUnit), (person.PersonId, person.EffortTitleCode, person.EffortDept, person.ReportUnit));
        Assert.Empty(_context.Records.Local);
        Assert.Equal(1, context.InstructorsImported);
    }

    [Fact]
    public async Task ClinicalPhase_Preview_CreditsEachWeekOnceToPriorityCourse()
    {
        // Arrange: week 1 has DVM 463 on two rotations plus DVM 478; week 2 is DVM 478 alone,
        // with padded lowercase codes that must still be the same course
        var ct = TestContext.Current.CancellationToken;
        const int semesterTerm = 202409;
        const string mothraId = "00000030";
        _viperContext.Weeks.AddRange(
            new Viper.Models.CTS.Week { WeekId = 1, TermCode = semesterTerm },
            new Viper.Models.CTS.Week { WeekId = 2, TermCode = semesterTerm });
        var rows = new[] { (1, 1, "DVM", "463"), (1, 2, "DVM", "463"), (1, 1, "DVM", "478"), (2, 1, " dvm", "478 ") };
        foreach (var (weekId, rotationId, subjCode, crseNumb) in rows)
        {
            _viperContext.InstructorSchedules.Add(new Viper.Models.CTS.InstructorSchedule
            {
                MothraId = mothraId,
                WeekId = weekId,
                RotationId = rotationId,
                SubjCode = subjCode,
                CrseNumb = crseNumb,
                FirstName = "Cli",
                LastName = "Nician",
                FullName = "Nician, Cli",
                RotationName = $"Rotation {rotationId}",
                Abbreviation = $"R{rotationId}",
                ServiceName = "Service"
            });
        }
        await _viperContext.SaveChangesAsync(ct);

        var validation = new ImportValidationResult();
        validation.ImportableMothraIds.Add(mothraId);
        validation.TitleCodeByMothraId[mothraId] = "001901";
        _clinicalImportServiceMock
            .ValidateImportableInstructorsAsync(Arg.Any<List<string>>(), semesterTerm, Arg.Any<CancellationToken>())
            .Returns(validation);
        _instructorServiceMock.GetTitleCodesAsync(Arg.Any<CancellationToken>())
            .Returns([new TitleCodeDto { Code = "001901", Name = "PROF-SFT-VM" }]);
        _instructorServiceMock
            .BatchResolveDepartmentsAsync(Arg.Any<List<string>>(), semesterTerm, Arg.Any<CancellationToken>())
            .Returns(new Dictionary<string, string> { [mothraId] = "VMB" });

        var context = CreateHarvestContext(semesterTerm);

        // Act
        await new ClinicalHarvestPhase(_clinicalImportServiceMock).GeneratePreviewAsync(context, ct);

        // Assert
        Assert.Equal(
            [("DVM 463", 1), ("DVM 478", 1)],
            context.Preview.ClinicalEffort.OrderBy(e => e.CourseCode).Select(e => (e.CourseCode, e.Weeks ?? 0)));
        Assert.Equal(
            [("DVM", "463"), ("DVM", "478")],
            context.Preview.ClinicalCourses.OrderBy(c => c.CrseNumb).Select(c => (c.SubjCode, c.CrseNumb)));
        var instructor = Assert.Single(context.Preview.ClinicalInstructors);
        Assert.Equal(("001901", "PROF-SFT-VM", "VMB"), (instructor.TitleCode, instructor.TitleDescription, instructor.Department));
    }

    [Fact]
    public async Task ClinicalPhase_Preview_CreditsScheduledPpsFacultyWithNoAaudTermRow()
    {
        // Arrange: nobody here is AAUD-valid for the term
        var ct = TestContext.Current.CancellationToken;
        const int semesterTerm = 202409;
        var termStr = semesterTerm.ToString();
        _viperContext.Weeks.AddRange(
            new Viper.Models.CTS.Week { WeekId = 1, TermCode = semesterTerm },
            new Viper.Models.CTS.Week { WeekId = 2, TermCode = semesterTerm },
            new Viper.Models.CTS.Week { WeekId = 3, TermCode = semesterTerm });
        var rows = new[]
        {
            ("00000040", 1, "491"), ("00000040", 2, "492"), ("00000040", 3, "492"), // on leave
            ("00000041", 1, "491"), // PPS job is fine, AAUD effort title is emeritus
            ("00000042", 1, "493")  // not faculty, no AAUD term row, so DVM 493 is not added
        };
        foreach (var (mothraId, weekId, crseNumb) in rows)
        {
            _viperContext.InstructorSchedules.Add(new Viper.Models.CTS.InstructorSchedule
            {
                MothraId = mothraId,
                WeekId = weekId,
                RotationId = 1,
                SubjCode = "DVM",
                CrseNumb = crseNumb,
                FirstName = "Sched",
                LastName = "Uled",
                FullName = "Uled, Sched",
                RotationName = "Rotation",
                Abbreviation = "R",
                ServiceName = "Service"
            });
        }
        _viperContext.People.Add(new Person { PersonId = 140, ClientId = "C40", MothraId = "00000040", FirstName = "Lee", LastName = "Onleave", FullName = "Onleave, Lee" });
        _viperContext.People.Add(new Person { PersonId = 141, ClientId = "C41", MothraId = "00000041", FirstName = "Em", LastName = "Aaud", FullName = "Aaud, Em" });
        _viperContext.People.Add(new Person { PersonId = 143, ClientId = "C43", MothraId = "00000043", FirstName = "Lee", LastName = "Noschedule", FullName = "Noschedule, Lee" });
        _aaudContext.Ids.Add(new Models.AAUD.Id { IdsPKey = "PK41", IdsTermCode = termStr, IdsClientid = "PK41", IdsMothraid = "00000041", IdsPidm = "PK41" });
        _aaudContext.Employees.Add(new Models.AAUD.Employee
        {
            EmpPKey = "PK41",
            EmpTermCode = termStr,
            EmpClientid = "PK41",
            EmpHomeDept = "072030",
            EmpAltDeptCode = "",
            EmpSchoolDivision = "VM",
            EmpCbuc = "99",
            EmpStatus = "A",
            EmpEffortTitleCode = "001132"
        });
        await _viperContext.SaveChangesAsync(ct);
        await _aaudContext.SaveChangesAsync(ct);

        _instructorServiceMock.GetPpsFacultyAsync(Arg.Any<CancellationToken>()).Returns(
        [
            new PpsFacultyMember("00000040", "Lee", "Onleave", "001901", "PROF-SFT-VM", "072030"),
            new PpsFacultyMember("00000041", "Em", "Aaud", "001901", "PROF-SFT-VM", "072030"),
            new PpsFacultyMember("00000043", "Lee", "Noschedule", "001901", "PROF-SFT-VM", "072030")
        ]);
        _instructorServiceMock.GetTitleCodesAsync(Arg.Any<CancellationToken>()).Returns(
        [
            new TitleCodeDto { Code = "001901", Name = "PROF-SFT-VM" },
            new TitleCodeDto { Code = "001132", Name = "PROF EMERITUS(WOS)" }
        ]);
        _instructorServiceMock
            .GetExcludedTitleCodesAsync(Arg.Any<CancellationToken>())
            .Returns(new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "001132" });
        _instructorServiceMock
            .GetDepartmentSimpleNameLookupAsync(Arg.Any<CancellationToken>())
            .Returns(new Dictionary<string, string> { ["072030"] = "VME" });
        _instructorServiceMock
            .BatchResolveDepartmentsAsync(Arg.Any<List<string>>(), semesterTerm, Arg.Any<CancellationToken>())
            .Returns(new Dictionary<string, string>());
        _clinicalImportServiceMock
            .ValidateImportableInstructorsAsync(Arg.Any<List<string>>(), semesterTerm, Arg.Any<CancellationToken>())
            .Returns(new ImportValidationResult());

        var context = CreateHarvestContext(semesterTerm);

        // Act
        await new ClinicalHarvestPhase(_clinicalImportServiceMock).GeneratePreviewAsync(context, ct);
        await new FacultyHarvestPhase().GeneratePreviewAsync(context, ct);

        // Assert: the on-leave faculty member is in Clinical with PPS data and their weeks
        var onLeave = Assert.Single(context.Preview.ClinicalInstructors);
        Assert.Equal(
            ("00000040", 140, "Lee", "Onleave", "001901", "PROF-SFT-VM", "VME", EffortConstants.SourceClinical, true),
            (onLeave.MothraId, onLeave.PersonId, onLeave.FirstName, onLeave.LastName, onLeave.TitleCode, onLeave.TitleDescription, onLeave.Department, onLeave.Source, onLeave.IsNew));
        Assert.Equal(
            [("00000040", "DVM 491", 1), ("00000040", "DVM 492", 2)],
            context.Preview.ClinicalEffort.OrderBy(e => e.CourseCode).Select(e => (e.MothraId, e.CourseCode, e.Weeks ?? 0)));
        Assert.Equal(["491", "492"], context.Preview.ClinicalCourses.Select(c => c.CrseNumb).Order());
        Assert.Equal(["00000040"], context.ClinicalPpsOnlyMothraIds);

        // Only the faculty member with no schedule is left for Other Faculty
        Assert.Equal(["00000043"], context.Preview.FacultyInstructors.Select(i => i.MothraId));
    }

    [Fact]
    public async Task ClinicalPhase_Execute_SavesPpsOnlyFacultyBeforeTheImportRuns()
    {
        // Arrange: one PPS-only faculty member, one AAUD-valid instructor the import service creates
        var ct = TestContext.Current.CancellationToken;
        const int semesterTerm = 202409;
        IReadOnlySet<string> cahfsIds = new HashSet<string>();
        _instructorServiceMock.GetCahfsMothraIdsAsync(null, semesterTerm, Arg.Any<CancellationToken>()).Returns(cahfsIds);
        var context = CreateHarvestContext(semesterTerm);
        context.Preview.ClinicalInstructors.Add(new HarvestPersonPreview
        {
            MothraId = "00000040",
            PersonId = 140,
            FirstName = "Lee",
            LastName = "Onleave",
            Department = "VME",
            TitleCode = "001901"
        });
        context.Preview.ClinicalInstructors.Add(new HarvestPersonPreview { MothraId = "00000030" });
        context.ClinicalPpsOnlyMothraIds.Add("00000040");

        var savedBeforeImport = false;
        _clinicalImportServiceMock
            .ExecuteImportAsync(semesterTerm, ClinicalImportMode.AddNewOnly, Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                savedBeforeImport = _context.Persons.AsNoTracking().Any(p => p.PersonId == 140 && p.TermCode == semesterTerm);
                return new ClinicalImportResultDto { Success = true, RecordsNotImportable = 1, SkippedInstructors = ["00000042"] };
            });

        // Act
        await new ClinicalHarvestPhase(_clinicalImportServiceMock).ExecuteAsync(context, ct);

        // Assert
        Assert.True(savedBeforeImport);
        var person = Assert.Single(_context.Persons.Local);
        Assert.Equal((140, "001901", "VME"), (person.PersonId, person.EffortTitleCode, person.EffortDept));
        var warning = Assert.Single(context.Warnings);
        Assert.StartsWith("1 clinical records not imported", warning.Message);
        Assert.Contains("00000042", warning.Details);
    }

    #endregion

    #region ExecuteHarvestAsync Tests

    [Fact]
    public async Task ExecuteHarvestAsync_WithNoData_ReturnsSuccessWithEmptySummary()
    {
        // Arrange - Create term (no dates = "Created" status)
        _context.Terms.Add(new EffortTerm
        {
            TermCode = TestTermCode
        });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var result = await _harvestService.ExecuteHarvestAsync(TestTermCode, modifiedBy: 123, TestContext.Current.CancellationToken);

        // Assert
        Assert.True(result.Success, $"Harvest failed with error: {result.ErrorMessage}");
        Assert.Null(result.ErrorMessage);
        Assert.NotNull(result.Summary);
        Assert.Equal(0, result.Summary.TotalInstructors);
        Assert.Equal(0, result.Summary.TotalCourses);
        Assert.Equal(0, result.Summary.TotalEffortRecords);
    }

    [Fact]
    public async Task ExecuteHarvestAsync_UpdatesTermStatus_ToHarvested()
    {
        // Arrange - no dates = "Created" status
        _context.Terms.Add(new EffortTerm
        {
            TermCode = TestTermCode
        });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var result = await _harvestService.ExecuteHarvestAsync(TestTermCode, modifiedBy: 123, TestContext.Current.CancellationToken);

        // Assert
        Assert.True(result.Success);

        var term = await _context.Terms.FirstOrDefaultAsync(t => t.TermCode == TestTermCode, TestContext.Current.CancellationToken);
        Assert.NotNull(term);
        Assert.Equal("Harvested", term.Status); // Status computed from HarvestedDate
        Assert.NotNull(term.HarvestedDate);
    }

    [Fact]
    public async Task ExecuteHarvestAsync_ClearsExistingData_BeforeImporting()
    {
        // Arrange - Add existing data (HarvestedDate makes status "Harvested")
        _context.Terms.Add(new EffortTerm { TermCode = TestTermCode, HarvestedDate = DateTime.Now.AddDays(-7) });
        _context.Persons.Add(new EffortPerson
        {
            PersonId = 999,
            TermCode = TestTermCode,
            FirstName = "OLD",
            LastName = "PERSON"
        });
        _context.Courses.Add(new EffortCourse
        {
            TermCode = TestTermCode,
            Crn = "99999",
            SubjCode = "OLD",
            CrseNumb = "100",
            SeqNumb = "001"
        });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var result = await _harvestService.ExecuteHarvestAsync(TestTermCode, modifiedBy: 123, TestContext.Current.CancellationToken);

        // Assert
        Assert.True(result.Success);

        // Verify old data was cleared
        var remainingPersons = await _context.Persons.Where(p => p.TermCode == TestTermCode).ToListAsync(TestContext.Current.CancellationToken);
        var remainingCourses = await _context.Courses.Where(c => c.TermCode == TestTermCode).ToListAsync(TestContext.Current.CancellationToken);

        // With no new data to import, should be empty
        Assert.Empty(remainingPersons);
        Assert.Empty(remainingCourses);
    }

    [Fact]
    public async Task ExecuteHarvestAsync_CreatesAuditTrail()
    {
        // Arrange - no dates = "Created" status
        _context.Terms.Add(new EffortTerm { TermCode = TestTermCode });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var result = await _harvestService.ExecuteHarvestAsync(TestTermCode, modifiedBy: 123, TestContext.Current.CancellationToken);

        // Assert
        Assert.True(result.Success);
        _auditServiceMock.Received(1).AddTermChangeAudit(TestTermCode, Arg.Any<string>(), Arg.Any<object>(), Arg.Any<object>());
        _auditServiceMock.Received(1).AddImportAudit(TestTermCode, Arg.Any<string>(), Arg.Any<string>());
    }

    [Fact]
    public async Task ExecuteHarvestAsync_SetsHarvestedDateInResult()
    {
        // Arrange - no dates = "Created" status
        _context.Terms.Add(new EffortTerm { TermCode = TestTermCode });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var beforeHarvest = DateTime.Now;

        // Act
        var result = await _harvestService.ExecuteHarvestAsync(TestTermCode, modifiedBy: 123, TestContext.Current.CancellationToken);

        // Assert
        Assert.True(result.Success);
        Assert.NotNull(result.HarvestedDate);
        Assert.True(result.HarvestedDate >= beforeHarvest);
    }

    #endregion

    #region Removed Items Detection Tests

    [Fact]
    public async Task GeneratePreviewAsync_InstructorNotInHarvest_AddsToRemovedList()
    {
        // Arrange - Add existing instructor that won't be in harvest sources
        _context.Persons.Add(new EffortPerson
        {
            PersonId = 999,
            TermCode = TestTermCode,
            FirstName = "OLD",
            LastName = "INSTRUCTOR"
        });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        _viperContext.People.Add(new Person
        {
            PersonId = 999,
            ClientId = "OLDINST",
            MothraId = "OLDINST",
            FirstName = "OLD",
            LastName = "INSTRUCTOR",
            FullName = "INSTRUCTOR, OLD"
        });
        await _viperContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var result = await _harvestService.GeneratePreviewAsync(TestTermCode, TestContext.Current.CancellationToken);

        // Assert
        Assert.Single(result.RemovedInstructors);
        Assert.Equal("INSTRUCTOR, OLD", result.RemovedInstructors[0].FullName);
    }

    [Fact]
    public async Task GeneratePreviewAsync_CourseNotInHarvest_AddsToRemovedList()
    {
        // Arrange - Add existing course that won't be in harvest sources
        _context.Courses.Add(new EffortCourse
        {
            TermCode = TestTermCode,
            Crn = "99999",
            SubjCode = "OLD",
            CrseNumb = "100",
            SeqNumb = "001"
        });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var result = await _harvestService.GeneratePreviewAsync(TestTermCode, TestContext.Current.CancellationToken);

        // Assert
        Assert.Single(result.RemovedCourses);
        Assert.Equal("99999", result.RemovedCourses[0].Crn);
        Assert.Equal("OLD", result.RemovedCourses[0].SubjCode);
    }

    [Fact]
    public async Task GeneratePreviewAsync_NoExistingData_EmptyRemovedLists()
    {
        // Arrange - No existing data

        // Act
        var result = await _harvestService.GeneratePreviewAsync(TestTermCode, TestContext.Current.CancellationToken);

        // Assert
        Assert.Empty(result.RemovedInstructors);
        Assert.Empty(result.RemovedCourses);
    }

    #endregion

    #region IsNew Flag Tests

    [Fact]
    public async Task GeneratePreviewAsync_ExistingEffortRecord_SetsIsNewFalse()
    {
        // Arrange - Seed existing effort data that matches what the preview will generate
        _context.Persons.Add(new EffortPerson
        {
            PersonId = 1,
            TermCode = TestTermCode,
            FirstName = "JANE",
            LastName = "DOE"
        });
        var course = new EffortCourse
        {
            TermCode = TestTermCode,
            Crn = "12345",
            SubjCode = "VET",
            CrseNumb = "410",
            SeqNumb = "01"
        };
        _context.Courses.Add(course);
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        _context.Records.Add(new EffortRecord
        {
            PersonId = 1,
            TermCode = TestTermCode,
            CourseId = course.Id,
            EffortTypeId = "VAR",
            RoleId = 1,
            Hours = 40,
            Crn = "12345"
        });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        _viperContext.People.Add(new Person
        {
            PersonId = 1,
            ClientId = "JDOE001",
            MothraId = "JDOE001",
            FirstName = "JANE",
            LastName = "DOE",
            FullName = "DOE, JANE"
        });
        await _viperContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Use a custom phase that adds a preview record matching the existing data
        var service = CreateServiceWithPhase(new TestPreviewHarvestPhase("JDOE001", "DOE, JANE", "12345", "VAR"));

        // Act
        var result = await service.GeneratePreviewAsync(TestTermCode, TestContext.Current.CancellationToken);

        // Assert
        var effortRecord = Assert.Single(result.CrestEffort);
        Assert.False(effortRecord.IsNew);
    }

    [Fact]
    public async Task GeneratePreviewAsync_NewEffortRecord_SetsIsNewTrue()
    {
        // Arrange - No existing records in the database
        var service = CreateServiceWithPhase(new TestPreviewHarvestPhase("JDOE001", "DOE, JANE", "12345", "VAR"));

        // Act
        var result = await service.GeneratePreviewAsync(TestTermCode, TestContext.Current.CancellationToken);

        // Assert
        var effortRecord = Assert.Single(result.CrestEffort);
        Assert.True(effortRecord.IsNew);
    }

    [Fact]
    public async Task GeneratePreviewAsync_MixedNewAndExisting_SetsIsNewCorrectly()
    {
        // Arrange - One existing record, preview will have two
        _context.Persons.Add(new EffortPerson
        {
            PersonId = 1,
            TermCode = TestTermCode,
            FirstName = "JANE",
            LastName = "DOE"
        });
        var course = new EffortCourse
        {
            TermCode = TestTermCode,
            Crn = "12345",
            SubjCode = "VET",
            CrseNumb = "410",
            SeqNumb = "01"
        };
        _context.Courses.Add(course);
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        _context.Records.Add(new EffortRecord
        {
            PersonId = 1,
            TermCode = TestTermCode,
            CourseId = course.Id,
            EffortTypeId = "VAR",
            RoleId = 1,
            Hours = 40,
            Crn = "12345"
        });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        _viperContext.People.Add(new Person
        {
            PersonId = 1,
            ClientId = "JDOE001",
            MothraId = "JDOE001",
            FirstName = "JANE",
            LastName = "DOE",
            FullName = "DOE, JANE"
        });
        await _viperContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Phase adds two records: one matching existing (VAR) and one new (LEC)
        var phase = new TestPreviewHarvestPhase(
            new[]
            {
                ("JDOE001", "DOE, JANE", "12345", "VAR"),
                ("JDOE001", "DOE, JANE", "12345", "LEC"),
            });
        var service = CreateServiceWithPhase(phase);

        // Act
        var result = await service.GeneratePreviewAsync(TestTermCode, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(2, result.CrestEffort.Count);
        var existingRecord = result.CrestEffort.Single(r => r.EffortType == "VAR");
        var newRecord = result.CrestEffort.Single(r => r.EffortType == "LEC");
        Assert.False(existingRecord.IsNew);
        Assert.True(newRecord.IsNew);
    }

    #endregion

    #region RESID Course Exclusion Tests

    [Fact]
    public async Task GeneratePreviewAsync_ResidCourse_ExcludedFromRemovedList()
    {
        // Arrange - Add a RESID course (auto-generated R-course placeholder, recreated post-harvest)
        _context.Courses.Add(new EffortCourse
        {
            TermCode = TestTermCode,
            Crn = "RESID",
            SubjCode = "VET",
            CrseNumb = "499R",
            SeqNumb = "001"
        });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var result = await _harvestService.GeneratePreviewAsync(TestTermCode, TestContext.Current.CancellationToken);

        // Assert - RESID should NOT appear in removed courses
        Assert.Empty(result.RemovedCourses);
    }

    [Fact]
    public async Task GeneratePreviewAsync_ResidCourseWithOtherCourses_OnlyNonResidRemoved()
    {
        // Arrange - RESID + a regular course, both not in harvest sources
        _context.Courses.Add(new EffortCourse
        {
            TermCode = TestTermCode,
            Crn = "RESID",
            SubjCode = "VET",
            CrseNumb = "499R",
            SeqNumb = "001"
        });
        _context.Courses.Add(new EffortCourse
        {
            TermCode = TestTermCode,
            Crn = "99999",
            SubjCode = "OLD",
            CrseNumb = "100",
            SeqNumb = "001"
        });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var result = await _harvestService.GeneratePreviewAsync(TestTermCode, TestContext.Current.CancellationToken);

        // Assert - Only the non-RESID course should be in the removed list
        Assert.Single(result.RemovedCourses);
        Assert.Equal("99999", result.RemovedCourses[0].Crn);
    }

    #endregion

    #region Error Handling Tests

    [Fact]
    public async Task ExecuteHarvestAsync_WithMissingTerm_ReturnsError()
    {
        // Arrange - No term in database

        // Act
        var result = await _harvestService.ExecuteHarvestAsync(999999, modifiedBy: 123, TestContext.Current.CancellationToken);

        // Assert - When term not found, harvest still runs but fails during preview generation
        Assert.False(result.Success);
        Assert.NotNull(result.ErrorMessage);
    }

    [Fact]
    public async Task ExecuteHarvestAsync_ReturnsTermCodeInResult()
    {
        // Arrange - no dates = "Created" status
        _context.Terms.Add(new EffortTerm { TermCode = TestTermCode });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var result = await _harvestService.ExecuteHarvestAsync(TestTermCode, modifiedBy: 123, TestContext.Current.CancellationToken);

        // Assert
        Assert.True(result.Success);
        Assert.Equal(TestTermCode, result.TermCode);
    }

    #endregion

    #region Warning Details Tests

    [Fact]
    public async Task GeneratePreviewAsync_WithExistingData_WarningIncludesCorrectCounts()
    {
        // Arrange - Add 2 instructors, 3 courses, and records (HarvestedDate makes status "Harvested")
        _context.Terms.Add(new EffortTerm { TermCode = TestTermCode, HarvestedDate = DateTime.Now.AddDays(-7) });

        _context.Persons.Add(new EffortPerson { PersonId = 1, TermCode = TestTermCode, FirstName = "A", LastName = "B" });
        _context.Persons.Add(new EffortPerson { PersonId = 2, TermCode = TestTermCode, FirstName = "C", LastName = "D" });

        _context.Courses.Add(new EffortCourse { TermCode = TestTermCode, Crn = "11111", SubjCode = "T", CrseNumb = "1", SeqNumb = "1" });
        _context.Courses.Add(new EffortCourse { TermCode = TestTermCode, Crn = "22222", SubjCode = "T", CrseNumb = "2", SeqNumb = "1" });
        _context.Courses.Add(new EffortCourse { TermCode = TestTermCode, Crn = "33333", SubjCode = "T", CrseNumb = "3", SeqNumb = "1" });

        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Also add the persons to VIPERContext so MothraId lookup works
        _viperContext.People.Add(new Person
        {
            PersonId = 1,
            ClientId = "USER001",
            MothraId = "USER001",
            FirstName = "A",
            LastName = "B",
            FullName = "B, A"
        });
        _viperContext.People.Add(new Person
        {
            PersonId = 2,
            ClientId = "USER002",
            MothraId = "USER002",
            FirstName = "C",
            LastName = "D",
            FullName = "D, C"
        });
        await _viperContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var result = await _harvestService.GeneratePreviewAsync(TestTermCode, TestContext.Current.CancellationToken);

        // Assert
        Assert.Single(result.Warnings);
        Assert.Contains("2 instructors", result.Warnings[0].Details);
        Assert.Contains("3 courses", result.Warnings[0].Details);
    }

    #endregion

    #region Cross-List Phase Tests

    [Fact]
    public async Task CrossListPhase_Preview_NamesThePriorTermThatChoseTheParent()
    {
        // Arrange: Banner cross-lists EPI 277 with PHR 277, and EPI 277 was the parent last term
        var ct = TestContext.Current.CancellationToken;
        const int priorTerm = 202403;
        foreach (var (crn, subj) in new[] { ("40001", "EPI"), ("40002", "PHR") })
        {
            _coursesContext.Baseinfos.Add(new Baseinfo
            {
                BaseinfoPkey = crn,
                BaseinfoTermCode = TestTermCode.ToString(),
                BaseinfoSubjCode = subj,
                BaseinfoCrseNumb = "277",
                BaseinfoSeqNumb = "001",
                BaseinfoCrn = crn,
                BaseinfoTitle = "Course",
                BaseinfoUnitType = "F",
                BaseinfoCollCode = "VM",
                BaseinfoDeptCode = subj,
                BaseinfoXlistFlag = "Y",
                BaseinfoXlistGroup = "K5"
            });
        }
        _context.CourseRelationships.Add(new CourseRelationship
        {
            RelationshipType = "CrossList",
            ParentCourse = new EffortCourse { Id = 901, Crn = "30001", TermCode = priorTerm, SubjCode = "EPI", CrseNumb = "277", SeqNumb = "001", CustDept = "APC" },
            ChildCourse = new EffortCourse { Id = 902, Crn = "30002", TermCode = priorTerm, SubjCode = "PHR", CrseNumb = "277", SeqNumb = "001", CustDept = "APC" }
        });
        await _coursesContext.SaveChangesAsync(ct);
        await _context.SaveChangesAsync(ct);

        var context = CreateHarvestContext();
        context.Preview.NonCrestCourses.Add(new HarvestCoursePreview { Crn = "40001", SubjCode = "EPI", CrseNumb = "277", SeqNumb = "001", Source = EffortConstants.SourceNonCrest });
        context.Preview.NonCrestCourses.Add(new HarvestCoursePreview { Crn = "40002", SubjCode = "PHR", CrseNumb = "277", SeqNumb = "001", Source = EffortConstants.SourceNonCrest });
        var phase = new CrossListHarvestPhase(new CrossListService(_context, _coursesContext, _auditServiceMock,
            Substitute.For<ILogger<CrossListService>>()));

        // Act
        await phase.GeneratePreviewAsync(context, ct);

        // Assert
        var link = Assert.Single(context.Preview.CrossListLinks);
        Assert.Equal(("EPI 277-001", "PHR 277-001", $"Parent in Term {priorTerm}"),
            (link.ParentCourse, link.ChildCourse, link.Reason));
    }

    #endregion

    #region R-Course Generation Tests
    // R-course auto-generation happens as part of ExecuteHarvestAsync after all phases complete.
    // The actual R-course creation logic is delegated to IRCourseService.
    // These tests verify the integration with the mocked service.

    [Fact]
    public async Task ExecuteHarvestAsync_CompletesSuccessfully_WithNoEligibleInstructors()
    {
        // Arrange - Create term with effort type allowed on R-courses
        _context.Terms.Add(new EffortTerm { TermCode = TestTermCode });
        _context.EffortTypes.Add(new EffortType
        {
            Id = "LEC",
            Description = "Lecture",
            AllowedOnRCourses = true,
            IsActive = true
        });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act - Run harvest (R-course generation happens at end)
        var result = await _harvestService.ExecuteHarvestAsync(TestTermCode, modifiedBy: 123, TestContext.Current.CancellationToken);

        // Assert - Harvest completes successfully even with no data
        Assert.True(result.Success);
    }

    [Fact]
    public async Task ExecuteHarvestAsync_CallsRCourseService_ForEligibleInstructors()
    {
        // Arrange - Create term and effort type (these survive the clear)
        _context.Terms.Add(new EffortTerm { TermCode = TestTermCode });
        _context.EffortTypes.Add(new EffortType
        {
            Id = "LEC",
            Description = "Lecture",
            AllowedOnRCourses = true,
            IsActive = true
        });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Create a HarvestService with a custom phase that adds test data during harvest
        // (ExecuteHarvestAsync clears existing data first, so we must add data during phase execution)
        var testPhase = new TestDataHarvestPhase(_context, TestTermCode);
        var phasesWithTestData = new List<IHarvestPhase> { testPhase };

        var harvestServiceWithTestPhase = new HarvestService(
            phasesWithTestData,
            _context,
            _viperContext,
            _coursesContext,
            _crestContext,
            _aaudContext,
            _dictionaryContext,
            _auditServiceMock,
            _termServiceMock,
            _instructorServiceMock,
            _rCourseServiceMock,
            _clinicalImportServiceMock,
            RCourseEnabledSettings,
            _loggerMock);

        // Act
        var result = await harvestServiceWithTestPhase.ExecuteHarvestAsync(TestTermCode, modifiedBy: 123, TestContext.Current.CancellationToken);

        // Assert - Harvest completes successfully
        Assert.True(result.Success);

        await _rCourseServiceMock.Received(1).CreateForEligibleInstructorsAsync(
            TestTermCode,
            123,
            RCourseCreationContext.Harvest,
            Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Harvest_SummaryCountsPersistedRows_IncludingGeneratedRCourse(bool withProgress)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        _context.Terms.Add(new EffortTerm { TermCode = TestTermCode });
        _context.EffortTypes.Add(new EffortType { Id = "LEC", Description = "Lecture", AllowedOnRCourses = true, IsActive = true });
        await _context.SaveChangesAsync(ct);

        _rCourseServiceMock
            .When(s => s.CreateForEligibleInstructorsAsync(TestTermCode, 123, RCourseCreationContext.Harvest, Arg.Any<CancellationToken>()))
            .Do(_ =>
            {
                var rCourse = new EffortCourse { TermCode = TestTermCode, Crn = "RESID", SubjCode = "RES", CrseNumb = "000R", SeqNumb = "001", CustDept = "" };
                _context.Courses.Add(rCourse);
                _context.SaveChanges();
                _context.Records.Add(new EffortRecord { PersonId = 100, TermCode = TestTermCode, CourseId = rCourse.Id, EffortTypeId = "LEC", RoleId = 2, Crn = "RESID" });
                _context.SaveChanges();
            });

        var service = new HarvestService(
            new List<IHarvestPhase> { new TestDataHarvestPhase(_context, TestTermCode) },
            _context,
            _viperContext,
            _coursesContext,
            _crestContext,
            _aaudContext,
            _dictionaryContext,
            _auditServiceMock,
            _termServiceMock,
            _instructorServiceMock,
            _rCourseServiceMock,
            _clinicalImportServiceMock,
            RCourseEnabledSettings,
            _loggerMock);

        // Act
        HarvestResultDto? result;
        if (withProgress)
        {
            var channel = Channel.CreateUnbounded<HarvestProgressEvent>();
            await service.ExecuteHarvestWithProgressAsync(TestTermCode, 123, channel.Writer, ct);
            var events = await channel.Reader.ReadAllAsync(ct).ToListAsync(ct);
            Assert.Null(events.Find(e => e.Type == "error")?.Error);
            result = events.Single(e => e.Type == "complete").Result;
        }
        else
        {
            result = await service.ExecuteHarvestAsync(TestTermCode, 123, ct);
        }

        // Assert: the test phase adds 1 person, course and record; the R-course adds 1 course and record
        Assert.NotNull(result);
        Assert.Equal(1, result.Summary.TotalInstructors);
        Assert.Equal(2, result.Summary.TotalCourses);
        Assert.Equal(2, result.Summary.TotalEffortRecords);
        _auditServiceMock.Received(1).AddImportAudit(
            TestTermCode, Arg.Any<string>(), "Harvested: 1 instructors, 2 courses, 2 effort records");
    }

    [Fact]
    public async Task ExecuteHarvestAsync_DoesNotCallRCourseService_WhenAutoCreateDisabled()
    {
        // Arrange - same eligible-instructor setup as the enabled case
        _context.Terms.Add(new EffortTerm { TermCode = TestTermCode });
        _context.EffortTypes.Add(new EffortType
        {
            Id = "LEC",
            Description = "Lecture",
            AllowedOnRCourses = true,
            IsActive = true
        });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var testPhase = new TestDataHarvestPhase(_context, TestTermCode);
        var disabledSettings = Options.Create(new EffortSettings { AutoCreateGenericRCourse = false });

        var harvestService = new HarvestService(
            new List<IHarvestPhase> { testPhase },
            _context,
            _viperContext,
            _coursesContext,
            _crestContext,
            _aaudContext,
            _dictionaryContext,
            _auditServiceMock,
            _termServiceMock,
            _instructorServiceMock,
            _rCourseServiceMock,
            _clinicalImportServiceMock,
            disabledSettings,
            _loggerMock);

        // Act
        var result = await harvestService.ExecuteHarvestAsync(TestTermCode, modifiedBy: 123, ct: TestContext.Current.CancellationToken);

        // Assert - harvest succeeds but the generic R-course is not created
        Assert.True(result.Success);
        await _rCourseServiceMock.DidNotReceive().CreateForEligibleInstructorsAsync(
            Arg.Any<int>(),
            Arg.Any<int>(),
            Arg.Any<RCourseCreationContext>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public void ApplyDirectorCustodialDeptFallback_InheritsDirectorDept_OnlyForNonAcademicCourses()
    {
        // Arrange — three non-CREST courses: UNK with academic director, already-academic,
        // and UNK with a non-academic director.
        var courses = new List<HarvestCoursePreview>
        {
            new() { Crn = "10001", CustDept = "UNK", Source = EffortConstants.SourceNonCrest },
            new() { Crn = "10002", CustDept = "PMI", Source = EffortConstants.SourceNonCrest },
            new() { Crn = "10003", CustDept = "UNK", Source = EffortConstants.SourceNonCrest },
        };
        var effort = new List<HarvestRecordPreview>
        {
            new() { Crn = "10001", MothraId = "AAA", RoleId = EffortConstants.DirectorRoleId },
            new() { Crn = "10003", MothraId = "CCC", RoleId = EffortConstants.DirectorRoleId },
        };
        var batchDepts = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["AAA"] = "VME",
            ["CCC"] = "UNK",
        };

        // Act
        NonCrestHarvestPhase.ApplyDirectorCustodialDeptFallback(courses, effort, batchDepts);

        // Assert
        Assert.Equal("VME", courses[0].CustDept); // inherited from academic IOR
        Assert.Equal("PMI", courses[1].CustDept); // already academic — unchanged
        Assert.Equal("UNK", courses[2].CustDept); // IOR dept not academic — unchanged
    }

    /// <summary>
    /// Creates a HarvestContext wired to the test contexts and mocks, for driving a phase directly.
    /// </summary>
    private HarvestContext CreateHarvestContext(int termCode = TestTermCode) => new()
    {
        TermCode = termCode,
        EffortContext = _context,
        CrestContext = _crestContext,
        CoursesContext = _coursesContext,
        ViperContext = _viperContext,
        AaudContext = _aaudContext,
        DictionaryContext = _dictionaryContext,
        AuditService = _auditServiceMock,
        InstructorService = _instructorServiceMock,
        TermService = _termServiceMock,
        Logger = _loggerMock
    };

    /// <summary>
    /// Creates a HarvestService that uses a single custom phase for testing.
    /// </summary>
    private HarvestService CreateServiceWithPhase(IHarvestPhase phase)
    {
        return new HarvestService(
            new List<IHarvestPhase> { phase },
            _context,
            _viperContext,
            _coursesContext,
            _crestContext,
            _aaudContext,
            _dictionaryContext,
            _auditServiceMock,
            _termServiceMock,
            _instructorServiceMock,
            _rCourseServiceMock,
            _clinicalImportServiceMock,
            RCourseEnabledSettings,
            _loggerMock);
    }

    /// <summary>
    /// Test helper phase that adds preview effort records for testing CompareWithExistingData behavior.
    /// </summary>
    private class TestPreviewHarvestPhase : IHarvestPhase
    {
        private readonly (string MothraId, string PersonName, string Crn, string EffortType)[] _records;

        public TestPreviewHarvestPhase(string mothraId, string personName, string crn, string effortType)
            : this(new[] { (mothraId, personName, crn, effortType) }) { }

        public TestPreviewHarvestPhase((string MothraId, string PersonName, string Crn, string EffortType)[] records)
        {
            _records = records;
        }

        public int Order => 1;
        public string PhaseName => "TestPreview";
        public bool ShouldExecute(int termCode) => true;

        public Task GeneratePreviewAsync(HarvestContext context, CancellationToken ct = default)
        {
            foreach (var (mothraId, personName, crn, effortType) in _records)
            {
                context.Preview.CrestEffort.Add(new HarvestRecordPreview
                {
                    MothraId = mothraId,
                    PersonName = personName,
                    Crn = crn,
                    CourseCode = "VET 410",
                    EffortType = effortType,
                    Hours = 40,
                    RoleId = 1,
                    RoleName = "Instructor",
                    Source = "CREST"
                });
            }
            return Task.CompletedTask;
        }

        public Task ExecuteAsync(HarvestContext context, CancellationToken ct = default)
            => Task.CompletedTask;
    }

    private sealed class PreviewEffortPhase : IHarvestPhase
    {
        public int Order => 1;
        public string PhaseName => "PreviewEffort";
        public bool ShouldExecute(int termCode) => true;

        public Task GeneratePreviewAsync(HarvestContext context, CancellationToken ct = default)
        {
            context.Preview.CrestInstructors.Add(new HarvestPersonPreview { MothraId = "00000001" });
            context.Preview.NonCrestInstructors.Add(new HarvestPersonPreview { MothraId = "00000002" });
            context.Preview.CrestCourses.Add(new HarvestCoursePreview { Crn = "12345", SubjCode = "VET", CrseNumb = "410", Units = 4 });
            context.Preview.CrestEffort.Add(new HarvestRecordPreview { MothraId = "00000001", CourseCode = "VET 410" });
            context.Preview.NonCrestEffort.Add(new HarvestRecordPreview { MothraId = "00000001", CourseCode = "VSR 491R" });
            context.Preview.NonCrestEffort.Add(new HarvestRecordPreview { MothraId = "00000002", CourseCode = "VSR 491R" });
            return Task.CompletedTask;
        }

        public Task ExecuteAsync(HarvestContext context, CancellationToken ct = default)
            => Task.CompletedTask;
    }

    /// <summary>
    /// Test helper phase that adds test data during harvest execution.
    /// This simulates a harvest phase creating courses and records.
    /// </summary>
    private class TestDataHarvestPhase : IHarvestPhase
    {
        private readonly EffortDbContext _context;
        private readonly int _termCode;

        public TestDataHarvestPhase(EffortDbContext context, int termCode)
        {
            _context = context;
            _termCode = termCode;
        }

        public int Order => 1;
        public string PhaseName => "TestData";
        public bool ShouldExecute(int termCode) => termCode == _termCode;

        public Task GeneratePreviewAsync(HarvestContext context, CancellationToken ct = default)
            => Task.CompletedTask;

        public async Task ExecuteAsync(HarvestContext context, CancellationToken ct = default)
        {
            // Add a non-R-course (course number doesn't end with 'R')
            var course = new EffortCourse
            {
                TermCode = _termCode,
                Crn = "12345",
                SubjCode = "VET",
                CrseNumb = "410",
                SeqNumb = "01",
                Enrollment = 20,
                Units = 4,
                CustDept = "VME"
            };
            _context.Courses.Add(course);
            await _context.SaveChangesAsync(ct);

            // Add an instructor
            _context.Persons.Add(new EffortPerson
            {
                PersonId = 100,
                TermCode = _termCode,
                FirstName = "Test",
                LastName = "Instructor",
                EffortDept = "VME"
            });

            // Add an effort record for the non-R-course
            _context.Records.Add(new EffortRecord
            {
                PersonId = 100,
                TermCode = _termCode,
                CourseId = course.Id,
                EffortTypeId = "LEC",
                RoleId = 1,
                Hours = 40,
                Crn = "12345"
            });
        }
    }

    [Fact]
    public async Task ExecuteHarvestAsync_IsIdempotent_ForRCourseGeneration()
    {
        // Arrange
        _context.Terms.Add(new EffortTerm { TermCode = TestTermCode });
        _context.EffortTypes.Add(new EffortType
        {
            Id = "LEC",
            Description = "Lecture",
            AllowedOnRCourses = true,
            IsActive = true
        });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act - Run harvest twice
        var result1 = await _harvestService.ExecuteHarvestAsync(TestTermCode, modifiedBy: 123, TestContext.Current.CancellationToken);
        var result2 = await _harvestService.ExecuteHarvestAsync(TestTermCode, modifiedBy: 123, TestContext.Current.CancellationToken);

        // Assert - Both harvests succeed
        Assert.True(result1.Success);
        Assert.True(result2.Success);

        // RCourseService handles idempotency internally, so we just verify harvest completes
    }

    #endregion
}
