using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MockQueryable.NSubstitute;
using NSubstitute;
using Viper.Areas.Effort;
using Viper.Areas.Effort.Constants;
using Viper.Areas.Effort.Exceptions;
using Viper.Areas.Effort.Models.DTOs.Requests;
using Viper.Areas.Effort.Models.Entities;
using Viper.Areas.Effort.Services;
using Viper.Classes.SQLContext;
using Viper.Models.AAUD;
using Viper.Models.PPS;
using Person = Viper.Models.VIPER.Person;

namespace Viper.test.Effort;

/// <summary>
/// Unit tests for InstructorService instructor management operations.
/// </summary>
public sealed class InstructorServiceTests : IDisposable
{
    private readonly EffortDbContext _context;
    private readonly VIPERContext _viperContext;
    private readonly AAUDContext _aaudContext;
    private readonly PPSContext _ppsContext;
    private readonly DictionaryContext _dictionaryContext;
    private readonly IEffortAuditService _auditServiceMock;
    private readonly ICourseClassificationService _classificationServiceMock;
    private readonly ILogger<InstructorService> _loggerMock;
    private readonly IMemoryCache _cache;
    private readonly IRCourseService _rCourseServiceMock;
    private readonly InstructorService _instructorService;

    public InstructorServiceTests()
    {
        var effortOptions = new DbContextOptionsBuilder<EffortDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        var viperOptions = new DbContextOptionsBuilder<VIPERContext>()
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
        _aaudContext = new AAUDContext(aaudOptions);
        // vw_personJobPosition is keyless, so the in-memory provider cannot seed it
        _ppsContext = Substitute.ForPartsOf<PPSContext>(new DbContextOptionsBuilder<PPSContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options);
        SetPpsJobs();
        _dictionaryContext = new DictionaryContext(dictionaryOptions);
        _auditServiceMock = Substitute.For<IEffortAuditService>();
        _classificationServiceMock = Substitute.For<ICourseClassificationService>();
        _loggerMock = Substitute.For<ILogger<InstructorService>>();
        _cache = new MemoryCache(new MemoryCacheOptions());
        _rCourseServiceMock = Substitute.For<IRCourseService>();

        // Setup synchronous audit methods used within transactions
        _auditServiceMock
            .AddPersonChangeAudit(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<string>(), Arg.Any<object?>(), Arg.Any<object?>());

        _instructorService = new InstructorService(
            _context,
            _viperContext,
            _aaudContext,
            _ppsContext,
            _dictionaryContext,
            _auditServiceMock,
            _classificationServiceMock,
            _loggerMock,
            _cache,
            _rCourseServiceMock,
            Substitute.For<IUserHelper>(),
            Options.Create(new EffortSettings { AutoCreateGenericRCourse = true }));
    }

    private void SetPpsJobs(params VwPersonJobPosition[] jobs)
    {
        var jobSet = jobs.ToList().BuildMockDbSet();
        _ppsContext.VwPersonJobPositions.Returns(jobSet);
    }

    public void Dispose()
    {
        _context.Dispose();
        _viperContext.Dispose();
        _aaudContext.Dispose();
        _ppsContext.Dispose();
        _dictionaryContext.Dispose();
        _cache.Dispose();
    }

    #region GetInstructorsAsync Tests

    [Fact]
    public async Task GetInstructorsAsync_ReturnsAllInstructorsForTerm_OrderedByLastNameFirstName()
    {
        // Arrange
        _context.Persons.AddRange(
            new EffortPerson { PersonId = 1, TermCode = 202410, FirstName = "John", LastName = "Doe", EffortDept = "VME", EffortTitleCode = "1234" },
            new EffortPerson { PersonId = 2, TermCode = 202410, FirstName = "Alice", LastName = "Smith", EffortDept = "VME", EffortTitleCode = "1234" },
            new EffortPerson { PersonId = 3, TermCode = 202410, FirstName = "Bob", LastName = "Doe", EffortDept = "APC", EffortTitleCode = "1234" }
        );
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var instructors = await _instructorService.GetInstructorsAsync(202410, ct: TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(3, instructors.Count);
        Assert.Equal("Doe", instructors[0].LastName);
        Assert.Equal("Bob", instructors[0].FirstName);
        Assert.Equal("Doe", instructors[1].LastName);
        Assert.Equal("John", instructors[1].FirstName);
        Assert.Equal("Smith", instructors[2].LastName);
    }

    [Fact]
    public async Task GetInstructorsAsync_FiltersByDepartment_WhenDepartmentProvided()
    {
        // Arrange
        _context.Persons.AddRange(
            new EffortPerson { PersonId = 1, TermCode = 202410, FirstName = "John", LastName = "Doe", EffortDept = "VME", EffortTitleCode = "1234" },
            new EffortPerson { PersonId = 2, TermCode = 202410, FirstName = "Jane", LastName = "Smith", EffortDept = "APC", EffortTitleCode = "1234" }
        );
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var instructors = await _instructorService.GetInstructorsAsync(202410, "VME", ct: TestContext.Current.CancellationToken);

        // Assert
        Assert.Single(instructors);
        Assert.Equal("VME", instructors[0].EffortDept);
    }

    [Fact]
    public async Task InstructorLists_IncludeReportUnitMatches()
    {
        _context.Persons.AddRange(
            new EffortPerson { PersonId = 1, TermCode = 202410, FirstName = "A", LastName = "One", EffortDept = "PMI", ReportUnit = "CAHFS" },
            new EffortPerson { PersonId = 2, TermCode = 202410, FirstName = "B", LastName = "Two", EffortDept = "VME", ReportUnit = "WHC, CAHFS" },
            new EffortPerson { PersonId = 3, TermCode = 202410, FirstName = "C", LastName = "Three", EffortDept = "CAHFS" },
            new EffortPerson { PersonId = 4, TermCode = 202410, FirstName = "D", LastName = "Four", EffortDept = "PMI", ReportUnit = "CAHFSX" },
            new EffortPerson { PersonId = 5, TermCode = 202410, FirstName = "E", LastName = "Five", EffortDept = "PMI" }
        );
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var single = await _instructorService.GetInstructorsAsync(202410, "CAHFS", ct: TestContext.Current.CancellationToken);
        var several = await _instructorService.GetInstructorsByDepartmentsAsync(202410, ["CAHFS", "APC"], ct: TestContext.Current.CancellationToken);

        Assert.Equal([1, 2, 3], single.Select(i => i.PersonId).Order());
        Assert.Equal([1, 2, 3], several.Select(i => i.PersonId).Order());
    }

    [Fact]
    public async Task GetInstructorsAsync_ReturnsEmptyList_WhenNoInstructorsExistForTerm()
    {
        // Act
        var instructors = await _instructorService.GetInstructorsAsync(999999, ct: TestContext.Current.CancellationToken);

        // Assert
        Assert.Empty(instructors);
    }

    [Fact]
    public async Task GetInstructorsAsync_AllTerms_DeduplicatesToLatestTermPerPerson()
    {
        // Arrange — same person across multiple terms
        _context.Persons.AddRange(
            new EffortPerson { PersonId = 1, TermCode = 202310, FirstName = "John", LastName = "Doe", EffortDept = "VME", EffortTitleCode = "1234" },
            new EffortPerson { PersonId = 1, TermCode = 202410, FirstName = "John", LastName = "Doe", EffortDept = "VME", EffortTitleCode = "1234" },
            new EffortPerson { PersonId = 2, TermCode = 202310, FirstName = "Jane", LastName = "Smith", EffortDept = "APC", EffortTitleCode = "5678" }
        );
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act — termCode 0 means "all terms"
        var result = await _instructorService.GetInstructorsAsync(0, ct: TestContext.Current.CancellationToken);

        // Assert — one record per person, latest term wins
        Assert.Equal(2, result.Count);
        var john = result.First(r => r.PersonId == 1);
        Assert.Equal(202410, john.TermCode);
        var jane = result.First(r => r.PersonId == 2);
        Assert.Equal(202310, jane.TermCode);
    }

    [Fact]
    public async Task GetInstructorsAsync_AllTerms_RespectsDepartmentFilter()
    {
        // Arrange
        _context.Persons.AddRange(
            new EffortPerson { PersonId = 1, TermCode = 202410, FirstName = "John", LastName = "Doe", EffortDept = "VME", EffortTitleCode = "1234" },
            new EffortPerson { PersonId = 2, TermCode = 202410, FirstName = "Jane", LastName = "Smith", EffortDept = "APC", EffortTitleCode = "5678" }
        );
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var result = await _instructorService.GetInstructorsAsync(0, "VME", ct: TestContext.Current.CancellationToken);

        // Assert
        Assert.Single(result);
        Assert.Equal("VME", result[0].EffortDept);
    }

    [Fact]
    public async Task GetInstructorsAsync_AllTerms_RespectsMeritFilter()
    {
        // Arrange — one merit-eligible, one not
        _context.Persons.AddRange(
            new EffortPerson { PersonId = 1, TermCode = 202410, FirstName = "Merit", LastName = "Prof", EffortDept = "VME", EffortTitleCode = "1234", JobGroupId = "010" },
            new EffortPerson { PersonId = 2, TermCode = 202410, FirstName = "Other", LastName = "Prof", EffortDept = "VME", EffortTitleCode = "1234", JobGroupId = "999" }
        );
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var result = await _instructorService.GetInstructorsAsync(0, meritOnly: true, ct: TestContext.Current.CancellationToken);

        // Assert
        Assert.Single(result);
        Assert.Equal("010", result[0].JobGroupId);
    }

    #endregion

    #region GetInstructorAsync Tests

    [Fact]
    public async Task GetInstructorAsync_ReturnsInstructor_WhenInstructorExists()
    {
        // Arrange
        _context.Persons.Add(new EffortPerson { PersonId = 1, TermCode = 202410, FirstName = "John", LastName = "Doe", EffortDept = "VME", EffortTitleCode = "1234" });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var instructor = await _instructorService.GetInstructorAsync(1, 202410, TestContext.Current.CancellationToken);

        // Assert
        Assert.NotNull(instructor);
        Assert.Equal(1, instructor.PersonId);
        Assert.Equal("John", instructor.FirstName);
        Assert.Equal("Doe", instructor.LastName);
    }

    [Theory]
    [InlineData("12345", 0, 0, true)]
    [InlineData("12345", 10, 0, false)]
    [InlineData("12345", 0, 2, false)]
    [InlineData("RESID", 0, 0, false)]
    public async Task GetInstructorAsync_SetsRecordCountAndZeroHourFlag(string crn, int hours, int weeks, bool expectedZeroHours)
    {
        _context.Persons.Add(new EffortPerson { PersonId = 1, TermCode = 202410, FirstName = "John", LastName = "Doe", EffortDept = "VME", EffortTitleCode = "1234" });
        _context.Courses.AddRange(
            new EffortCourse { Id = 100, TermCode = 202410, Crn = crn },
            new EffortCourse { Id = 101, TermCode = 202410, Crn = "54321" });
        _context.Records.AddRange(
            new EffortRecord { Id = 1, TermCode = 202410, CourseId = 100, PersonId = 1, Hours = hours, Weeks = weeks },
            new EffortRecord { Id = 2, TermCode = 202410, CourseId = 101, PersonId = 1, Hours = 5 });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var instructor = await _instructorService.GetInstructorAsync(1, 202410, TestContext.Current.CancellationToken);

        Assert.NotNull(instructor);
        Assert.Equal(2, instructor.RecordCount);
        Assert.Equal(expectedZeroHours, instructor.HasZeroHourRecords);
    }

    [Fact]
    public async Task GetInstructorAsync_ReturnsNull_WhenInstructorDoesNotExist()
    {
        // Act
        var instructor = await _instructorService.GetInstructorAsync(999, 202410, TestContext.Current.CancellationToken);

        // Assert
        Assert.Null(instructor);
    }

    [Fact]
    public async Task GetInstructorAsync_ReturnsNull_WhenWrongTermCode()
    {
        // Arrange
        _context.Persons.Add(new EffortPerson { PersonId = 1, TermCode = 202410, FirstName = "John", LastName = "Doe", EffortDept = "VME", EffortTitleCode = "1234" });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var instructor = await _instructorService.GetInstructorAsync(1, 202320, TestContext.Current.CancellationToken);

        // Assert
        Assert.Null(instructor);
    }

    #endregion

    #region InstructorExistsAsync Tests

    [Fact]
    public async Task InstructorExistsAsync_ReturnsTrue_WhenInstructorExists()
    {
        // Arrange
        _context.Persons.Add(new EffortPerson { PersonId = 1, TermCode = 202410, FirstName = "John", LastName = "Doe", EffortDept = "VME", EffortTitleCode = "1234" });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act & Assert
        Assert.True(await _instructorService.InstructorExistsAsync(1, 202410, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task InstructorExistsAsync_ReturnsFalse_WhenInstructorDoesNotExist()
    {
        // Act & Assert
        Assert.False(await _instructorService.InstructorExistsAsync(999, 202410, TestContext.Current.CancellationToken));
    }

    #endregion

    #region CreateInstructorAsync Tests

    [Fact]
    public async Task CreateInstructorAsync_CreatesGenericRCourseRecord()
    {
        _viperContext.People.Add(new Person
        {
            PersonId = 100,
            ClientId = "NEWINST",
            MothraId = "NEWINST",
            FirstName = "New",
            LastName = "Instructor",
            FullName = "Instructor, New",
            CurrentEmployee = true
        });
        await _viperContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        await _instructorService.CreateInstructorAsync(
            new CreateInstructorRequest { PersonId = 100, TermCode = 202410 }, TestContext.Current.CancellationToken);

        await _rCourseServiceMock.Received(1).CreateRCourseEffortRecordAsync(
            100, 202410, Arg.Any<int>(), RCourseCreationContext.InstructorAdded, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateInstructorAsync_ThrowsInstructorAlreadyExistsException_WhenInstructorExists()
    {
        // Arrange - instructor already exists
        _context.Persons.Add(new EffortPerson
        {
            PersonId = 1,
            TermCode = 202410,
            FirstName = "John",
            LastName = "Doe",
            EffortDept = "VME",
            EffortTitleCode = "1234"
        });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var request = new CreateInstructorRequest { PersonId = 1, TermCode = 202410 };

        // Act & Assert
        var ex = await Assert.ThrowsAsync<InstructorAlreadyExistsException>(
            () => _instructorService.CreateInstructorAsync(request, TestContext.Current.CancellationToken));

        Assert.Equal(1, ex.PersonId);
        Assert.Equal(202410, ex.TermCode);
        Assert.Contains("already exists", ex.Message);
    }

    [Theory]
    [InlineData("072200", EffortConstants.CahfsReportUnit)]
    [InlineData("072030", null)]
    public async Task CreateInstructorAsync_SetsCahfsReportUnit_WhenPersonHasCahfsJob(string jobDept, string? expectedReportUnit)
    {
        // Arrange
        _viperContext.People.Add(new Person
        {
            PersonId = 300,
            ClientId = "33330000",
            FirstName = "Manual",
            LastName = "Add",
            FullName = "Add, Manual",
            MothraId = "33330000",
            CurrentEmployee = true
        });
        await _viperContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        _aaudContext.Ids.Add(new Id
        {
            IdsPKey = "MANUAL01",
            IdsTermCode = "202410",
            IdsMothraid = "33330000",
            IdsClientid = "33330000"
        });
        _aaudContext.Jobs.Add(new Job
        {
            JobPKey = "MANUAL01",
            JobSeqNum = 1,
            JobTermCode = "202410",
            JobClientid = "33330000",
            JobDepartmentCode = jobDept,
            JobPercentFulltime = 100,
            JobTitleCode = "1234",
            JobBargainingUnit = "99",
            JobSchoolDivision = "VM"
        });
        await _aaudContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        await _instructorService.CreateInstructorAsync(
            new CreateInstructorRequest { PersonId = 300, TermCode = 202410 }, TestContext.Current.CancellationToken);

        // Assert
        var created = await _context.Persons.AsNoTracking().SingleAsync(p => p.PersonId == 300, TestContext.Current.CancellationToken);
        Assert.Equal(expectedReportUnit, created.ReportUnit);
        Assert.Equal((byte)0, created.VolunteerWos);
    }

    #endregion

    #region UpdateInstructorAsync Tests

    [Fact]
    public async Task UpdateInstructorAsync_UpdatesInstructor_WithValidData()
    {
        // Arrange
        _context.Persons.Add(new EffortPerson { PersonId = 1, TermCode = 202410, FirstName = "John", LastName = "Doe", EffortDept = "VME", EffortTitleCode = "1234", VolunteerWos = 0 });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var request = new UpdateInstructorRequest
        {
            EffortDept = "APC",
            EffortTitleCode = "5678",
            VolunteerWos = true
        };

        // Act
        var instructor = await _instructorService.UpdateInstructorAsync(1, 202410, request, TestContext.Current.CancellationToken);

        // Assert
        Assert.NotNull(instructor);
        Assert.Equal("APC", instructor.EffortDept);
        Assert.Equal("5678", instructor.EffortTitleCode);
        Assert.True(instructor.VolunteerWos);
    }

    [Fact]
    public async Task UpdateInstructorAsync_ReturnsNull_WhenInstructorDoesNotExist()
    {
        // Arrange
        var request = new UpdateInstructorRequest
        {
            EffortDept = "APC",
            EffortTitleCode = "5678",
            VolunteerWos = false
        };

        // Act
        var instructor = await _instructorService.UpdateInstructorAsync(999, 202410, request, TestContext.Current.CancellationToken);

        // Assert
        Assert.Null(instructor);
    }

    [Fact]
    public async Task UpdateInstructorAsync_ThrowsArgumentException_ForInvalidDepartment()
    {
        // Arrange
        _context.Persons.Add(new EffortPerson { PersonId = 1, TermCode = 202410, FirstName = "John", LastName = "Doe", EffortDept = "VME", EffortTitleCode = "1234" });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var request = new UpdateInstructorRequest
        {
            EffortDept = "INVALID",
            EffortTitleCode = "5678",
            VolunteerWos = false
        };

        // Act & Assert
        var exception = await Assert.ThrowsAsync<ArgumentException>(
            () => _instructorService.UpdateInstructorAsync(1, 202410, request, TestContext.Current.CancellationToken)
        );
        Assert.Contains("Invalid department", exception.Message);
    }

    [Fact]
    public async Task UpdateInstructorAsync_CreatesAuditEntryWithOldAndNewValues()
    {
        // Arrange
        _context.Persons.Add(new EffortPerson { PersonId = 1, TermCode = 202410, FirstName = "John", LastName = "Doe", EffortDept = "VME", EffortTitleCode = "1234" });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var request = new UpdateInstructorRequest
        {
            EffortDept = "APC",
            EffortTitleCode = "5678",
            VolunteerWos = false
        };

        // Act
        await _instructorService.UpdateInstructorAsync(1, 202410, request, TestContext.Current.CancellationToken);

        // Assert
        _auditServiceMock.Received(1).AddPersonChangeAudit(
                1,
                202410,
                "UpdatePerson",
                Arg.Any<object>(),
                Arg.Any<object>());
    }

    #endregion

    #region DeleteInstructorAsync Tests

    [Fact]
    public async Task DeleteInstructorAsync_DeletesInstructor_WhenInstructorExists()
    {
        // Arrange
        _context.Persons.Add(new EffortPerson { PersonId = 1, TermCode = 202410, FirstName = "John", LastName = "Doe", EffortDept = "VME", EffortTitleCode = "1234" });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var result = await _instructorService.DeleteInstructorAsync(1, 202410, TestContext.Current.CancellationToken);

        // Assert
        Assert.True(result);
        Assert.Null(await _context.Persons.FirstOrDefaultAsync(p => p.PersonId == 1 && p.TermCode == 202410, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task DeleteInstructorAsync_ReturnsFalse_WhenInstructorDoesNotExist()
    {
        // Act
        var result = await _instructorService.DeleteInstructorAsync(999, 202410, TestContext.Current.CancellationToken);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public async Task DeleteInstructorAsync_DeletesAssociatedRecords()
    {
        // Arrange
        var person = new EffortPerson { PersonId = 1, TermCode = 202410, FirstName = "John", LastName = "Doe", EffortDept = "VME", EffortTitleCode = "1234" };
        _context.Persons.Add(person);
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        _context.Records.AddRange(
            new EffortRecord { Id = 1, TermCode = 202410, CourseId = 100, PersonId = 1 },
            new EffortRecord { Id = 2, TermCode = 202410, CourseId = 101, PersonId = 1 }
        );
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var result = await _instructorService.DeleteInstructorAsync(1, 202410, TestContext.Current.CancellationToken);

        // Assert
        Assert.True(result);
        Assert.Empty(await _context.Records.Where(r => r.PersonId == 1).ToListAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task DeleteInstructorAsync_CreatesAuditEntry()
    {
        // Arrange
        _context.Persons.Add(new EffortPerson { PersonId = 1, TermCode = 202410, FirstName = "John", LastName = "Doe", EffortDept = "VME", EffortTitleCode = "1234" });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        await _instructorService.DeleteInstructorAsync(1, 202410, TestContext.Current.CancellationToken);

        // Assert
        _auditServiceMock.Received(1).AddPersonChangeAudit(
                1,
                202410,
                "DeleteInstructor",
                Arg.Any<object>(),
                Arg.Is<object?>(x => x == null));
    }

    #endregion

    #region CanDeleteInstructorAsync Tests

    [Fact]
    public async Task CanDeleteInstructorAsync_ReturnsTrueAndZeroCount_WhenNoRecords()
    {
        // Arrange
        _context.Persons.Add(new EffortPerson { PersonId = 1, TermCode = 202410, FirstName = "John", LastName = "Doe", EffortDept = "VME", EffortTitleCode = "1234" });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var (canDelete, recordCount) = await _instructorService.CanDeleteInstructorAsync(1, 202410, TestContext.Current.CancellationToken);

        // Assert
        Assert.True(canDelete);
        Assert.Equal(0, recordCount);
    }

    [Fact]
    public async Task CanDeleteInstructorAsync_ReturnsTrueWithRecordCount_WhenRecordsExist()
    {
        // Arrange
        _context.Persons.Add(new EffortPerson { PersonId = 1, TermCode = 202410, FirstName = "John", LastName = "Doe", EffortDept = "VME", EffortTitleCode = "1234" });
        _context.Records.AddRange(
            new EffortRecord { Id = 1, TermCode = 202410, CourseId = 100, PersonId = 1 },
            new EffortRecord { Id = 2, TermCode = 202410, CourseId = 101, PersonId = 1 },
            new EffortRecord { Id = 3, TermCode = 202410, CourseId = 102, PersonId = 1 }
        );
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var (canDelete, recordCount) = await _instructorService.CanDeleteInstructorAsync(1, 202410, TestContext.Current.CancellationToken);

        // Assert
        Assert.True(canDelete);
        Assert.Equal(3, recordCount);
    }

    #endregion

    #region GetDepartments / IsValidDepartment Tests

    [Fact]
    public void GetDepartments_ReturnsAllDepartments()
    {
        // Act
        var departments = _instructorService.GetDepartments();

        // Assert
        Assert.Contains(departments, d => d.Code == "VME");
        Assert.Contains(departments, d => d.Code == "APC");
        Assert.Contains(departments, d => d.Code == "WHC");
        Assert.Contains(departments, d => d.Group == "Academic");
        Assert.Contains(departments, d => d.Group == "Centers");
    }

    [Fact]
    public void GetValidDepartments_ReturnsAllValidDepartmentCodes()
    {
        // Act
        var departments = _instructorService.GetValidDepartments();

        // Assert
        Assert.Contains("VME", departments);
        Assert.Contains("APC", departments);
        Assert.Contains("WHC", departments);
    }

    [Fact]
    public void IsValidDepartment_ReturnsFalse_ForInvalidDepartment()
    {
        // Act & Assert
        Assert.False(_instructorService.IsValidDepartment("INVALID"));
    }

    [Fact]
    public void IsValidDepartment_ReturnsTrue_ForValidDepartment()
    {
        // Act & Assert
        Assert.True(_instructorService.IsValidDepartment("VME"));
        Assert.True(_instructorService.IsValidDepartment("vme")); // Case insensitive
    }

    #endregion

    #region ResolveInstructorDepartmentAsync / DetermineDepartment Tests

    [Fact]
    public async Task ResolveInstructorDepartmentAsync_ReturnsDepartmentOverride_WhenMothraIdHasOverride()
    {
        // Arrange - Department override should return configured dept regardless of jobs/employee data
        // Using the MothraId from EffortConstants.DepartmentOverrides
        var deptOverrides = EffortConstants.DepartmentOverrides;
        var overrideMothraId = deptOverrides.Keys.First();
        var expectedDept = deptOverrides[overrideMothraId];

        _viperContext.People.Add(new Person
        {
            PersonId = 100,
            ClientId = overrideMothraId,
            FirstName = "Test",
            LastName = "Override",
            FullName = "Override, Test",
            MothraId = overrideMothraId, // This MothraId has a department override configured
            CurrentEmployee = true
        });
        await _viperContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Add VMDO job (should be ignored due to override)
        _aaudContext.Ids.Add(new Id
        {
            IdsPKey = "OVERRIDE001",
            IdsTermCode = "202410",
            IdsMothraid = overrideMothraId,
            IdsClientid = overrideMothraId
        });
        _aaudContext.Employees.Add(new Employee
        {
            EmpPKey = "OVERRIDE001",
            EmpTermCode = "202410",
            EmpClientid = overrideMothraId,
            EmpHomeDept = "072000", // VMDO - should be ignored
            EmpAltDeptCode = "",
            EmpSchoolDivision = "VM",
            EmpCbuc = "99",
            EmpStatus = "A"
        });
        await _aaudContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var dept = await _instructorService.ResolveInstructorDepartmentAsync(100, 202410, TestContext.Current.CancellationToken);

        // Assert - Should return the configured override department
        Assert.Equal(expectedDept, dept);
    }

    [Fact]
    public async Task ResolveInstructorDepartmentAsync_ReturnsAcademicDeptFromJobs_WhenAvailable()
    {
        // Arrange
        _viperContext.People.Add(new Person
        {
            PersonId = 1,
            ClientId = "12345678",
            FirstName = "Test",
            LastName = "User",
            FullName = "User, Test",
            MothraId = "12345678",
            CurrentEmployee = true
        });
        await _viperContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        _aaudContext.Ids.Add(new Id
        {
            IdsPKey = "TEST001",
            IdsTermCode = "202410",
            IdsMothraid = "12345678",
            IdsClientid = "12345678"
        });

        // Add employee with non-academic dept
        _aaudContext.Employees.Add(new Employee
        {
            EmpPKey = "TEST001",
            EmpTermCode = "202410",
            EmpClientid = "12345678",
            EmpHomeDept = "072000", // Non-academic
            EmpAltDeptCode = "",
            EmpSchoolDivision = "VM",
            EmpCbuc = "99",
            EmpStatus = "A"
        });

        // Add job with academic dept code (VME = 072030)
        _aaudContext.Jobs.Add(new Job
        {
            JobPKey = "TEST001",
            JobSeqNum = 1,
            JobTermCode = "202410",
            JobClientid = "12345678",
            JobDepartmentCode = "VME", // Academic dept - should be found
            JobPercentFulltime = 100,
            JobTitleCode = "1234",
            JobBargainingUnit = "99",
            JobSchoolDivision = "VM"
        });
        await _aaudContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var dept = await _instructorService.ResolveInstructorDepartmentAsync(1, 202410, TestContext.Current.CancellationToken);

        // Assert - Should return VME from jobs table
        Assert.Equal("VME", dept);
    }

    [Fact]
    public async Task ResolveInstructorDepartmentAsync_FallsBackToEmployeeFields_WhenNoAcademicJobDept()
    {
        // Arrange
        _viperContext.People.Add(new Person
        {
            PersonId = 2,
            ClientId = "87654321",
            FirstName = "Test",
            LastName = "User2",
            FullName = "User2, Test",
            MothraId = "87654321",
            CurrentEmployee = true
        });
        await _viperContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        _aaudContext.Ids.Add(new Id
        {
            IdsPKey = "TEST002",
            IdsTermCode = "202410",
            IdsMothraid = "87654321",
            IdsClientid = "87654321"
        });

        // Add employee with academic effort dept
        _aaudContext.Employees.Add(new Employee
        {
            EmpPKey = "TEST002",
            EmpTermCode = "202410",
            EmpClientid = "87654321",
            EmpEffortHomeDept = "APC", // Academic dept in employee record
            EmpHomeDept = "072000",
            EmpAltDeptCode = "",
            EmpSchoolDivision = "VM",
            EmpCbuc = "99",
            EmpStatus = "A"
        });

        // No jobs or only non-academic jobs
        await _aaudContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var dept = await _instructorService.ResolveInstructorDepartmentAsync(2, 202410, TestContext.Current.CancellationToken);

        // Assert - Should return APC from employee effort dept
        Assert.Equal("APC", dept);
    }

    [Fact]
    public async Task ResolveInstructorDepartmentAsync_ReturnsNull_WhenNoPersonFound()
    {
        // Act
        var dept = await _instructorService.ResolveInstructorDepartmentAsync(99999, 202410, TestContext.Current.CancellationToken);

        // Assert - Returns null when person doesn't exist (distinct from "UNK" for person exists but no dept)
        Assert.Null(dept);
    }

    [Fact]
    public async Task ResolveInstructorDepartmentAsync_ReturnsUNK_WhenNoEmployeeOrJobsFound()
    {
        // Arrange - Person exists but no AAUD data
        _viperContext.People.Add(new Person
        {
            PersonId = 3,
            ClientId = "00000000",
            FirstName = "No",
            LastName = "Data",
            FullName = "Data, No",
            MothraId = "00000000",
            CurrentEmployee = true
        });
        await _viperContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var dept = await _instructorService.ResolveInstructorDepartmentAsync(3, 202410, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal("UNK", dept);
    }

    [Theory]
    [InlineData("072200", "202410", "22220000", "202410", true)]
    [InlineData("072030", "202410", "22220000", "202410", false)]
    [InlineData("072200", "202402", "22220000", "202410", false)]
    [InlineData("072200", "202410", "33330000", "202410", false)]
    [InlineData("072200", "202410", "22220000", "202402", false)]
    public async Task GetCahfsMothraIdsAsync_MatchesCahfsJobForTerm(string jobDept, string jobTerm, string idsMothraId, string idsTerm, bool expected)
    {
        // Arrange
        _aaudContext.Ids.Add(new Id
        {
            IdsPKey = "CAHFS01",
            IdsTermCode = idsTerm,
            IdsMothraid = idsMothraId,
            IdsClientid = "22220000"
        });
        _aaudContext.Jobs.Add(new Job
        {
            JobPKey = "CAHFS01",
            JobSeqNum = 1,
            JobTermCode = jobTerm,
            JobClientid = "22220000",
            JobDepartmentCode = jobDept,
            JobPercentFulltime = 100,
            JobTitleCode = "1234",
            JobBargainingUnit = "99",
            JobSchoolDivision = "VM"
        });
        await _aaudContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var result = (await _instructorService.GetCahfsMothraIdsAsync(["22220000"], 202410, TestContext.Current.CancellationToken)).Contains("22220000");
        var termIds = await _instructorService.GetCahfsMothraIdsAsync(null, 202410, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(expected, result);
        Assert.Equal(expected, termIds.Contains("22220000"));
    }

    [Theory]
    [InlineData("072200", "Active", "10000001", true)]
    [InlineData("072200", "Inactive", "10000001", true)] // on leave
    [InlineData("072200", "Separated", "10000001", false)]
    [InlineData("072030", "Active", "10000001", false)]
    [InlineData("072200", "Active", "19999999", false)] // employee ID with no AAUD user
    public async Task GetCahfsMothraIdsAsync_MatchesCurrentPpsJob_WithoutAaudTermRow(string jobDept, string jobStatus, string userEmployeeId, bool expected)
    {
        // Arrange - no AAUD ids/jobs rows for the term, as for someone on unpaid leave
        _aaudContext.AaudUsers.Add(new AaudUser
        {
            MothraId = "22220000",
            EmployeeId = userEmployeeId,
            ClientId = "22220000",
            LoginId = "cahfsuser",
            FirstName = "Cahfs",
            LastName = "User",
            DisplayFirstName = "Cahfs",
            DisplayLastName = "User",
            DisplayFullName = "User, Cahfs",
            Current = 1
        });
        await _aaudContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        SetPpsJobs(new VwPersonJobPosition { Emplid = "10000001", Deptid = jobDept, JobStatus1 = jobStatus });

        // Act
        var result = (await _instructorService.GetCahfsMothraIdsAsync(["22220000"], 202410, TestContext.Current.CancellationToken)).Contains("22220000");
        var termIds = await _instructorService.GetCahfsMothraIdsAsync(null, 202410, TestContext.Current.CancellationToken);
        var otherPerson = await _instructorService.GetCahfsMothraIdsAsync(["33330000"], 202410, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(expected, result);
        Assert.Equal(expected, termIds.Contains("22220000"));
        Assert.Empty(otherPerson);
    }

    [Theory]
    [InlineData("Y", "N", "N", "Active", "50", 1, true)]
    [InlineData("N", "Y", "N", "Inactive", "50", 1, true)] // on leave
    [InlineData("N", "N", "Y", "Active", "50", 1, true)]
    [InlineData("N", "N", "N", "Active", "50", 1, false)]
    [InlineData("Y", "N", "N", "Separated", "50", 1, false)]
    [InlineData("Y", "N", "N", "Active", "300000", 1, false)] // primary job in another college
    [InlineData("Y", "N", "N", "Active", "50", 0, false)] // secondary job
    public async Task GetPpsFacultyAsync_ReturnsFlaggedUnseparatedSvmPrimaryJobs(
        string senate, string federation, string teaching, string jobStatus, string subDiv, int isPrimary, bool expected)
    {
        // Arrange
        SetPpsJobs(new VwPersonJobPosition
        {
            Emplid = "10000001",
            FirstName = "Fay",
            LastName = "Culty",
            Jobcode = "001901",
            JobcodeDesc = "PROF-SFT-VM",
            Deptid = "072030",
            EmpAcdmcSenateFlg = senate,
            EmpAcdmcFederationFlg = federation,
            EmpTeachingFacultyFlg = teaching,
            JobStatus1 = jobStatus,
            SubDivCd = subDiv,
            Isprimary = isPrimary
        });

        // Act
        var result = await _instructorService.GetPpsFacultyAsync(TestContext.Current.CancellationToken);

        // Assert
        if (expected)
        {
            Assert.Equal(new PpsFacultyMember(null, "Fay", "Culty", "001901", "PROF-SFT-VM", "072030"), Assert.Single(result));
        }
        else
        {
            Assert.Empty(result);
        }
    }

    [Fact]
    public async Task GetPpsFacultyAsync_KeepsNewestEffectiveRowPerEmployee()
    {
        // Arrange: an older emeritus row listed before the current job
        VwPersonJobPosition Job(string jobcode, int year, int seq) => new()
        {
            Emplid = "10000001",
            FirstName = "F",
            LastName = "L",
            Jobcode = jobcode,
            EmpAcdmcSenateFlg = "Y",
            JobStatus1 = "Active",
            SubDivCd = "50",
            Isprimary = 1,
            Effdt = new DateTime(year, 7, 1, 0, 0, 0, DateTimeKind.Local),
            Effseq = seq
        };
        SetPpsJobs(Job("001132", 2020, 0), Job("001900", 2025, 0), Job("001901", 2025, 1));

        // Act
        var result = await _instructorService.GetPpsFacultyAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal("001901", Assert.Single(result).JobCode);
    }

    [Fact]
    public async Task GetPpsFacultyAsync_MapsEmployeeIdToCurrentMothraId()
    {
        // Arrange - 10000001 had their MothraId reissued, 10000002 is on leave with only a
        // non-current row, 10000003 has no AAUD user
        AaudUser User(string employeeId, string mothraId, int current) => new()
        {
            MothraId = mothraId,
            EmployeeId = employeeId,
            ClientId = mothraId,
            FirstName = "F",
            LastName = "L",
            DisplayFirstName = "F",
            DisplayLastName = "L",
            DisplayFullName = "L, F",
            Current = current
        };
        _aaudContext.AaudUsers.AddRange(
            User("10000001", "NEW00001", 1),
            User("10000001", "OLD00001", 0),
            User("10000002", "LEAVE002", 0));
        await _aaudContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        VwPersonJobPosition Job(string emplid) => new()
        {
            Emplid = emplid,
            FirstName = "F",
            LastName = "L",
            EmpAcdmcSenateFlg = "Y",
            JobStatus1 = "Active",
            SubDivCd = "50",
            Isprimary = 1
        };
        SetPpsJobs(Job("10000001"), Job("10000002"), Job("10000003"));

        // Act
        var result = await _instructorService.GetPpsFacultyAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(["NEW00001", "LEAVE002", null], result.Select(f => f.MothraId));
    }

    #endregion

    #region PersonDto Mapping Tests

    [Fact]
    public async Task GetInstructorAsync_MapsVolunteerWosCorrectly()
    {
        // Arrange - VolunteerWos is byte? in entity, bool in DTO
        _context.Persons.Add(new EffortPerson { PersonId = 1, TermCode = 202410, FirstName = "John", LastName = "Doe", EffortDept = "VME", EffortTitleCode = "1234", VolunteerWos = 1 });
        _context.Persons.Add(new EffortPerson { PersonId = 2, TermCode = 202410, FirstName = "Jane", LastName = "Smith", EffortDept = "VME", EffortTitleCode = "1234", VolunteerWos = 0 });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var instructor1 = await _instructorService.GetInstructorAsync(1, 202410, TestContext.Current.CancellationToken);
        var instructor2 = await _instructorService.GetInstructorAsync(2, 202410, TestContext.Current.CancellationToken);

        // Assert
        Assert.NotNull(instructor1);
        Assert.True(instructor1.VolunteerWos);
        Assert.NotNull(instructor2);
        Assert.False(instructor2.VolunteerWos);
    }

    [Fact]
    public async Task GetInstructorAsync_MapsPercentFields()
    {
        // Arrange - PercentAdmin and PercentClinical are double to match SQL float
        _context.Persons.Add(new EffortPerson
        {
            PersonId = 1,
            TermCode = 202410,
            FirstName = "Jane",
            LastName = "Test",
            EffortDept = "VME",
            EffortTitleCode = "1234",
            PercentAdmin = 12.5,
            PercentClinical = 33.33
        });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var dto = await _instructorService.GetInstructorAsync(1, 202410, TestContext.Current.CancellationToken);

        // Assert
        Assert.NotNull(dto);
        Assert.Equal(12.5, dto.PercentAdmin);
        Assert.Equal(33.33, dto.PercentClinical);
    }

    [Fact]
    public async Task GetInstructorAsync_MapsLastEmailedFieldsCorrectly()
    {
        // Arrange - LastEmailed maps to LastEmailedDate, LastEmailedBy resolved to sender name
        var emailedDate = new DateTime(2024, 10, 15, 14, 30, 0, DateTimeKind.Local);
        var senderId = 999;

        _context.Persons.Add(new EffortPerson
        {
            PersonId = 1,
            TermCode = 202410,
            FirstName = "John",
            LastName = "Doe",
            EffortDept = "VME",
            EffortTitleCode = "1234",
            LastEmailed = emailedDate,
            LastEmailedBy = senderId
        });
        _context.Persons.Add(new EffortPerson
        {
            PersonId = 2,
            TermCode = 202410,
            FirstName = "Jane",
            LastName = "Smith",
            EffortDept = "VME",
            EffortTitleCode = "1234",
            LastEmailed = null,
            LastEmailedBy = null
        });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Add instructor's ViperPerson (for MailId resolution via .Include(p => p.ViperPerson))
        _context.ViperPersons.Add(new ViperPerson
        {
            PersonId = 1,
            FirstName = "John",
            LastName = "Doe",
            MailId = "jdoe"
        });
        // Instructor 2 has a ViperPerson but no MailId set
        _context.ViperPersons.Add(new ViperPerson
        {
            PersonId = 2,
            FirstName = "Jane",
            LastName = "Smith"
        });
        // Add sender to ViperPersons (cross-schema reference in EffortDbContext) for name lookup
        _context.ViperPersons.Add(new ViperPerson
        {
            PersonId = senderId,
            FirstName = "Admin",
            LastName = "User"
        });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var instructor1 = await _instructorService.GetInstructorAsync(1, 202410, TestContext.Current.CancellationToken);
        var instructor2 = await _instructorService.GetInstructorAsync(2, 202410, TestContext.Current.CancellationToken);

        // Assert - instructor with email history and ViperPerson (MailId resolved)
        Assert.NotNull(instructor1);
        Assert.Equal(emailedDate, instructor1.LastEmailedDate);
        Assert.Equal("Admin User", instructor1.LastEmailedBy);
        Assert.Equal("jdoe", instructor1.MailId);

        // Assert - instructor without email history and no ViperPerson (MailId null)
        Assert.NotNull(instructor2);
        Assert.Null(instructor2.LastEmailedDate);
        Assert.Null(instructor2.LastEmailedBy);
        Assert.Null(instructor2.MailId);
    }

    #endregion

    #region GetTitleCodesAsync Tests

    [Fact]
    public async Task GetTitleCodesAsync_ReturnsEmptyList_WhenConnectionStringEmpty()
    {
        // The test setup uses empty connection strings, so the method should return empty list
        // This tests the graceful fallback behavior when the database is not available
        var titleCodes = await _instructorService.GetTitleCodesAsync(TestContext.Current.CancellationToken);

        Assert.Empty(titleCodes);
    }

    #endregion

    #region GetJobGroupsAsync Tests

    [Fact]
    public async Task GetJobGroupsAsync_ReturnsEmptyList_WhenConnectionStringEmpty()
    {
        // The test setup uses empty connection strings, so the method should return empty list
        // This tests the graceful fallback behavior when the database is not available
        var jobGroups = await _instructorService.GetJobGroupsAsync(ct: TestContext.Current.CancellationToken);

        Assert.Empty(jobGroups);
    }

    #endregion

    #region Merit Job Group Filter Tests

    [Fact]
    public async Task GetInstructorsAsync_MeritOnly_IncludesUnconditionalJobGroups()
    {
        // Arrange — each unconditional group should be included
        var unconditionalGroups = new[] { "010", "011", "114", "311", "317", "335", "341" };
        for (var i = 0; i < unconditionalGroups.Length; i++)
        {
            _context.Persons.Add(new EffortPerson
            {
                PersonId = 100 + i,
                TermCode = 202410,
                FirstName = $"Person{i}",
                LastName = "Test",
                EffortDept = "VME",
                EffortTitleCode = "9999",
                JobGroupId = unconditionalGroups[i]
            });
        }
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var result = await _instructorService.GetInstructorsAsync(202410, meritOnly: true, ct: TestContext.Current.CancellationToken);

        // Assert — all unconditional groups included
        Assert.Equal(unconditionalGroups.Length, result.Count);
    }

    [Fact]
    public async Task GetInstructorsAsync_MeritOnly_IncludesGroup124_WithTitle001898()
    {
        // Arrange
        _context.Persons.Add(new EffortPerson
        {
            PersonId = 1,
            TermCode = 202410,
            FirstName = "Eligible",
            LastName = "Prof",
            EffortDept = "VME",
            EffortTitleCode = "001898",
            JobGroupId = "124"
        });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var result = await _instructorService.GetInstructorsAsync(202410, meritOnly: true, ct: TestContext.Current.CancellationToken);

        // Assert
        Assert.Single(result);
        Assert.Equal("124", result[0].JobGroupId);
    }

    [Fact]
    public async Task GetInstructorsAsync_MeritOnly_ExcludesGroup124_WithoutTitle001898()
    {
        // Arrange
        _context.Persons.Add(new EffortPerson
        {
            PersonId = 1,
            TermCode = 202410,
            FirstName = "Ineligible",
            LastName = "Prof",
            EffortDept = "VME",
            EffortTitleCode = "005555",
            JobGroupId = "124"
        });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var result = await _instructorService.GetInstructorsAsync(202410, meritOnly: true, ct: TestContext.Current.CancellationToken);

        // Assert
        Assert.Empty(result);
    }

    [Fact]
    public async Task GetInstructorsAsync_MeritOnly_IncludesGroupS56_WithTitle001067()
    {
        // Arrange
        _context.Persons.Add(new EffortPerson
        {
            PersonId = 1,
            TermCode = 202410,
            FirstName = "Eligible",
            LastName = "Prof",
            EffortDept = "VME",
            EffortTitleCode = "001067",
            JobGroupId = "S56"
        });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var result = await _instructorService.GetInstructorsAsync(202410, meritOnly: true, ct: TestContext.Current.CancellationToken);

        // Assert
        Assert.Single(result);
        Assert.Equal("S56", result[0].JobGroupId);
    }

    [Fact]
    public async Task GetInstructorsAsync_MeritOnly_ExcludesGroupS56_WithoutTitle001067()
    {
        // Arrange
        _context.Persons.Add(new EffortPerson
        {
            PersonId = 1,
            TermCode = 202410,
            FirstName = "Ineligible",
            LastName = "Prof",
            EffortDept = "VME",
            EffortTitleCode = "002222",
            JobGroupId = "S56"
        });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var result = await _instructorService.GetInstructorsAsync(202410, meritOnly: true, ct: TestContext.Current.CancellationToken);

        // Assert
        Assert.Empty(result);
    }

    [Fact]
    public async Task GetInstructorsAsync_MeritOnly_ExcludesNonEligibleJobGroups()
    {
        // Arrange
        _context.Persons.Add(new EffortPerson
        {
            PersonId = 1,
            TermCode = 202410,
            FirstName = "Other",
            LastName = "Prof",
            EffortDept = "VME",
            EffortTitleCode = "1234",
            JobGroupId = "999"
        });
        _context.Persons.Add(new EffortPerson
        {
            PersonId = 2,
            TermCode = 202410,
            FirstName = "Null",
            LastName = "Group",
            EffortDept = "VME",
            EffortTitleCode = "1234",
            JobGroupId = null
        });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var result = await _instructorService.GetInstructorsAsync(202410, meritOnly: true, ct: TestContext.Current.CancellationToken);

        // Assert
        Assert.Empty(result);
    }

    [Fact]
    public async Task GetInstructorsAsync_MeritOnly_Group124_ShortTitleCode_PaddedCorrectly()
    {
        // Arrange — title code "1898" should be padded to "001898" and match
        _context.Persons.Add(new EffortPerson
        {
            PersonId = 1,
            TermCode = 202410,
            FirstName = "Short",
            LastName = "Code",
            EffortDept = "VME",
            EffortTitleCode = "1898",
            JobGroupId = "124"
        });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var result = await _instructorService.GetInstructorsAsync(202410, meritOnly: true, ct: TestContext.Current.CancellationToken);

        // Assert — "1898" padded to "001898" matches
        Assert.Single(result);
    }

    #endregion

    #region BatchResolveDepartmentsAsync Tests

    [Fact]
    public async Task BatchResolveDepartmentsAsync_ReturnsEmptyDictionary_WhenNoMothraIds()
    {
        // Act
        var result = await _instructorService.BatchResolveDepartmentsAsync([], 202410, TestContext.Current.CancellationToken);

        // Assert
        Assert.Empty(result);
    }

    [Fact]
    public async Task BatchResolveDepartmentsAsync_ReturnsOverrideDept_WhenMothraIdHasOverride()
    {
        // Arrange
        var deptOverrides = EffortConstants.DepartmentOverrides;
        var overrideMothraId = deptOverrides.Keys.First();
        var expectedDept = deptOverrides[overrideMothraId];

        _aaudContext.Ids.Add(new Id
        {
            IdsPKey = "OVERRIDE001",
            IdsTermCode = "202410",
            IdsMothraid = overrideMothraId,
            IdsClientid = overrideMothraId
        });
        _aaudContext.Employees.Add(new Employee
        {
            EmpPKey = "OVERRIDE001",
            EmpTermCode = "202410",
            EmpClientid = overrideMothraId,
            EmpHomeDept = "072000",
            EmpAltDeptCode = "",
            EmpSchoolDivision = "VM",
            EmpCbuc = "99",
            EmpStatus = "A"
        });
        await _aaudContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var result = await _instructorService.BatchResolveDepartmentsAsync([overrideMothraId], 202410, TestContext.Current.CancellationToken);

        // Assert
        Assert.Single(result);
        Assert.Equal(expectedDept, result[overrideMothraId]);
    }

    [Fact]
    public async Task BatchResolveDepartmentsAsync_ReturnsVme_ForChristineJohnson_WithNoAcademicJob()
    {
        // Christine Johnson (00129082) has no academic-department job in AAUD and a
        // non-academic home/effort dept (072016), so the dept cannot be auto-derived.
        // The override pins her to VME.
        const string mothraId = "00129082";
        _aaudContext.Ids.Add(new Id
        {
            IdsPKey = "CJOHNSON01",
            IdsTermCode = "202410",
            IdsMothraid = mothraId,
            IdsClientid = mothraId
        });
        _aaudContext.Employees.Add(new Employee
        {
            EmpPKey = "CJOHNSON01",
            EmpTermCode = "202410",
            EmpClientid = mothraId,
            EmpHomeDept = "072016",
            EmpAltDeptCode = "",
            EmpEffortHomeDept = "072016",
            EmpSchoolDivision = "VM",
            EmpCbuc = "99",
            EmpStatus = "A"
        });
        await _aaudContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var result = await _instructorService.BatchResolveDepartmentsAsync([mothraId], 202410, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal("VME", result[mothraId]);
    }

    [Fact]
    public async Task BatchResolveDepartmentsAsync_ReturnsVsr_ForMichaelMison_WithNonAcademicJob()
    {
        // Michael Mison (02493928) only has a VMTH job (non-academic); the override
        // records his effort to VSR regardless of his AAUD job/employee depts.
        const string mothraId = "02493928";
        _aaudContext.Ids.Add(new Id
        {
            IdsPKey = "MISON00001",
            IdsTermCode = "202410",
            IdsMothraid = mothraId,
            IdsClientid = mothraId
        });
        _aaudContext.Employees.Add(new Employee
        {
            EmpPKey = "MISON00001",
            EmpTermCode = "202410",
            EmpClientid = mothraId,
            EmpHomeDept = "072000",
            EmpAltDeptCode = "",
            EmpEffortHomeDept = "072000",
            EmpSchoolDivision = "VM",
            EmpCbuc = "99",
            EmpStatus = "A"
        });
        await _aaudContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var result = await _instructorService.BatchResolveDepartmentsAsync([mothraId], 202410, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal("VSR", result[mothraId]);
    }

    [Fact]
    public async Task BatchResolveDepartmentsAsync_ReturnsAcademicDeptFromJobs_WhenAvailable()
    {
        // Arrange
        _aaudContext.Ids.Add(new Id
        {
            IdsPKey = "BATCH001",
            IdsTermCode = "202410",
            IdsMothraid = "11111111",
            IdsClientid = "11111111"
        });
        _aaudContext.Employees.Add(new Employee
        {
            EmpPKey = "BATCH001",
            EmpTermCode = "202410",
            EmpClientid = "11111111",
            EmpHomeDept = "072000",
            EmpAltDeptCode = "",
            EmpSchoolDivision = "VM",
            EmpCbuc = "99",
            EmpStatus = "A"
        });
        _aaudContext.Jobs.Add(new Job
        {
            JobPKey = "BATCH001",
            JobSeqNum = 1,
            JobTermCode = "202410",
            JobClientid = "11111111",
            JobDepartmentCode = "VME",
            JobPercentFulltime = 100,
            JobTitleCode = "1234",
            JobBargainingUnit = "99",
            JobSchoolDivision = "VM"
        });
        await _aaudContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var result = await _instructorService.BatchResolveDepartmentsAsync(["11111111"], 202410, TestContext.Current.CancellationToken);

        // Assert
        Assert.Single(result);
        Assert.Equal("VME", result["11111111"]);
    }

    [Fact]
    public async Task BatchResolveDepartmentsAsync_FallsBackToEmployeeFields_WhenNoAcademicJobDept()
    {
        // Arrange
        _aaudContext.Ids.Add(new Id
        {
            IdsPKey = "BATCH002",
            IdsTermCode = "202410",
            IdsMothraid = "22222222",
            IdsClientid = "22222222"
        });
        _aaudContext.Employees.Add(new Employee
        {
            EmpPKey = "BATCH002",
            EmpTermCode = "202410",
            EmpClientid = "22222222",
            EmpEffortHomeDept = "APC",
            EmpHomeDept = "072000",
            EmpAltDeptCode = "",
            EmpSchoolDivision = "VM",
            EmpCbuc = "99",
            EmpStatus = "A"
        });
        await _aaudContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var result = await _instructorService.BatchResolveDepartmentsAsync(["22222222"], 202410, TestContext.Current.CancellationToken);

        // Assert
        Assert.Single(result);
        Assert.Equal("APC", result["22222222"]);
    }

    [Fact]
    public async Task BatchResolveDepartmentsAsync_ReturnsUNK_WhenNoAaudData()
    {
        // Act - no AAUD data seeded for this MothraId
        var result = await _instructorService.BatchResolveDepartmentsAsync(["99999999"], 202410, TestContext.Current.CancellationToken);

        // Assert
        Assert.Single(result);
        Assert.Equal("UNK", result["99999999"]);
    }

    [Fact]
    public async Task BatchResolveDepartmentsAsync_ResolvesMultipleInstructorsCorrectly()
    {
        // Arrange - instructor 1: academic job dept
        _aaudContext.Ids.Add(new Id
        {
            IdsPKey = "MULTI001",
            IdsTermCode = "202410",
            IdsMothraid = "AAA11111",
            IdsClientid = "AAA11111"
        });
        _aaudContext.Employees.Add(new Employee
        {
            EmpPKey = "MULTI001",
            EmpTermCode = "202410",
            EmpClientid = "AAA11111",
            EmpHomeDept = "072000",
            EmpAltDeptCode = "",
            EmpSchoolDivision = "VM",
            EmpCbuc = "99",
            EmpStatus = "A"
        });
        _aaudContext.Jobs.Add(new Job
        {
            JobPKey = "MULTI001",
            JobSeqNum = 1,
            JobTermCode = "202410",
            JobClientid = "AAA11111",
            JobDepartmentCode = "PMI",
            JobPercentFulltime = 100,
            JobTitleCode = "1234",
            JobBargainingUnit = "99",
            JobSchoolDivision = "VM"
        });

        // Arrange - instructor 2: employee fallback
        _aaudContext.Ids.Add(new Id
        {
            IdsPKey = "MULTI002",
            IdsTermCode = "202410",
            IdsMothraid = "BBB22222",
            IdsClientid = "BBB22222"
        });
        _aaudContext.Employees.Add(new Employee
        {
            EmpPKey = "MULTI002",
            EmpTermCode = "202410",
            EmpClientid = "BBB22222",
            EmpEffortHomeDept = "VSR",
            EmpHomeDept = "072000",
            EmpAltDeptCode = "",
            EmpSchoolDivision = "VM",
            EmpCbuc = "99",
            EmpStatus = "A"
        });

        await _aaudContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var result = await _instructorService.BatchResolveDepartmentsAsync(
            ["AAA11111", "BBB22222", "CCC33333"], 202410, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(3, result.Count);
        Assert.Equal("PMI", result["AAA11111"]);
        Assert.Equal("VSR", result["BBB22222"]);
        Assert.Equal("UNK", result["CCC33333"]); // No AAUD data
    }

    [Fact]
    public async Task BatchResolveDepartmentsAsync_SkipsNullAndEmptyMothraIds()
    {
        // Act
        var result = await _instructorService.BatchResolveDepartmentsAsync(["", null!], 202410, TestContext.Current.CancellationToken);

        // Assert
        Assert.Empty(result);
    }

    [Fact]
    public async Task BatchResolveDepartmentsAsync_IsCaseInsensitive()
    {
        // Arrange
        _aaudContext.Ids.Add(new Id
        {
            IdsPKey = "CASE001",
            IdsTermCode = "202410",
            IdsMothraid = "CASE1234",
            IdsClientid = "CASE1234"
        });
        _aaudContext.Employees.Add(new Employee
        {
            EmpPKey = "CASE001",
            EmpTermCode = "202410",
            EmpClientid = "CASE1234",
            EmpEffortHomeDept = "PHR",
            EmpHomeDept = "072000",
            EmpAltDeptCode = "",
            EmpSchoolDivision = "VM",
            EmpCbuc = "99",
            EmpStatus = "A"
        });
        await _aaudContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act - query with different case
        var result = await _instructorService.BatchResolveDepartmentsAsync(["case1234"], 202410, TestContext.Current.CancellationToken);

        // Assert
        Assert.Single(result);
        Assert.True(result.ContainsKey("case1234"));
    }

    #endregion
}
