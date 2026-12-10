using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Viper.Areas.Effort;
using Viper.Areas.Effort.Constants;
using Viper.Areas.Effort.Models.DTOs.Requests;
using Viper.Areas.Effort.Models.Entities;
using Viper.Areas.Effort.Services;

namespace Viper.test.Effort;

public sealed class EffortAuditServiceTests : IDisposable
{
    private readonly EffortDbContext _context;
    private readonly EffortAuditService _service;

    public EffortAuditServiceTests()
    {
        _context = new EffortDbContext(new DbContextOptionsBuilder<EffortDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);
        _service = new EffortAuditService(_context, Substitute.For<IHttpContextAccessor>(),
            Substitute.For<IUserHelper>(), Substitute.For<ILogger<EffortAuditService>>());
    }

    public void Dispose() => _context.Dispose();

    [Fact]
    public async Task GetAuditEntriesAsync_ResolvesInstructorAndCourse_ForDeletedRecord()
    {
        _context.Persons.Add(new EffortPerson { PersonId = 100, TermCode = 202410, FirstName = "Crystal", LastName = "Rogers" });
        _context.Audits.Add(new Audit
        {
            Id = 1,
            TableName = EffortAuditTables.Records,
            RecordId = 999,
            TermCode = 202410,
            Action = EffortAuditActions.DeleteEffort,
            ChangedDate = DateTime.Now,
            Changes = """{"PersonId":{"OldValue":"100","NewValue":null},"Course":{"OldValue":"NPB 123-A01","NewValue":null}}"""
        });
        // An earlier edit stores no PersonId, so it takes the instructor from the delete audit
        _context.Audits.Add(new Audit
        {
            Id = 2,
            TableName = EffortAuditTables.Records,
            RecordId = 999,
            TermCode = 202410,
            Action = EffortAuditActions.UpdateEffort,
            ChangedDate = DateTime.Now.AddDays(-1),
            Changes = """{"Hours":{"OldValue":"8","NewValue":"10"}}"""
        });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var rows = await _service.GetAuditEntriesAsync(new EffortAuditFilter(), 1, 50, null, true,
            TestContext.Current.CancellationToken);

        Assert.Equal(2, rows.Count);
        Assert.All(rows, row => Assert.Equal((100, "Rogers, Crystal", "NPB 123-A01"), (row.InstructorPersonId, row.InstructorName, row.CourseCode)));
    }

    [Fact]
    public async Task GetAuditEntriesAsync_ResolvesCourse_ForDeletedCourse()
    {
        _context.Audits.Add(new Audit
        {
            Id = 1,
            TableName = EffortAuditTables.Courses,
            RecordId = 999,
            TermCode = 202410,
            Action = EffortAuditActions.DeleteCourse,
            ChangedDate = DateTime.Now,
            Changes = """{"Crn":{"OldValue":"38591","NewValue":null},"SubjCode":{"OldValue":"NPB","NewValue":null},"CrseNumb":{"OldValue":"123  ","NewValue":null},"SeqNumb":{"OldValue":"A03","NewValue":null}}"""
        });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var row = Assert.Single(await _service.GetAuditEntriesAsync(new EffortAuditFilter(), 1, 50, null, true,
            TestContext.Current.CancellationToken));

        Assert.Equal("38591", row.Crn);
        Assert.Equal("NPB 123-A03", row.CourseCode);
    }

    [Fact]
    public async Task GetAuditEntriesAsync_ResolvesCourse_ForDeletedHarvestedCourse()
    {
        _context.Audits.Add(new Audit
        {
            Id = 1,
            TableName = EffortAuditTables.Courses,
            RecordId = 999,
            TermCode = 202410,
            Action = EffortAuditActions.HarvestCreateCourse,
            ChangedDate = DateTime.Now,
            Changes = """{"CourseId":{"OldValue":null,"NewValue":"999"},"Course":{"OldValue":null,"NewValue":"NPB 123"},"CRN":{"OldValue":null,"NewValue":"38591"}}"""
        });
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var row = Assert.Single(await _service.GetAuditEntriesAsync(new EffortAuditFilter(), 1, 50, null, true,
            TestContext.Current.CancellationToken));

        Assert.Equal("38591", row.Crn);
        Assert.Equal("NPB 123", row.CourseCode);
    }
}
