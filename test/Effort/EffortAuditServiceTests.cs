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

/// <summary>
/// Unit tests for EffortAuditService audit trail queries.
/// </summary>
public sealed class EffortAuditServiceTests : IDisposable
{
    private const int PersonId = 100;
    private const int OlderTerm = 202603;
    private const int LatestTerm = 202610;

    private readonly EffortDbContext _context;
    private readonly EffortAuditService _service;

    public EffortAuditServiceTests()
    {
        var options = new DbContextOptionsBuilder<EffortDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new EffortDbContext(options);
        _service = new EffortAuditService(
            _context,
            Substitute.For<IHttpContextAccessor>(),
            Substitute.For<IUserHelper>(),
            Substitute.For<ILogger<EffortAuditService>>());
    }

    public void Dispose()
    {
        _context.Dispose();
    }

    [Theory]
    [InlineData(OlderTerm, OlderTerm)]
    [InlineData(null, LatestTerm)]
    public async Task GetAuditEntriesAsync_PersonEntry_ShowsOwnTermOrLatestWhenMissing(int? auditTerm, int expectedTerm)
    {
        var ct = TestContext.Current.CancellationToken;
        _context.Persons.AddRange(
            new EffortPerson { PersonId = PersonId, TermCode = OlderTerm, FirstName = "Pat", LastName = "Doe" },
            new EffortPerson { PersonId = PersonId, TermCode = LatestTerm, FirstName = "Pat", LastName = "Doe" });
        _context.Audits.Add(new Audit
        {
            TableName = EffortAuditTables.Persons,
            RecordId = PersonId,
            TermCode = auditTerm,
            Action = EffortAuditActions.VerifyEmail,
            ChangedDate = DateTime.Now
        });
        await _context.SaveChangesAsync(ct);

        var rows = await _service.GetAuditEntriesAsync(new EffortAuditFilter(), 1, 25, null, true, ct);

        var row = Assert.Single(rows);
        Assert.Equal(expectedTerm, row.TermCode);
        Assert.Equal("Doe, Pat", row.InstructorName);
    }
}
