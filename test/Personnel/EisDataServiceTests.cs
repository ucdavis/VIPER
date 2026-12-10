using Microsoft.EntityFrameworkCore;
using MockQueryable.NSubstitute;
using NSubstitute;
using Viper.Areas.Personnel;
using Viper.Areas.Personnel.Models.Eis;
using Viper.Areas.Personnel.Services;
using Viper.Classes.SQLContext;
using Viper.Models.PPS;

namespace Viper.test.Personnel;

/// <summary>
/// The MyInfoVault procedures are read by column name. A null value reads as null, but a column
/// the procedure no longer returns fails clearly instead of showing blank data.
/// </summary>
public sealed class EisDataServiceTests
{
    [Fact]
    public void Field_ReadsAColumnIgnoringCaseAndKeepsNulls()
    {
        var row = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
        {
            ["Location"] = "Davis, CA",
            ["EndDate"] = null,
        };

        Assert.Equal("Davis, CA", EisDataService.Field(row, "location"));
        Assert.Null(EisDataService.Field(row, "EndDate"));
    }

    [Fact]
    public void Field_FailsWhenTheColumnIsMissing()
    {
        var row = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase) { ["Degree"] = "DVM" };

        var error = Assert.Throws<InvalidOperationException>(() => EisDataService.Field(row, "Institution"));
        Assert.Contains("Institution", error.Message, StringComparison.Ordinal);
    }
}

/// <summary>
/// GetJobsAsync, GetRateCodesAsync and GetStipendsAsync read PPS views through PPSContext's own
/// mapped entities rather than raw SQL; vw_PersonJobPosition and the other views are keyless, so
/// the in-memory provider can't seed them and their DbSets are substituted directly instead.
/// </summary>
public sealed class EisDataServicePpsTests : IDisposable
{
    private const string EmployeeId = "10000001";

    private readonly AcademicPersonnelContext _context;
    private readonly AAUDContext _aaudContext;
    private readonly MPVoteContext _mpVoteContext;
    private readonly PPSContext _ppsContext;
    private readonly EisDataService _service;

    public EisDataServicePpsTests()
    {
        _context = new AcademicPersonnelContext(InMemoryOptions<AcademicPersonnelContext>());
        _aaudContext = new AAUDContext(InMemoryOptions<AAUDContext>());
        _mpVoteContext = new MPVoteContext(InMemoryOptions<MPVoteContext>());
        _ppsContext = Substitute.ForPartsOf<PPSContext>(InMemoryOptions<PPSContext>());
        _service = new EisDataService(_context, _aaudContext, _mpVoteContext, _ppsContext);
    }

    public void Dispose()
    {
        _context.Dispose();
        _aaudContext.Dispose();
        _mpVoteContext.Dispose();
        _ppsContext.Dispose();
    }

    private static DbContextOptions<T> InMemoryOptions<T>() where T : DbContext
    {
        return new DbContextOptionsBuilder<T>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
    }

    private void SetJobs(params VwPersonJobPosition[] jobs)
    {
        var jobSet = jobs.ToList().BuildMockDbSet();
        _ppsContext.VwPersonJobPositions.Returns(jobSet);
    }

    private void SetCompensation(params PsCompensationV[] rows)
    {
        var compensationSet = rows.ToList().BuildMockDbSet();
        _ppsContext.PsCompensationVs.Returns(compensationSet);
    }

    private void SetStipends(params VwStipend[] rows)
    {
        var stipendSet = rows.ToList().BuildMockDbSet();
        _ppsContext.VwStipends.Returns(stipendSet);
    }

    private static VwPersonJobPosition Job(
        string emplid = EmployeeId,
        string jobcode = " V1234 ",
        string jobgroup = " 10 ",
        DateTime? effdt = null,
        DateTime? expectedEndDate = null,
        decimal annualRt = 50000m,
        int effDateActive = 1,
        decimal emplRcd = 0,
        decimal effseq = 0)
    {
        return new VwPersonJobPosition
        {
            Emplid = emplid,
            Jobcode = jobcode,
            Jobgroup = jobgroup,
            Effdt = effdt ?? DateTime.Now.AddYears(-1),
            ExpectedEndDate = expectedEndDate,
            AnnualRt = annualRt,
            EffDateActive = effDateActive,
            EmplRcd = emplRcd,
            Effseq = effseq,
            JobcodeDesc = "Lecturer",
            Name = "",
            LastName = "",
            FirstName = "",
            JobcodeShortDesc = "",
            JobgroupDesc = "",
            FlsaStatus = "",
            JobcodeUnionCode = "",
            DeptCd = "",
            DeptDesc = "",
            DeptShortDesc = "",
            SubDivCd = "",
            SubDivDesc = "",
            JobStatusDesc = "",
            JobStatus1 = "",
        };
    }

    [Fact]
    public async Task GetJobsAsync_ComputesCurrentPaidAndActiveFromTheJobRow()
    {
        SetJobs(Job(
            jobcode: " V1234 ",
            jobgroup: " 10 ",
            effdt: DateTime.Now.AddDays(-1),
            expectedEndDate: DateTime.Now.AddDays(1),
            annualRt: 50000m,
            effDateActive: 1));

        IReadOnlyList<EisJobRow> jobs = await _service.GetJobsAsync(EmployeeId, CancellationToken.None);

        EisJobRow job = Assert.Single(jobs);
        Assert.Equal("V1234", job.JobCode);
        Assert.Equal("10", job.JobGroup);
        Assert.True(job.IsCurrent);
        Assert.True(job.IsPaid);
        Assert.False(job.IsWithoutSalary);
        Assert.True(job.IsActive);
        Assert.Equal("Lecturer", job.Description);
    }

    [Fact]
    public async Task GetJobsAsync_AJobEndedInThePastIsNotCurrent()
    {
        SetJobs(Job(effdt: DateTime.Now.AddYears(-2), expectedEndDate: DateTime.Now.AddDays(-1)));

        EisJobRow job = Assert.Single(await _service.GetJobsAsync(EmployeeId, CancellationToken.None));

        Assert.False(job.IsCurrent);
    }

    [Fact]
    public async Task GetJobsAsync_AZeroAnnualRateIsWithoutSalaryNotPaid()
    {
        SetJobs(Job(annualRt: 0m));

        EisJobRow job = Assert.Single(await _service.GetJobsAsync(EmployeeId, CancellationToken.None));

        Assert.False(job.IsPaid);
        Assert.True(job.IsWithoutSalary);
    }

    [Fact]
    public async Task GetJobsAsync_OnlyReturnsTheRequestedEmployeesJobs()
    {
        SetJobs(Job(emplid: EmployeeId), Job(emplid: "99999999"));

        IReadOnlyList<EisJobRow> jobs = await _service.GetJobsAsync(EmployeeId, CancellationToken.None);

        Assert.Single(jobs);
    }

    private static PsCompensationV Compensation(decimal emplRcd, DateTime effdt, decimal effseq, string? rateCode)
    {
        return new PsCompensationV
        {
            Emplid = EmployeeId,
            EmplRcd = emplRcd,
            Effdt = effdt,
            Effseq = effseq,
            CompRatecd = rateCode!,
            CompFrequency = "",
            CurrencyCd = "",
            ManualSw = "",
            RateCodeGroup = "",
            FteIndicator = "",
            CmpSrcInd = "",
            DmlInd = "",
        };
    }

    [Fact]
    public async Task GetRateCodesAsync_JoinsCompensationOnEmployeeRecordDateAndSequence()
    {
        DateTime effdt = DateTime.Today;
        SetJobs(Job(emplRcd: 1, effseq: 2, effDateActive: 1, effdt: effdt));
        SetCompensation(
            Compensation(emplRcd: 1, effdt: effdt, effseq: 2, rateCode: " UCOFF1 "),
            // Same employee, but a different effective sequence - not this job's compensation row.
            Compensation(emplRcd: 1, effdt: effdt, effseq: 3, rateCode: "UCABVE"));

        IReadOnlyList<string> rateCodes = await _service.GetRateCodesAsync(EmployeeId, CancellationToken.None);

        Assert.Equal(["UCOFF1"], rateCodes);
    }

    [Fact]
    public async Task GetRateCodesAsync_ExcludesJobsThatAreNotEffDateActive()
    {
        DateTime effdt = DateTime.Today;
        SetJobs(Job(emplRcd: 1, effseq: 2, effDateActive: 0, effdt: effdt));
        SetCompensation(Compensation(emplRcd: 1, effdt: effdt, effseq: 2, rateCode: "UCOFF1"));

        IReadOnlyList<string> rateCodes = await _service.GetRateCodesAsync(EmployeeId, CancellationToken.None);

        Assert.Empty(rateCodes);
    }

    [Fact]
    public async Task GetStipendsAsync_MapsAndOrdersByEffectiveDate()
    {
        SetStipends(
            new VwStipend
            {
                Emplid = EmployeeId,
                Effdt = new DateTime(2024, 6, 1, 0, 0, 0, DateTimeKind.Local),
                EarningsEndDt = new DateTime(2024, 6, 30, 0, 0, 0, DateTimeKind.Local),
                Erncd = "STI",
                OthPay = 500m,
                AddlPayFrequency = "M",
                Deptid = "",
                Jobcode = "",
                PositionNbr = "",
                PayPeriod1 = "",
                PayPeriod2 = "",
                PayPeriod3 = "",
                PayPeriod4 = "",
                PayPeriod5 = "",
                FirstName = "",
                LastName = "",
                NameDisplay = "",
                Name = "",
            },
            new VwStipend
            {
                Emplid = EmployeeId,
                Effdt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Local),
                EarningsEndDt = new DateTime(2024, 1, 31, 0, 0, 0, DateTimeKind.Local),
                Erncd = "STI",
                OthPay = 250m,
                AddlPayFrequency = "M",
                Deptid = "",
                Jobcode = "",
                PositionNbr = "",
                PayPeriod1 = "",
                PayPeriod2 = "",
                PayPeriod3 = "",
                PayPeriod4 = "",
                PayPeriod5 = "",
                FirstName = "",
                LastName = "",
                NameDisplay = "",
                Name = "",
            });

        IReadOnlyList<EisStipendRow> stipends = await _service.GetStipendsAsync(EmployeeId, CancellationToken.None);

        Assert.Equal(
            [new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Local), new DateTime(2024, 6, 1, 0, 0, 0, DateTimeKind.Local)],
            stipends.Select(s => s.EffectiveDate));
        Assert.Equal(250m, stipends[0].Pay);
        Assert.Equal("M", stipends[0].PayFrequency);
    }
}
