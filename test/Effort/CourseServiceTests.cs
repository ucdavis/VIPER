using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Viper.Areas.Effort;
using Viper.Areas.Effort.Models.DTOs.Requests;
using Viper.Areas.Effort.Models.DTOs.Responses;
using Viper.Areas.Effort.Models.Entities;
using Viper.Areas.Effort.Services;
using Viper.Classes.SQLContext;
using Viper.Models.Courses;

namespace Viper.test.Effort;

/// <summary>
/// Unit tests for CourseService course management operations.
/// Note: Banner search tests are skipped as they require a real database with the
/// sp_search_banner_courses stored procedure. Use integration tests for Banner functionality.
/// </summary>
public sealed class CourseServiceTests : IDisposable
{
    private readonly EffortDbContext _context;
    private readonly CoursesContext _coursesContext;
    private readonly IEffortAuditService _auditServiceMock;
    private readonly ICourseClassificationService _classificationService;
    private readonly ILogger<CourseService> _loggerMock;
    private readonly IEffortPermissionService _permissionServiceMock;
    private readonly CourseService _courseService;

    public CourseServiceTests()
    {
        var effortOptions = new DbContextOptionsBuilder<EffortDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        _context = new EffortDbContext(effortOptions);

        var coursesOptions = new DbContextOptionsBuilder<CoursesContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        _coursesContext = new CoursesContext(coursesOptions);

        _auditServiceMock = Substitute.For<IEffortAuditService>();
        _classificationService = new CourseClassificationService();
        _loggerMock = Substitute.For<ILogger<CourseService>>();
        _permissionServiceMock = Substitute.For<IEffortPermissionService>();
        _permissionServiceMock.IsTermEditableAsync(Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns(true);

        // Setup synchronous audit methods used within transactions
        _auditServiceMock
            .AddCourseChangeAudit(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<string>(), Arg.Any<object?>(), Arg.Any<object?>());

        _courseService = new CourseService(_context, _coursesContext, _auditServiceMock, _classificationService,
            new CrossListService(_context, _coursesContext, _auditServiceMock, Substitute.For<ILogger<CrossListService>>()),
            _permissionServiceMock, _loggerMock);
    }

    public void Dispose()
    {
        _context.Dispose();
        _coursesContext.Dispose();
    }

    #region GetCoursesAsync Tests

    [Fact]
    public async Task GetCoursesAsync_ReturnsAllCoursesForTerm_OrderedBySubjCodeCrseNumbSeqNumb()
    {
        // Arrange
        _context.Courses.AddRange(
            new EffortCourse { Id = 1, TermCode = 202410, Crn = "12345", SubjCode = "VME", CrseNumb = "200", SeqNumb = "001", Enrollment = 10, Units = 4, CustDept = "VME" },
            new EffortCourse { Id = 2, TermCode = 202410, Crn = "12346", SubjCode = "DVM", CrseNumb = "443", SeqNumb = "001", Enrollment = 20, Units = 4, CustDept = "DVM" },
            new EffortCourse { Id = 3, TermCode = 202410, Crn = "12347", SubjCode = "DVM", CrseNumb = "443", SeqNumb = "002", Enrollment = 15, Units = 4, CustDept = "DVM" }
        );
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var courses = await _courseService.GetCoursesAsync(202410, ct: TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(3, courses.Count);
        Assert.Equal("DVM", courses[0].SubjCode);
        Assert.Equal("001", courses[0].SeqNumb);
        Assert.Equal("DVM", courses[1].SubjCode);
        Assert.Equal("002", courses[1].SeqNumb);
        Assert.Equal("VME", courses[2].SubjCode);
    }

    [Fact]
    public async Task GetCoursesAsync_FiltersByDepartment_WhenDepartmentProvided()
    {
        // Arrange
        _context.Courses.AddRange(
            new EffortCourse { Id = 1, TermCode = 202410, Crn = "12345", SubjCode = "VME", CrseNumb = "200", SeqNumb = "001", Enrollment = 10, Units = 4, CustDept = "VME" },
            new EffortCourse { Id = 2, TermCode = 202410, Crn = "12346", SubjCode = "DVM", CrseNumb = "443", SeqNumb = "001", Enrollment = 20, Units = 4, CustDept = "DVM" }
        );
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var courses = await _courseService.GetCoursesAsync(202410, "DVM", TestContext.Current.CancellationToken);

        // Assert
        Assert.Single(courses);
        Assert.Equal("DVM", courses[0].CustDept);
    }

    [Fact]
    public async Task GetCoursesAsync_ReturnsEmptyList_WhenNoCoursesExistForTerm()
    {
        // Act
        var courses = await _courseService.GetCoursesAsync(999999, ct: TestContext.Current.CancellationToken);

        // Assert
        Assert.Empty(courses);
    }

    #endregion

    #region GetCourseAsync Tests

    [Fact]
    public async Task GetCourseAsync_ReturnsCourse_WhenCourseExists()
    {
        // Arrange
        _context.Courses.Add(new EffortCourse { Id = 1, TermCode = 202410, Crn = "12345", SubjCode = "DVM", CrseNumb = "443", SeqNumb = "001", Enrollment = 20, Units = 4, CustDept = "DVM" });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var course = await _courseService.GetCourseAsync(1, TestContext.Current.CancellationToken);

        // Assert
        Assert.NotNull(course);
        Assert.Equal(1, course.Id);
        Assert.Equal("DVM", course.SubjCode);
        Assert.Equal("443", course.CrseNumb);
    }

    [Fact]
    public async Task GetCourseAsync_ReturnsNull_WhenCourseDoesNotExist()
    {
        // Act
        var course = await _courseService.GetCourseAsync(999, TestContext.Current.CancellationToken);

        // Assert
        Assert.Null(course);
    }

    #endregion

    #region ImportCourseForSelfAsync Tests

    [Fact]
    public async Task ImportCourseForSelfAsync_ReturnsParent_WhenExistingCourseIsCrossListChild()
    {
        // Arrange
        _context.Courses.AddRange(
            new EffortCourse { Id = 1, TermCode = 202410, Crn = "11111", SubjCode = "VME", CrseNumb = "200", SeqNumb = "001", Enrollment = 10, Units = 4, CustDept = "VME" },
            new EffortCourse { Id = 2, TermCode = 202410, Crn = "22222", SubjCode = "PMI", CrseNumb = "200", SeqNumb = "001", Enrollment = 5, Units = 4, CustDept = "PMI" });
        _context.CourseRelationships.Add(new CourseRelationship { Id = 1, ParentCourseId = 1, ChildCourseId = 2, RelationshipType = "CrossList" });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var result = await _courseService.ImportCourseForSelfAsync(202410, "22222", ct: TestContext.Current.CancellationToken);

        // Assert
        Assert.True(result.Success);
        Assert.Equal(1, result.Course?.Id);
    }

    #endregion

    #region CreateCourseAsync Tests

    [Fact]
    public async Task CreateCourseAsync_CreatesCourse_WithValidData()
    {
        // Arrange
        _context.Terms.Add(new EffortTerm { TermCode = 202410 });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var request = new CreateCourseRequest
        {
            TermCode = 202410,
            Crn = "99999",
            SubjCode = "TST",
            CrseNumb = "101",
            SeqNumb = "001",
            Enrollment = 25,
            Units = 4,
            CustDept = "DVM"
        };

        // Act
        var course = await _courseService.CreateCourseAsync(request, TestContext.Current.CancellationToken);

        // Assert
        Assert.NotNull(course);
        Assert.Equal("99999", course.Crn);
        Assert.Equal("TST", course.SubjCode);
        Assert.Equal("101", course.CrseNumb);
        Assert.Equal(25, course.Enrollment);
        Assert.Equal(4, course.Units);
        Assert.Equal("DVM", course.CustDept);

        // Verify saved to database
        var savedCourse = await _context.Courses.FirstOrDefaultAsync(c => c.Crn == "99999", TestContext.Current.CancellationToken);
        Assert.NotNull(savedCourse);
    }

    [Fact]
    public async Task CreateCourseAsync_TrimsAndUppercasesStringFields()
    {
        // Arrange
        _context.Terms.Add(new EffortTerm { TermCode = 202410 });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var request = new CreateCourseRequest
        {
            TermCode = 202410,
            Crn = " 99999 ",
            SubjCode = " tst ",
            CrseNumb = " 101 ",
            SeqNumb = " 001 ",
            Enrollment = 25,
            Units = 4,
            CustDept = "DVM"
        };

        // Act
        var course = await _courseService.CreateCourseAsync(request, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal("99999", course.Crn);
        Assert.Equal("TST", course.SubjCode);
        Assert.Equal("101", course.CrseNumb);
        Assert.Equal("001", course.SeqNumb);
        Assert.Equal("DVM", course.CustDept);
    }

    [Fact]
    public void IsValidCustodialDepartment_ReturnsFalse_ForInvalidDepartment()
    {
        // Act & Assert
        Assert.False(_courseService.IsValidCustodialDepartment("INVALID"));
    }

    [Fact]
    public void IsValidCustodialDepartment_ReturnsTrue_ForValidDepartment()
    {
        // Act & Assert
        Assert.True(_courseService.IsValidCustodialDepartment("DVM"));
        Assert.True(_courseService.IsValidCustodialDepartment("dvm")); // Case insensitive
    }

    [Fact]
    public async Task CourseExistsAsync_ReturnsTrue_WhenCourseExists()
    {
        // Arrange
        _context.Courses.Add(new EffortCourse { Id = 1, TermCode = 202410, Crn = "99999", SubjCode = "TST", CrseNumb = "101", SeqNumb = "001", Enrollment = 25, Units = 4, CustDept = "DVM" });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act & Assert
        Assert.True(await _courseService.CourseExistsAsync(202410, "99999", 4, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task CourseExistsAsync_ReturnsFalse_WhenCourseDoesNotExist()
    {
        // Act & Assert
        Assert.False(await _courseService.CourseExistsAsync(202410, "99999", 4, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task CourseExistsAsync_ReturnsFalse_WhenSameCrnDifferentUnits()
    {
        // Arrange - course exists with 4 units
        _context.Courses.Add(new EffortCourse { Id = 1, TermCode = 202410, Crn = "99999", SubjCode = "TST", CrseNumb = "101", SeqNumb = "001", Enrollment = 25, Units = 4, CustDept = "DVM" });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act & Assert - checking for 2 units should return false
        Assert.False(await _courseService.CourseExistsAsync(202410, "99999", 2, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task CreateCourseAsync_CreatesAuditEntry()
    {
        // Arrange
        _context.Terms.Add(new EffortTerm { TermCode = 202410 });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var request = new CreateCourseRequest
        {
            TermCode = 202410,
            Crn = "99999",
            SubjCode = "TST",
            CrseNumb = "101",
            SeqNumb = "001",
            Enrollment = 25,
            Units = 4,
            CustDept = "DVM"
        };

        // Act
        await _courseService.CreateCourseAsync(request, TestContext.Current.CancellationToken);

        // Assert
        _auditServiceMock.Received(1).AddCourseChangeAudit(
                Arg.Any<int>(),
                202410,
                "CreateCourse",
                Arg.Is<object?>(x => x == null),
                Arg.Any<object>());
    }

    #endregion

    #region UpdateCourseAsync Tests

    [Fact]
    public async Task UpdateCourseAsync_UpdatesCourse_WithValidData()
    {
        // Arrange
        _context.Courses.Add(new EffortCourse { Id = 1, TermCode = 202410, Crn = "12345", SubjCode = "DVM", CrseNumb = "443", SeqNumb = "001", Enrollment = 20, Units = 4, CustDept = "DVM" });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var request = new UpdateCourseRequest
        {
            Enrollment = 30,
            Units = 5,
            CustDept = "VME"
        };

        // Act
        var course = await _courseService.UpdateCourseAsync(1, request, TestContext.Current.CancellationToken);

        // Assert
        Assert.NotNull(course);
        Assert.Equal(30, course.Enrollment);
        Assert.Equal(5, course.Units);
        Assert.Equal("VME", course.CustDept);
    }

    [Fact]
    public async Task UpdateCourseAsync_ReturnsNull_WhenCourseDoesNotExist()
    {
        // Arrange
        var request = new UpdateCourseRequest
        {
            Enrollment = 30,
            Units = 5,
            CustDept = "VME"
        };

        // Act
        var course = await _courseService.UpdateCourseAsync(999, request, TestContext.Current.CancellationToken);

        // Assert
        Assert.Null(course);
    }

    [Fact]
    public async Task UpdateCourseAsync_ThrowsArgumentException_ForInvalidCustodialDepartment()
    {
        // Arrange
        _context.Courses.Add(new EffortCourse { Id = 1, TermCode = 202410, Crn = "12345", SubjCode = "DVM", CrseNumb = "443", SeqNumb = "001", Enrollment = 20, Units = 4, CustDept = "DVM" });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var request = new UpdateCourseRequest
        {
            Enrollment = 30,
            Units = 5,
            CustDept = "INVALID"
        };

        // Act & Assert
        var exception = await Assert.ThrowsAsync<ArgumentException>(
            () => _courseService.UpdateCourseAsync(1, request, TestContext.Current.CancellationToken)
        );
        Assert.Contains("Invalid custodial department", exception.Message);
    }

    [Fact]
    public async Task UpdateCourseAsync_CreatesAuditEntryWithOldAndNewValues()
    {
        // Arrange
        _context.Courses.Add(new EffortCourse { Id = 1, TermCode = 202410, Crn = "12345", SubjCode = "DVM", CrseNumb = "443", SeqNumb = "001", Enrollment = 20, Units = 4, CustDept = "DVM" });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var request = new UpdateCourseRequest
        {
            Enrollment = 30,
            Units = 5,
            CustDept = "VME"
        };

        // Act
        await _courseService.UpdateCourseAsync(1, request, TestContext.Current.CancellationToken);

        // Assert
        _auditServiceMock.Received(1).AddCourseChangeAudit(
                1,
                202410,
                "UpdateCourse",
                Arg.Any<object>(), // Old values
                Arg.Any<object>()); // New values
    }

    #endregion

    #region UpdateCourseEnrollmentAsync Tests

    [Fact]
    public async Task UpdateCourseEnrollmentAsync_UpdatesEnrollment_ForRCourse()
    {
        // Arrange - R-course ends with 'R'
        _context.Courses.Add(new EffortCourse { Id = 1, TermCode = 202410, Crn = "12345", SubjCode = "DVM", CrseNumb = "443R", SeqNumb = "001", Enrollment = 20, Units = 4, CustDept = "DVM" });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var course = await _courseService.UpdateCourseEnrollmentAsync(1, 50, TestContext.Current.CancellationToken);

        // Assert
        Assert.NotNull(course);
        Assert.Equal(50, course.Enrollment);
    }

    [Fact]
    public async Task UpdateCourseEnrollmentAsync_ThrowsInvalidOperationException_ForNonRCourse()
    {
        // Arrange - Non R-course (doesn't end with 'R')
        _context.Courses.Add(new EffortCourse { Id = 1, TermCode = 202410, Crn = "12345", SubjCode = "DVM", CrseNumb = "443", SeqNumb = "001", Enrollment = 20, Units = 4, CustDept = "DVM" });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _courseService.UpdateCourseEnrollmentAsync(1, 50, TestContext.Current.CancellationToken)
        );
        Assert.Contains("not an R-course", exception.Message);
    }

    [Fact]
    public async Task UpdateCourseEnrollmentAsync_ReturnsNull_WhenCourseDoesNotExist()
    {
        // Act
        var course = await _courseService.UpdateCourseEnrollmentAsync(999, 50, TestContext.Current.CancellationToken);

        // Assert
        Assert.Null(course);
    }

    #endregion

    #region DeleteCourseAsync Tests

    [Fact]
    public async Task DeleteCourseAsync_DeletesCourse_WhenCourseExists()
    {
        // Arrange
        _context.Courses.Add(new EffortCourse { Id = 1, TermCode = 202410, Crn = "12345", SubjCode = "DVM", CrseNumb = "443", SeqNumb = "001", Enrollment = 20, Units = 4, CustDept = "DVM" });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var result = await _courseService.DeleteCourseAsync(1, TestContext.Current.CancellationToken);

        // Assert
        Assert.True(result);
        Assert.Null(await _context.Courses.FindAsync(new object?[] { 1 }, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task DeleteCourseAsync_ReturnsFalse_WhenCourseDoesNotExist()
    {
        // Act
        var result = await _courseService.DeleteCourseAsync(999, TestContext.Current.CancellationToken);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public async Task DeleteCourseAsync_DeletesAssociatedRecords()
    {
        // Arrange
        var course = new EffortCourse { Id = 1, TermCode = 202410, Crn = "12345", SubjCode = "DVM", CrseNumb = "443", SeqNumb = "001", Enrollment = 20, Units = 4, CustDept = "DVM" };
        _context.Courses.Add(course);
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        _context.Records.AddRange(
            new EffortRecord { Id = 1, TermCode = 202410, CourseId = 1, PersonId = 100 },
            new EffortRecord { Id = 2, TermCode = 202410, CourseId = 1, PersonId = 101 }
        );
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var result = await _courseService.DeleteCourseAsync(1, TestContext.Current.CancellationToken);

        // Assert
        Assert.True(result);
        Assert.Empty(await _context.Records.Where(r => r.CourseId == 1).ToListAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task DeleteCourseAsync_CreatesAuditEntry()
    {
        // Arrange
        _context.Courses.Add(new EffortCourse { Id = 1, TermCode = 202410, Crn = "12345", SubjCode = "DVM", CrseNumb = "443", SeqNumb = "001", Enrollment = 20, Units = 4, CustDept = "DVM" });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        await _courseService.DeleteCourseAsync(1, TestContext.Current.CancellationToken);

        // Assert
        _auditServiceMock.Received(1).AddCourseChangeAudit(
                1,
                202410,
                "DeleteCourse",
                Arg.Any<object>(), // Course info
                Arg.Is<object?>(x => x == null));
    }

    [Fact]
    public async Task DeleteCourseAsync_RemovesCrossListLinks()
    {
        _context.Courses.AddRange(
            new EffortCourse { Id = 1, TermCode = 202410, Crn = "11111", SubjCode = "APC", CrseNumb = "100", SeqNumb = "A01", Enrollment = 20, Units = 4, CustDept = "APC" },
            new EffortCourse { Id = 2, TermCode = 202410, Crn = "22222", SubjCode = "NPB", CrseNumb = "123", SeqNumb = "A01", Enrollment = 10, Units = 4, CustDept = "APC" },
            new EffortCourse { Id = 3, TermCode = 202410, Crn = "33333", SubjCode = "VME", CrseNumb = "200", SeqNumb = "A01", Enrollment = 10, Units = 4, CustDept = "VME" },
            new EffortCourse { Id = 4, TermCode = 202410, Crn = "44444", SubjCode = "PHR", CrseNumb = "200", SeqNumb = "A01", Enrollment = 10, Units = 4, CustDept = "PHR" });
        _context.CourseRelationships.AddRange(
            new CourseRelationship { Id = 1, ParentCourseId = 1, ChildCourseId = 2, RelationshipType = "CrossList" },
            // An unrelated link in the same term must survive
            new CourseRelationship { Id = 2, ParentCourseId = 3, ChildCourseId = 4, RelationshipType = "CrossList" });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await _courseService.DeleteCourseAsync(2, TestContext.Current.CancellationToken);

        Assert.True(result);
        Assert.Equal(2, Assert.Single(await _context.CourseRelationships.ToListAsync(TestContext.Current.CancellationToken)).Id);
        _auditServiceMock.Received(1).AddCourseChangeAudit(1, 202410, "DeleteCourseRelationship", Arg.Any<object>(), Arg.Is<object?>(x => x == null));
    }

    #endregion

    #region CanDeleteCourseAsync Tests

    [Fact]
    public async Task CanDeleteCourseAsync_ReturnsTrueAndZeroCount_WhenNoRecords()
    {
        // Arrange
        _context.Courses.Add(new EffortCourse { Id = 1, TermCode = 202410, Crn = "12345", SubjCode = "DVM", CrseNumb = "443", SeqNumb = "001", Enrollment = 20, Units = 4, CustDept = "DVM" });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var (canDelete, recordCount) = await _courseService.CanDeleteCourseAsync(1, TestContext.Current.CancellationToken);

        // Assert
        Assert.True(canDelete);
        Assert.Equal(0, recordCount);
    }

    [Fact]
    public async Task CanDeleteCourseAsync_ReturnsTrueWithRecordCount_WhenRecordsExist()
    {
        // Arrange
        _context.Courses.Add(new EffortCourse { Id = 1, TermCode = 202410, Crn = "12345", SubjCode = "DVM", CrseNumb = "443", SeqNumb = "001", Enrollment = 20, Units = 4, CustDept = "DVM" });
        _context.Records.AddRange(
            new EffortRecord { Id = 1, TermCode = 202410, CourseId = 1, PersonId = 100 },
            new EffortRecord { Id = 2, TermCode = 202410, CourseId = 1, PersonId = 101 },
            new EffortRecord { Id = 3, TermCode = 202410, CourseId = 1, PersonId = 102 }
        );
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var (canDelete, recordCount) = await _courseService.CanDeleteCourseAsync(1, TestContext.Current.CancellationToken);

        // Assert
        Assert.True(canDelete); // Always true - deletion is allowed
        Assert.Equal(3, recordCount);
    }

    #endregion

    #region GetValidCustodialDepartments Tests

    [Fact]
    public void GetValidCustodialDepartments_ReturnsAllValidDepartments()
    {
        // Act
        var departments = _courseService.GetValidCustodialDepartments();

        // Assert
        Assert.Contains("APC", departments);
        Assert.Contains("VMB", departments);
        Assert.Contains("VME", departments);
        Assert.Contains("VSR", departments);
        Assert.Contains("PMI", departments);
        Assert.Contains("PHR", departments);
        Assert.Contains("UNK", departments);
        Assert.Contains("DVM", departments);
        Assert.Contains("VET", departments);
        Assert.Equal(9, departments.Count);
    }

    #endregion

    #region SearchBannerCoursesAsync Tests

    // Note: SearchBannerCoursesAsync tests are skipped because the method now calls
    // the sp_search_banner_courses stored procedure via raw SQL, which requires
    // a real database connection. These tests should be run as integration tests.

    [Fact]
    public async Task SearchBannerCoursesAsync_ThrowsArgumentException_WhenNoParametersProvided()
    {
        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(
            () => _courseService.SearchBannerCoursesAsync(202410, ct: TestContext.Current.CancellationToken));
    }

    #endregion

    #region ImportCourseFromBannerAsync Tests

    [Fact]
    public async Task ImportCourseFromBannerAsync_ImportsCourse_WithCorrectDataMapping()
    {
        // Arrange
        var bannerCourse = new BannerCourseDto
        {
            Crn = "12345",
            SubjCode = "DVM",
            CrseNumb = "443",
            SeqNumb = "001",
            Enrollment = 20,
            UnitType = "F",
            UnitLow = 4,
            UnitHigh = 4,
            DeptCode = "72030"
        };

        var request = new ImportCourseRequest
        {
            TermCode = 202410,
            Crn = "12345"
        };

        // Act
        var course = await _courseService.ImportCourseFromBannerAsync(request, bannerCourse, TestContext.Current.CancellationToken);

        // Assert
        Assert.NotNull(course);
        Assert.Equal("12345", course.Crn);
        Assert.Equal("DVM", course.SubjCode);
        Assert.Equal("443", course.CrseNumb);
        Assert.Equal("001", course.SeqNumb);
        Assert.Equal(20, course.Enrollment);
        Assert.Equal(4, course.Units);
        // DVM is a valid SVM subject code, so it becomes the custodial department directly
        Assert.Equal("DVM", course.CustDept);
    }

    [Theory]
    [InlineData("22222", "NPB", "123", true)]
    [InlineData("11111", "APC", "100", false)]
    public async Task ImportCourseFromBannerAsync_LinksCrossListPartner(string crn, string subj, string crse, bool importedIsChild)
    {
        // Arrange: the partner is already in the term; APC (SVM subject) is always the parent
        var ct = TestContext.Current.CancellationToken;
        var (partnerCrn, partnerSubj, partnerCrse) = importedIsChild ? ("11111", "APC", "100") : ("22222", "NPB", "123");
        _context.Courses.Add(new EffortCourse { Id = 1, TermCode = 202410, Crn = partnerCrn, SubjCode = partnerSubj, CrseNumb = partnerCrse, SeqNumb = "001", Enrollment = 10, Units = 4, CustDept = "APC" });
        foreach (var (c, s, n) in new[] { ("11111", "APC", "100"), ("22222", "NPB", "123") })
        {
            _coursesContext.Baseinfos.Add(new Baseinfo
            {
                BaseinfoPkey = c,
                BaseinfoTermCode = "202410",
                BaseinfoCrn = c,
                BaseinfoSubjCode = s,
                BaseinfoCrseNumb = n,
                BaseinfoSeqNumb = "001",
                BaseinfoTitle = "Course",
                BaseinfoUnitType = "F",
                BaseinfoUnitLow = 4,
                BaseinfoUnitHigh = 4,
                BaseinfoCollCode = "VM",
                BaseinfoDeptCode = s,
                BaseinfoXlistFlag = "Y",
                BaseinfoXlistGroup = "A0"
            });
        }
        await _context.SaveChangesAsync(ct);
        await _coursesContext.SaveChangesAsync(ct);
        var bannerCourse = new BannerCourseDto { Crn = crn, SubjCode = subj, CrseNumb = crse, SeqNumb = "001", Enrollment = 20, UnitType = "F", UnitLow = 4, UnitHigh = 4 };

        // Act
        var course = await _courseService.ImportCourseFromBannerAsync(new ImportCourseRequest { TermCode = 202410, Crn = crn }, bannerCourse, ct);

        // Assert
        var link = Assert.Single(_context.CourseRelationships.AsNoTracking());
        Assert.Equal(importedIsChild ? (1, course.Id) : (course.Id, 1), (link.ParentCourseId, link.ChildCourseId));
        Assert.Equal(importedIsChild ? 1 : null, course.ParentCourseId);
    }

    [Theory]
    [InlineData(true, true, "LAST, FIRST: VAR effort on NPB 123-A01 differs")]
    [InlineData(false, true, "needs staff review")]
    // A closed term is not reconciled: no link, no warning
    [InlineData(true, false, null)]
    public async Task ImportCourseFromBannerAsync_HidesCrossListDetails_WithoutFullAccess(bool fullAccess, bool termOpen, string? expected)
    {
        // NPB 123-A01 is already linked to APC 100-A01 with differing effort; importing A02 reports it
        var ct = TestContext.Current.CancellationToken;
        var courses = new[] { (1, "11111", "APC", "100", "A01"), (2, "22222", "NPB", "123", "A01"), (0, "33333", "NPB", "123", "A02") };
        foreach (var (id, crn, subj, crse, seq) in courses)
        {
            if (id > 0)
            {
                _context.Courses.Add(new EffortCourse { Id = id, TermCode = 202410, Crn = crn, SubjCode = subj, CrseNumb = crse, SeqNumb = seq, Enrollment = 10, Units = 4, CustDept = "APC" });
            }
            _coursesContext.Baseinfos.Add(new Baseinfo
            {
                BaseinfoPkey = crn,
                BaseinfoTermCode = "202410",
                BaseinfoCrn = crn,
                BaseinfoSubjCode = subj,
                BaseinfoCrseNumb = crse,
                BaseinfoSeqNumb = seq,
                BaseinfoTitle = "Course",
                BaseinfoUnitType = "F",
                BaseinfoUnitLow = 4,
                BaseinfoUnitHigh = 4,
                BaseinfoCollCode = "VM",
                BaseinfoDeptCode = subj,
                BaseinfoXlistFlag = "Y",
                BaseinfoXlistGroup = "A0"
            });
        }
        _context.CourseRelationships.Add(new CourseRelationship { ParentCourseId = 1, ChildCourseId = 2, RelationshipType = "CrossList" });
        _context.Persons.Add(new EffortPerson { PersonId = 10, TermCode = 202410, FirstName = "FIRST", LastName = "LAST" });
        _context.Records.AddRange(
            new EffortRecord { Id = 1, CourseId = 1, PersonId = 10, TermCode = 202410, EffortTypeId = "VAR", RoleId = 1, Hours = 0, Crn = "11111" },
            new EffortRecord { Id = 2, CourseId = 2, PersonId = 10, TermCode = 202410, EffortTypeId = "VAR", RoleId = 1, Hours = 12, Crn = "22222" });
        await _context.SaveChangesAsync(ct);
        await _coursesContext.SaveChangesAsync(ct);
        _permissionServiceMock.HasFullAccessAsync(Arg.Any<CancellationToken>()).Returns(fullAccess);
        _permissionServiceMock.IsTermEditableAsync(202410, Arg.Any<CancellationToken>()).Returns(termOpen);
        var bannerCourse = new BannerCourseDto { Crn = "33333", SubjCode = "NPB", CrseNumb = "123", SeqNumb = "A02", Enrollment = 20, UnitType = "F", UnitLow = 4, UnitHigh = 4 };

        var course = await _courseService.ImportCourseFromBannerAsync(new ImportCourseRequest { TermCode = 202410, Crn = "33333" }, bannerCourse, ct);

        if (expected == null)
        {
            Assert.Empty(course.CrossListWarnings);
            Assert.Single(await _context.CourseRelationships.ToListAsync(ct));
            return;
        }
        var warning = Assert.Single(course.CrossListWarnings);
        Assert.Contains(expected, warning);
        Assert.Equal(fullAccess, warning.Contains("LAST, FIRST"));
    }

    // Note: GetBannerCourseAsync tests are skipped because the method now uses
    // SearchBannerCoursesAsync which calls the sp_search_banner_courses stored procedure.
    // These tests should be run as integration tests against a real database.

    [Fact]
    public async Task ImportCourseFromBannerAsync_UsesDeptCodeMapping_WhenSubjCodeNotValidDept()
    {
        // Arrange - BIS is not a valid SVM department, so it should fall back to DeptCode mapping
        var bannerCourse = new BannerCourseDto
        {
            Crn = "12345",
            SubjCode = "BIS",
            CrseNumb = "101",
            SeqNumb = "001",
            Enrollment = 20,
            UnitType = "F",
            UnitLow = 4,
            UnitHigh = 4,
            DeptCode = "72030" // Should map to VME
        };

        var request = new ImportCourseRequest
        {
            TermCode = 202410,
            Crn = "12345"
        };

        // Act
        var course = await _courseService.ImportCourseFromBannerAsync(request, bannerCourse, TestContext.Current.CancellationToken);

        // Assert - DeptCode 72030 maps to VME when subject code is not a valid department
        Assert.Equal("VME", course.CustDept);
    }

    [Fact]
    public async Task ImportCourseFromBannerAsync_HandlesVariableUnitCourse_WithSpecifiedUnits()
    {
        // Arrange
        var bannerCourse = new BannerCourseDto
        {
            Crn = "12345",
            SubjCode = "DVM",
            CrseNumb = "443",
            SeqNumb = "001",
            Enrollment = 20,
            UnitType = "V",
            UnitLow = 1,
            UnitHigh = 4,
            DeptCode = "72030"
        };

        var request = new ImportCourseRequest
        {
            TermCode = 202410,
            Crn = "12345",
            Units = 3
        };

        // Act
        var course = await _courseService.ImportCourseFromBannerAsync(request, bannerCourse, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(3, course.Units);
    }

    [Fact]
    public async Task ImportCourseFromBannerAsync_UsesUnitLow_WhenNoUnitsSpecifiedForVariableCourse()
    {
        // Arrange
        var bannerCourse = new BannerCourseDto
        {
            Crn = "12345",
            SubjCode = "DVM",
            CrseNumb = "443",
            SeqNumb = "001",
            Enrollment = 20,
            UnitType = "V",
            UnitLow = 1,
            UnitHigh = 4,
            DeptCode = "72030"
        };

        var request = new ImportCourseRequest
        {
            TermCode = 202410,
            Crn = "12345"
            // Units not specified
        };

        // Act
        var course = await _courseService.ImportCourseFromBannerAsync(request, bannerCourse, TestContext.Current.CancellationToken);

        // Assert - should use UnitLow
        Assert.Equal(1, course.Units);
    }

    #endregion

    #region GetCourseEffortAsync Tests

    [Fact]
    public async Task GetCourseEffortAsync_ReturnsRecords_WithCorrectDtoMapping()
    {
        // Arrange
        var course = new EffortCourse { Id = 1, TermCode = 202410, Crn = "12345", SubjCode = "DVM", CrseNumb = "443", SeqNumb = "001", Enrollment = 20, Units = 4, CustDept = "DVM" };
        _context.Courses.Add(course);

        var role = new EffortRole { Id = 1, Description = "Instructor", SortOrder = 1 };
        _context.Roles.Add(role);

        var effortType = new EffortType { Id = "LEC", Description = "Lecture" };
        _context.EffortTypes.Add(effortType);

        var person = new EffortPerson { PersonId = 100, TermCode = 202410, FirstName = "Jane", LastName = "Smith", EffortTitleCode = "PROF", EffortDept = "VME" };
        _context.Persons.Add(person);

        _context.Records.Add(new EffortRecord
        {
            Id = 1,
            CourseId = 1,
            PersonId = 100,
            TermCode = 202410,
            EffortTypeId = "LEC",
            RoleId = 1,
            Hours = 10,
            Notes = "Test note",
            ModifiedDate = new DateTime(2024, 1, 15, 0, 0, 0, DateTimeKind.Local)
        });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var records = await _courseService.GetCourseEffortAsync(1, TestContext.Current.CancellationToken);

        // Assert
        Assert.Single(records);
        var record = records[0];
        Assert.Equal(1, record.EffortId);
        Assert.Equal(100, record.PersonId);
        Assert.Equal("Smith, Jane", record.InstructorName);
        Assert.Equal("LEC", record.EffortTypeId);
        Assert.Equal("Lecture", record.EffortTypeDescription);
        Assert.Equal(1, record.RoleId);
        Assert.Equal("Instructor", record.RoleDescription);
        Assert.Equal(10, record.Hours);
        Assert.Equal("Test note", record.Notes);
    }

    [Fact]
    public async Task GetCourseEffortAsync_ReturnsEmpty_WhenNoRecordsExist()
    {
        // Arrange
        _context.Courses.Add(new EffortCourse { Id = 1, TermCode = 202410, Crn = "12345", SubjCode = "DVM", CrseNumb = "443", SeqNumb = "001", Enrollment = 20, Units = 4, CustDept = "DVM" });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var records = await _courseService.GetCourseEffortAsync(1, TestContext.Current.CancellationToken);

        // Assert
        Assert.Empty(records);
    }

    [Fact]
    public async Task GetCourseEffortAsync_OrdersByLastNameThenFirstName()
    {
        // Arrange
        _context.Courses.Add(new EffortCourse { Id = 1, TermCode = 202410, Crn = "12345", SubjCode = "DVM", CrseNumb = "443", SeqNumb = "001", Enrollment = 20, Units = 4, CustDept = "DVM" });

        var role = new EffortRole { Id = 1, Description = "Instructor", SortOrder = 1 };
        _context.Roles.Add(role);
        var effortType = new EffortType { Id = "LEC", Description = "Lecture" };
        _context.EffortTypes.Add(effortType);

        _context.Persons.AddRange(
            new EffortPerson { PersonId = 100, TermCode = 202410, FirstName = "Zara", LastName = "Adams", EffortTitleCode = "PROF", EffortDept = "VME" },
            new EffortPerson { PersonId = 101, TermCode = 202410, FirstName = "Alice", LastName = "Adams", EffortTitleCode = "PROF", EffortDept = "VME" },
            new EffortPerson { PersonId = 102, TermCode = 202410, FirstName = "Bob", LastName = "Brown", EffortTitleCode = "PROF", EffortDept = "VME" }
        );
        _context.Records.AddRange(
            new EffortRecord { Id = 1, CourseId = 1, PersonId = 100, TermCode = 202410, EffortTypeId = "LEC", RoleId = 1 },
            new EffortRecord { Id = 2, CourseId = 1, PersonId = 101, TermCode = 202410, EffortTypeId = "LEC", RoleId = 1 },
            new EffortRecord { Id = 3, CourseId = 1, PersonId = 102, TermCode = 202410, EffortTypeId = "LEC", RoleId = 1 }
        );
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var records = await _courseService.GetCourseEffortAsync(1, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(3, records.Count);
        Assert.Equal("Adams, Alice", records[0].InstructorName);
        Assert.Equal("Adams, Zara", records[1].InstructorName);
        Assert.Equal("Brown, Bob", records[2].InstructorName);
    }

    #endregion

    #region GetPossibleInstructorsForCourseAsync Tests

    [Fact]
    public async Task GetPossibleInstructorsForCourseAsync_SplitsInstructorsIntoExistingAndOther()
    {
        // Arrange
        _context.Courses.Add(new EffortCourse { Id = 1, TermCode = 202410, Crn = "12345", SubjCode = "DVM", CrseNumb = "443", SeqNumb = "001", Enrollment = 20, Units = 4, CustDept = "DVM" });

        _context.Persons.AddRange(
            new EffortPerson { PersonId = 100, TermCode = 202410, FirstName = "Jane", LastName = "Smith", EffortTitleCode = "PROF", EffortDept = "VME" },
            new EffortPerson { PersonId = 101, TermCode = 202410, FirstName = "Bob", LastName = "Brown", EffortTitleCode = "PROF", EffortDept = "DVM" }
        );

        // Only person 100 has effort on the course
        _context.Records.Add(new EffortRecord { Id = 1, CourseId = 1, PersonId = 100, TermCode = 202410, EffortTypeId = "LEC", RoleId = 1 });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var result = await _courseService.GetPossibleInstructorsForCourseAsync(1, TestContext.Current.CancellationToken);

        // Assert
        Assert.Single(result.ExistingInstructors);
        Assert.Equal(100, result.ExistingInstructors[0].PersonId);
        Assert.Single(result.OtherInstructors);
        Assert.Equal(101, result.OtherInstructors[0].PersonId);
    }

    [Fact]
    public async Task GetPossibleInstructorsForCourseAsync_ReturnsEmptyDto_WhenCourseNotFound()
    {
        // Act
        var result = await _courseService.GetPossibleInstructorsForCourseAsync(999, TestContext.Current.CancellationToken);

        // Assert
        Assert.Empty(result.ExistingInstructors);
        Assert.Empty(result.OtherInstructors);
    }

    [Fact]
    public async Task GetPossibleInstructorsForCourseAsync_OnlyIncludesInstructorsFromSameTerm()
    {
        // Arrange
        _context.Courses.Add(new EffortCourse { Id = 1, TermCode = 202410, Crn = "12345", SubjCode = "DVM", CrseNumb = "443", SeqNumb = "001", Enrollment = 20, Units = 4, CustDept = "DVM" });

        _context.Persons.AddRange(
            new EffortPerson { PersonId = 100, TermCode = 202410, FirstName = "Jane", LastName = "Smith", EffortTitleCode = "PROF", EffortDept = "VME" },
            new EffortPerson { PersonId = 101, TermCode = 202310, FirstName = "Bob", LastName = "Brown", EffortTitleCode = "PROF", EffortDept = "DVM" }
        );
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var result = await _courseService.GetPossibleInstructorsForCourseAsync(1, TestContext.Current.CancellationToken);

        // Assert — person 101 is from a different term, should not appear
        Assert.Empty(result.ExistingInstructors);
        Assert.Single(result.OtherInstructors);
        Assert.Equal(100, result.OtherInstructors[0].PersonId);
    }

    #endregion

    #region IsVet4xxCourse Tests

    [Theory]
    [InlineData("VET", "410", true)]
    [InlineData("VET", "400", true)]
    [InlineData("VET", "499", true)]
    [InlineData("VET", "410A", true)]
    [InlineData("vet", "410", true)]
    [InlineData(" VET ", " 410 ", true)]
    [InlineData("VET", "40", false)]
    [InlineData("VET", "4000", false)]
    [InlineData("VET", "300", false)]
    [InlineData("VET", "500", false)]
    [InlineData("VME", "410", false)]
    [InlineData("DVM", "410", false)]
    [InlineData("", "410", false)]
    [InlineData("VET", "", false)]
    public void IsVet4xxCourse_ClassifiesCorrectly(string subjCode, string crseNumb, bool expected)
    {
        var result = _courseService.IsVet4xxCourse(subjCode, crseNumb);

        Assert.Equal(expected, result);
    }

    #endregion

    #region CheckImportConflictAsync Tests

    [Fact]
    public async Task CheckImportConflictAsync_ReturnsNone_WhenCrnNotInTerm()
    {
        _context.Courses.Add(new EffortCourse { Id = 1, TermCode = 202410, Crn = "99999", SubjCode = "VME", CrseNumb = "200", SeqNumb = "001", Enrollment = 10, Units = 4, CustDept = "VME" });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await _courseService.CheckImportConflictAsync(202410, "12345", 4, isVet4xx: false, TestContext.Current.CancellationToken);

        Assert.Equal(ImportConflict.None, result);
    }

    [Fact]
    public async Task CheckImportConflictAsync_ReturnsDuplicateSameUnits_WhenCrnAndUnitsMatch()
    {
        _context.Courses.Add(new EffortCourse { Id = 1, TermCode = 202410, Crn = "12345", SubjCode = "VME", CrseNumb = "200", SeqNumb = "001", Enrollment = 10, Units = 4, CustDept = "VME" });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await _courseService.CheckImportConflictAsync(202410, "12345", 4, isVet4xx: false, TestContext.Current.CancellationToken);

        Assert.Equal(ImportConflict.DuplicateSameUnits, result);
    }

    [Fact]
    public async Task CheckImportConflictAsync_ReturnsNone_WhenCrnMatchesButUnitsDiffer_NonVet4xx()
    {
        _context.Courses.Add(new EffortCourse { Id = 1, TermCode = 202410, Crn = "12345", SubjCode = "VME", CrseNumb = "200", SeqNumb = "001", Enrollment = 10, Units = 4, CustDept = "VME" });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await _courseService.CheckImportConflictAsync(202410, "12345", 2, isVet4xx: false, TestContext.Current.CancellationToken);

        Assert.Equal(ImportConflict.None, result);
    }

    [Fact]
    public async Task CheckImportConflictAsync_ReturnsHarvestBlocked_WhenVet4xxAndAnyExistingRow()
    {
        _context.Courses.Add(new EffortCourse { Id = 1, TermCode = 202410, Crn = "12345", SubjCode = "VET", CrseNumb = "410", SeqNumb = "001", Enrollment = 10, Units = 2, CustDept = "DVM" });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await _courseService.CheckImportConflictAsync(202410, "12345", 4, isVet4xx: true, TestContext.Current.CancellationToken);

        Assert.Equal(ImportConflict.HarvestBlocked, result);
    }

    [Fact]
    public async Task CheckImportConflictAsync_ReturnsHarvestBlocked_WhenVet4xxTakesPrecedenceOverDuplicateSameUnits()
    {
        _context.Courses.Add(new EffortCourse { Id = 1, TermCode = 202410, Crn = "12345", SubjCode = "VET", CrseNumb = "410", SeqNumb = "001", Enrollment = 10, Units = 4, CustDept = "DVM" });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await _courseService.CheckImportConflictAsync(202410, "12345", 4, isVet4xx: true, TestContext.Current.CancellationToken);

        Assert.Equal(ImportConflict.HarvestBlocked, result);
    }

    [Fact]
    public async Task CheckImportConflictAsync_TrimsCrnBeforeMatching()
    {
        _context.Courses.Add(new EffortCourse { Id = 1, TermCode = 202410, Crn = "12345", SubjCode = "VME", CrseNumb = "200", SeqNumb = "001", Enrollment = 10, Units = 4, CustDept = "VME" });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await _courseService.CheckImportConflictAsync(202410, "  12345  ", 4, isVet4xx: false, TestContext.Current.CancellationToken);

        Assert.Equal(ImportConflict.DuplicateSameUnits, result);
    }

    [Fact]
    public async Task CheckImportConflictAsync_IgnoresOtherTerms()
    {
        _context.Courses.Add(new EffortCourse { Id = 1, TermCode = 202310, Crn = "12345", SubjCode = "VET", CrseNumb = "410", SeqNumb = "001", Enrollment = 10, Units = 4, CustDept = "DVM" });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await _courseService.CheckImportConflictAsync(202410, "12345", 4, isVet4xx: true, TestContext.Current.CancellationToken);

        Assert.Equal(ImportConflict.None, result);
    }

    #endregion
}
