using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Viper.Areas.Effort.Constants;
using Viper.Areas.Effort.Exceptions;
using Viper.Areas.Effort.Models;
using Viper.Areas.Effort.Models.DTOs.Requests;
using Viper.Areas.Effort.Models.DTOs.Responses;
using Viper.Areas.Effort.Models.Entities;
using Viper.Classes.SQLContext;
using Viper.Classes.Utilities;
using Viper.Models.AAUD;

namespace Viper.Areas.Effort.Services;

/// <summary>
/// Service for instructor-related operations in the Effort system.
/// </summary>
public class InstructorService : IInstructorService
{
    private readonly EffortDbContext _context;
    private readonly VIPERContext _viperContext;
    private readonly AAUDContext _aaudContext;
    private readonly PPSContext _ppsContext;
    private readonly DictionaryContext _dictionaryContext;
    private readonly IEffortAuditService _auditService;
    private readonly ICourseClassificationService _classificationService;
    private readonly ILogger<InstructorService> _logger;
    private readonly IMemoryCache _cache;
    private readonly IRCourseService _rCourseService;
    private readonly IUserHelper _userHelper;
    private readonly EffortSettings _settings;

    private const string TitleCacheKey = "effort_title_lookup";
    private const string DeptSimpleNameCacheKey = "effort_dept_simple_name_lookup";
    private const string ExcludedTitleCodesCacheKey = "effort_excluded_title_codes";

    /// <summary>
    /// Valid academic department codes.
    /// </summary>
    private static readonly List<DepartmentDto> Departments = new()
    {
        // Academic Departments
        new() { Code = "APC", Name = "Anatomy, Physiology & Cell Biology", Group = "Academic" },
        new() { Code = "PHR", Name = "Pathology, Microbiology & Immunology", Group = "Academic" },
        new() { Code = "PMI", Name = "Population Health & Reproduction", Group = "Academic" },
        new() { Code = "VMB", Name = "Molecular Biosciences", Group = "Academic" },
        new() { Code = "VME", Name = "Medicine & Epidemiology", Group = "Academic" },
        new() { Code = "VSR", Name = "Surgical & Radiological Sciences", Group = "Academic" },
        // Centers
        new() { Code = "WHC", Name = "Wildlife Health Center", Group = "Centers" },
        new() { Code = "OHI", Name = "One Health Institute", Group = "Centers" },
        new() { Code = "CCM", Name = "Center for Companion Animal Health", Group = "Centers" },
        new() { Code = "WIFSS", Name = "Western Institute for Food Safety", Group = "Centers" },
        new() { Code = "VGL", Name = "Veterinary Genetics Laboratory", Group = "Centers" },
        // Other
        new() { Code = "OTH", Name = "Other", Group = "Other" },
        new() { Code = "UNK", Name = "Unknown", Group = "Other" },
    };

    /// <summary>
    /// Academic department codes (priority for department assignment).
    /// </summary>
    private static readonly HashSet<string> AcademicDepts = new(StringComparer.OrdinalIgnoreCase)
    {
        "APC", "PHR", "PMI", "VMB", "VME", "VSR"
    };

    /// <summary>
    /// Merit-eligible job groups matching effort.fn_qualified_job_groups().
    /// These are unconditionally eligible for Merit & Promotion reports.
    /// Conditional groups (124 with title 001898, S56 with title 001067) are handled in ApplyMeritJobGroupFilter.
    /// </summary>
    private static readonly HashSet<string> MeritJobGroups = ["010", "011", "114", "311", "317", "335", "341"];

    public InstructorService(
        EffortDbContext context,
        VIPERContext viperContext,
        AAUDContext aaudContext,
        PPSContext ppsContext,
        DictionaryContext dictionaryContext,
        IEffortAuditService auditService,
        ICourseClassificationService classificationService,
        ILogger<InstructorService> logger,
        IMemoryCache cache,
        IRCourseService rCourseService,
        IUserHelper userHelper,
        IOptions<EffortSettings> settings)
    {
        _context = context;
        _viperContext = viperContext;
        _aaudContext = aaudContext;
        _ppsContext = ppsContext;
        _dictionaryContext = dictionaryContext;
        _auditService = auditService;
        _classificationService = classificationService;
        _logger = logger;
        _cache = cache;
        _rCourseService = rCourseService;
        _userHelper = userHelper;
        _settings = settings.Value;
    }

    public async Task<List<PersonDto>> GetInstructorsAsync(int termCode, string? department = null, bool meritOnly = false, CancellationToken ct = default)
    {
        var baseQuery = _context.Persons
            .AsNoTracking();

        // termCode == 0 means all terms (used by Multi-Year report, matching legacy behavior)
        if (termCode > 0)
        {
            baseQuery = baseQuery.Where(p => p.TermCode == termCode);
        }

        if (!string.IsNullOrWhiteSpace(department))
        {
            baseQuery = baseQuery.Where(p => p.EffortDept == department);
        }

        if (meritOnly)
        {
            baseQuery = ApplyMeritJobGroupFilter(baseQuery);
        }

        // All-terms mode: deduplicate to one record per person (most recent term wins)
        if (termCode == 0)
        {
            var allPersons = await DeduplicateToLatestTermAsync(baseQuery, ct);
            return EffortMapper.ToPersonDtos(allPersons);
        }

        var dtos = await QueryInstructorsWithSenderNamesAsync(baseQuery, ct);

        await Task.WhenAll(
            EnrichWithTitlesAsync(dtos, ct),
            EnrichWithRecordCountsAsync(dtos, termCode, ct));

        // Enrich with percentage assignment summaries
        await EnrichWithPercentageSummariesAsync(dtos, termCode, ct);

        return dtos;
    }

    public async Task<List<PersonDto>> GetInstructorsByDepartmentsAsync(int termCode, IReadOnlyList<string> departments, bool meritOnly = false, CancellationToken ct = default)
    {
        if (departments.Count == 0)
        {
            return [];
        }

        var baseQuery = _context.Persons
            .AsNoTracking()
            .Where(p => departments.Contains(p.EffortDept));

        if (termCode > 0)
        {
            baseQuery = baseQuery.Where(p => p.TermCode == termCode);
        }

        if (meritOnly)
        {
            baseQuery = ApplyMeritJobGroupFilter(baseQuery);
        }

        // All-terms mode: return deduplicated name list only
        if (termCode == 0)
        {
            var allPersons = await DeduplicateToLatestTermAsync(baseQuery, ct);
            return EffortMapper.ToPersonDtos(allPersons);
        }

        var dtos = await QueryInstructorsWithSenderNamesAsync(baseQuery, ct);

        await Task.WhenAll(
            EnrichWithTitlesAsync(dtos, ct),
            EnrichWithRecordCountsAsync(dtos, termCode, ct));

        // Enrich with percentage assignment summaries
        await EnrichWithPercentageSummariesAsync(dtos, termCode, ct);

        return dtos;
    }

    /// <summary>
    /// Filter to merit-eligible job groups, matching effort.fn_qualified_job_groups().
    /// </summary>
    private static IQueryable<EffortPerson> ApplyMeritJobGroupFilter(IQueryable<EffortPerson> query)
    {
        // Unconditional groups + conditional groups with specific EffortTitleCode.
        // The RIGHT('000000' + EffortTitleCode, 6) padding from the SQL function is replicated
        // via string concatenation + Substring, which EF translates to SQL RIGHT().
        // Project padded title once, filter, then project back to entity.
        return query
            .Where(p => p.JobGroupId != null)
            .Select(p => new
            {
                Person = p,
                PaddedTitle = ("000000" + p.EffortTitleCode).Substring(("000000" + p.EffortTitleCode).Length - 6)
            })
            .Where(x =>
                MeritJobGroups.Contains(x.Person.JobGroupId!)
                || (x.Person.JobGroupId == "124" && x.PaddedTitle == "001898")
                || (x.Person.JobGroupId == "S56" && x.PaddedTitle == "001067"))
            .Select(x => x.Person);
    }

    /// <summary>
    /// Deduplicate to one record per person, keeping the most recent term.
    /// Uses GroupBy to compute max TermCode per person, then joins back — avoids a correlated subquery.
    /// </summary>
    private static async Task<List<EffortPerson>> DeduplicateToLatestTermAsync(
        IQueryable<EffortPerson> baseQuery, CancellationToken ct)
    {
        var latestTermPerPerson = baseQuery
            .GroupBy(p => p.PersonId)
            .Select(g => new { PersonId = g.Key, MaxTermCode = g.Max(p => p.TermCode) });

        return await baseQuery
            .Join(latestTermPerPerson,
                p => new { p.PersonId, p.TermCode },
                lt => new { lt.PersonId, TermCode = lt.MaxTermCode },
                (p, _) => p)
            .Include(p => p.ViperPerson)
            .OrderBy(p => p.LastName).ThenBy(p => p.FirstName)
            .ToListAsync(ct);
    }

    public async Task<PersonDto?> GetInstructorAsync(int personId, int termCode, CancellationToken ct = default)
    {
        var baseQuery = _context.Persons
            .AsNoTracking()
            .Where(p => p.PersonId == personId && p.TermCode == termCode);

        var dtos = await QueryInstructorsWithSenderNamesAsync(baseQuery, ct, applyOrdering: false);
        if (dtos.Count == 0) return null;

        var dto = dtos[0];
        await EnrichWithTitlesAsync([dto], ct);
        await EnrichWithRecordCountsAsync([dto], termCode, ct);
        await EnrichWithPercentageSummariesAsync([dto], termCode, ct);
        return dto;
    }

    /// <summary>
    /// Executes instructor query with navigation properties to resolve LastEmailedBy sender names and MailId.
    /// </summary>
    private static async Task<List<PersonDto>> QueryInstructorsWithSenderNamesAsync(
        IQueryable<EffortPerson> baseQuery,
        CancellationToken ct,
        bool applyOrdering = true)
    {
        IQueryable<EffortPerson> query = baseQuery
            .Include(p => p.ViperPerson)
            .Include(p => p.LastEmailedByPerson);

        if (applyOrdering)
        {
            query = query.OrderBy(p => p.LastName).ThenBy(p => p.FirstName);
        }

        var instructors = await query.ToListAsync(ct);
        var dtos = EffortMapper.ToPersonDtos(instructors);

        for (int i = 0; i < dtos.Count; i++)
        {
            var person = instructors[i];
            var dto = dtos[i];
            if (person.LastEmailedByPerson != null)
            {
                dto.LastEmailedBy = person.LastEmailedByPerson.FirstName + " " + person.LastEmailedByPerson.LastName;
            }
            dto.MailId = person.ViperPerson?.MailId;
        }

        return dtos;
    }

    public async Task<List<AaudPersonDto>> SearchPossibleInstructorsAsync(int termCode, string? searchTerm = null, CancellationToken ct = default)
    {
        // Enforce minimum search length server-side to prevent employee enumeration
        if (string.IsNullOrWhiteSpace(searchTerm) || searchTerm.Trim().Length < 2)
        {
            return [];
        }

        // Get person IDs already in effort for this term
        var existingPersonIds = await _context.Persons
            .AsNoTracking()
            .Where(p => p.TermCode == termCode)
            .Select(p => p.PersonId)
            .ToListAsync(ct);

        // Search VIPER.users.Person for current employees not in effort
        var query = _viperContext.People
            .AsNoTracking()
            .Where(p => p.CurrentEmployee && !EF.Parameter(existingPersonIds).Contains(p.PersonId));

        var term = searchTerm.Trim().ToLower();
        query = query.Where(p =>
            p.LastName.ToLower().Contains(term) ||
            p.FirstName.ToLower().Contains(term) ||
            p.FullName.ToLower().Contains(term));

        var people = await query
            .OrderBy(p => p.LastName)
            .ThenBy(p => p.FirstName)
            .Take(50) // Limit results for performance
            .ToListAsync(ct);

        // Filter logic: Find people who have an AAUD person record for the requested term
        // and have an associated employee record (via pKey). The term filter applies only to
        // the person table - the ids and employees tables are joined by pKey without term filtering.
        // This ensures we find instructors who are active employees with a current-term person record.
        var mothraIds = people.Select(p => p.MothraId).Where(m => !string.IsNullOrEmpty(m)).ToList();
        var termCodeStr = termCode.ToString();

        if (mothraIds.Count == 0)
        {
            return [];
        }

        // Get AAUD person records for the term, joined to ids for MothraId mapping.
        // Only the person table is filtered by term; ids is joined by pKey only.
        var personWithIds = await _aaudContext.People
            .AsNoTracking()
            .Where(p => p.PersonTermCode == termCodeStr)
            .Join(
                _aaudContext.Ids.Where(i => i.IdsMothraid != null && EF.Parameter(mothraIds).Contains(i.IdsMothraid)),
                person => person.PersonPKey,
                ids => ids.IdsPKey,
                (person, ids) => new { person.PersonPKey, ids.IdsMothraid })
            .ToListAsync(ct);

        // Build MothraId -> pKey mapping from people who have a person record for the term
        var mothraIdToPKey = personWithIds
            .Where(x => x.IdsMothraid != null)
            .GroupBy(x => x.IdsMothraid!, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.OrderBy(x => x.PersonPKey).First().PersonPKey, StringComparer.OrdinalIgnoreCase);

        var pKeys = mothraIdToPKey.Values.Distinct().ToList();

        // Get employees by pKey (not filtered by term - confirms they have an employee record)
        var employees = await _aaudContext.Employees
            .AsNoTracking()
            .Where(e => EF.Parameter(pKeys).Contains(e.EmpPKey))
            .ToListAsync(ct);

        var employeeDict = employees.ToDictionary(e => e.EmpPKey, StringComparer.OrdinalIgnoreCase);

        // Get title lookup for human-readable title names
        var titleLookup = await GetTitleLookupAsync(ct);

        // Get department simple name lookup (raw code like "072030" -> simple name like "VME")
        var deptSimpleNameLookup = await GetDepartmentSimpleNameLookupAsync(ct);

        // Build simple department code -> display name lookup (e.g., "VME" -> "Medicine & Epidemiology")
        var deptDisplayNameLookup = Departments.ToDictionary(d => d.Code, d => d.Name, StringComparer.OrdinalIgnoreCase);

        // Batch-fetch job departments for all people
        var validMothraIds = mothraIds.Where(m => !string.IsNullOrEmpty(m)).ToList();
        var jobDeptsByMothraId = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        if (validMothraIds.Count > 0)
        {
            var jobData = await _aaudContext.Jobs
                .AsNoTracking()
                .Where(job => job.JobTermCode == termCodeStr)
                .Join(
                    _aaudContext.Ids.Where(i => i.IdsTermCode == termCodeStr && i.IdsMothraid != null && EF.Parameter(validMothraIds).Contains(i.IdsMothraid)),
                    job => job.JobPKey,
                    ids => ids.IdsPKey,
                    (job, ids) => new { ids.IdsMothraid, job.JobDepartmentCode })
                .ToListAsync(ct);

            jobDeptsByMothraId = jobData
                .Where(item => item.IdsMothraid != null)
                .GroupBy(item => item.IdsMothraid!, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(
                    g => g.Key,
                    g => g.Select(item => item.JobDepartmentCode).ToList(),
                    StringComparer.OrdinalIgnoreCase);
        }

        // Only include people who have: (1) an AAUD.person record for the term,
        // and (2) an AAUD.employees record (confirming they are an employee).
        return people
            .Where(p => mothraIdToPKey.TryGetValue(p.MothraId, out var pKey) &&
                        employeeDict.ContainsKey(pKey))
            .Select(p =>
            {
                var pKey = mothraIdToPKey[p.MothraId];
                var emp = employeeDict[pKey];

                var deptCode = DetermineDepartmentFromJobs(p.MothraId, emp, jobDeptsByMothraId, deptSimpleNameLookup);
                var titleCode = emp.EmpEffortTitleCode?.Trim() ?? emp.EmpTeachingTitleCode?.Trim();

                // Look up human-readable names
                string? deptName = null;
                if (deptCode != null && deptDisplayNameLookup.TryGetValue(deptCode, out var name))
                {
                    deptName = name;
                }

                string? title = null;
                if (titleCode != null && titleLookup != null)
                {
                    var paddedCode = titleCode.PadLeft(6, '0');
                    titleLookup.TryGetValue(paddedCode, out title);
                }

                return new AaudPersonDto
                {
                    PersonId = p.PersonId,
                    FirstName = p.FirstName,
                    LastName = p.LastName,
                    MiddleInitial = p.MiddleName?.Length > 0 ? p.MiddleName.Substring(0, 1) : null,
                    EffortDept = deptCode,
                    DeptName = deptName,
                    TitleCode = titleCode,
                    Title = title,
                    JobGroupId = null // Job group would need additional lookup if required
                };
            })
            .ToList();
    }

    public async Task<PersonDto> CreateInstructorAsync(CreateInstructorRequest request, CancellationToken ct = default)
    {
        // Check if instructor already exists for this term
        if (await InstructorExistsAsync(request.PersonId, request.TermCode, ct))
        {
            throw new InstructorAlreadyExistsException(request.PersonId, request.TermCode);
        }

        // Look up person from VIPER.users.Person
        var person = await _viperContext.People
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.PersonId == request.PersonId, ct);

        if (person == null)
        {
            throw new InvalidOperationException($"Person with PersonId {request.PersonId} not found");
        }

        // Look up employee info from AAUD through Ids table (MothraId -> pKey -> Employee)
        var termCodeStr = request.TermCode.ToString();
        Id? idsRecord = null;
        if (!string.IsNullOrEmpty(person.MothraId))
        {
            idsRecord = await _aaudContext.Ids
                .AsNoTracking()
                .FirstOrDefaultAsync(i => i.IdsTermCode == termCodeStr && i.IdsMothraid == person.MothraId, ct);
        }

        Employee? employee = null;
        if (idsRecord != null)
        {
            employee = await _aaudContext.Employees
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.EmpTermCode == termCodeStr && e.EmpPKey == idsRecord.IdsPKey, ct);
        }

        // Get department simple name lookup to convert raw codes to simple names
        var deptSimpleNameLookup = await GetDepartmentSimpleNameLookupAsync(ct);
        var dept = await DetermineDepartmentAsync(person.MothraId, request.TermCode, employee, deptSimpleNameLookup, ct) ?? "UNK";
        var titleCode = employee?.EmpEffortTitleCode?.Trim() ?? employee?.EmpTeachingTitleCode?.Trim() ?? "";

        string? jobGroupId = null;
        if (!string.IsNullOrEmpty(titleCode))
        {
            var titleCodes = await GetTitleCodesAsync(ct);
            jobGroupId = titleCodes.FirstOrDefault(t => string.Equals(t.Code, titleCode, StringComparison.OrdinalIgnoreCase))?.JobGroupId;
        }

        var instructor = new EffortPerson
        {
            PersonId = request.PersonId,
            TermCode = request.TermCode,
            FirstName = person.FirstName,
            LastName = person.LastName,
            MiddleInitial = person.MiddleName?.Length > 0 ? person.MiddleName.Substring(0, 1) : null,
            EffortDept = dept,
            EffortTitleCode = titleCode,
            JobGroupId = jobGroupId,
            PercentAdmin = 0,
            PercentClinical = null,
            VolunteerWos = 0, // reports filter VolunteerWos = 0, so NULL hides the instructor
            ReportUnit = !string.IsNullOrEmpty(person.MothraId)
                && await HasCahfsAppointmentAsync(person.MothraId, request.TermCode, ct)
                ? EffortConstants.CahfsReportUnit
                : null,
            Title = null,
            AdminUnit = null,
            EffortVerified = null
        };

        await using var transaction = await _context.Database.BeginTransactionAsync(ct);

        _context.Persons.Add(instructor);
        await _context.SaveChangesAsync(ct);

        _auditService.AddPersonChangeAudit(request.PersonId, request.TermCode, EffortAuditActions.CreatePerson,
            null,
            new
            {
                instructor.PersonId,
                instructor.FirstName,
                instructor.LastName,
                instructor.EffortDept,
                instructor.EffortTitleCode,
                instructor.ReportUnit
            });
        await _context.SaveChangesAsync(ct);

        if (_settings.AutoCreateGenericRCourse)
        {
            await _rCourseService.CreateRCourseEffortRecordAsync(request.PersonId, request.TermCode,
                _userHelper.GetCurrentUser()?.AaudUserId ?? 0, RCourseCreationContext.InstructorAdded, ct);
        }

        await transaction.CommitAsync(ct);

        _logger.LogInformation("Created instructor: {PersonId} ({LastName}, {FirstName}) for term {TermCode}",
            instructor.PersonId, LogSanitizer.SanitizeString(instructor.LastName), LogSanitizer.SanitizeString(instructor.FirstName), instructor.TermCode);

        return EffortMapper.ToPersonDto(instructor);
    }

    public async Task<PersonDto?> UpdateInstructorAsync(int personId, int termCode, UpdateInstructorRequest request, CancellationToken ct = default)
    {
        var instructor = await _context.Persons.FirstOrDefaultAsync(p => p.PersonId == personId && p.TermCode == termCode, ct);
        if (instructor == null)
        {
            return null;
        }

        // Validate department - allow known departments or keeping the current one (legacy data may have non-standard departments)
        var isCurrentDept = string.Equals(instructor.EffortDept, request.EffortDept, StringComparison.OrdinalIgnoreCase);
        if (!isCurrentDept && !IsValidDepartment(request.EffortDept))
        {
            throw new ArgumentException($"Invalid department: {request.EffortDept}");
        }

        var oldValues = new
        {
            instructor.EffortDept,
            instructor.EffortTitleCode,
            instructor.JobGroupId,
            instructor.ReportUnit,
            instructor.VolunteerWos
        };

        instructor.EffortDept = request.EffortDept.ToUpperInvariant();
        instructor.EffortTitleCode = request.EffortTitleCode?.Trim() ?? "";
        instructor.JobGroupId = request.JobGroupId?.Trim();
        instructor.ReportUnit = request.ReportUnits != null && request.ReportUnits.Count > 0
            ? string.Join(",", request.ReportUnits)
            : null;
        instructor.VolunteerWos = request.VolunteerWos ? (byte)1 : (byte)0;

        await using var transaction = await _context.Database.BeginTransactionAsync(ct);

        _auditService.AddPersonChangeAudit(personId, termCode, EffortAuditActions.UpdatePerson,
            oldValues,
            new
            {
                instructor.EffortDept,
                instructor.EffortTitleCode,
                instructor.JobGroupId,
                instructor.ReportUnit,
                instructor.VolunteerWos
            });
        await _context.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        _logger.LogInformation("Updated instructor: {PersonId} for term {TermCode}", personId, termCode);

        return EffortMapper.ToPersonDto(instructor);
    }

    public async Task<bool> DeleteInstructorAsync(int personId, int termCode, CancellationToken ct = default)
    {
        var instructor = await _context.Persons
            .Include(p => p.Records)
            .FirstOrDefaultAsync(p => p.PersonId == personId && p.TermCode == termCode, ct);

        if (instructor == null)
        {
            return false;
        }

        var instructorInfo = new
        {
            instructor.PersonId,
            instructor.FirstName,
            instructor.LastName,
            instructor.EffortDept,
            RecordCount = instructor.Records.Count
        };

        await using var transaction = await _context.Database.BeginTransactionAsync(ct);

        // Delete associated effort records first (cascade)
        if (instructor.Records.Count > 0)
        {
            _context.Records.RemoveRange(instructor.Records);
            _logger.LogInformation("Deleted {RecordCount} effort records for instructor {PersonId}",
                instructor.Records.Count, personId);
        }

        _context.Persons.Remove(instructor);

        _auditService.AddPersonChangeAudit(personId, termCode, EffortAuditActions.DeleteInstructor,
            instructorInfo,
            null);

        await _context.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        _logger.LogInformation("Deleted instructor: {PersonId} ({LastName}, {FirstName}) for term {TermCode}",
            personId, LogSanitizer.SanitizeString(instructorInfo.LastName), LogSanitizer.SanitizeString(instructorInfo.FirstName), termCode);

        return true;
    }

    public async Task<(bool CanDelete, int RecordCount)> CanDeleteInstructorAsync(int personId, int termCode, CancellationToken ct = default)
    {
        var recordCount = await _context.Records
            .CountAsync(r => r.PersonId == personId && r.TermCode == termCode, ct);

        // Instructors can always be deleted, but we return the record count for UI warning
        return (true, recordCount);
    }

    public async Task<bool> InstructorExistsAsync(int personId, int termCode, CancellationToken ct = default)
    {
        return await _context.Persons
            .AnyAsync(p => p.PersonId == personId && p.TermCode == termCode, ct);
    }

    public async Task<string?> ResolveInstructorDepartmentAsync(int personId, int termCode, CancellationToken ct = default)
    {
        var person = await _viperContext.People
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.PersonId == personId, ct);

        if (person == null)
        {
            return null;
        }

        // Look up employee info from AAUD through Ids table (MothraId -> pKey -> Employee)
        var termCodeStr = termCode.ToString();
        Id? idsRecord = null;
        if (!string.IsNullOrEmpty(person.MothraId))
        {
            idsRecord = await _aaudContext.Ids
                .AsNoTracking()
                .FirstOrDefaultAsync(i => i.IdsTermCode == termCodeStr && i.IdsMothraid == person.MothraId, ct);
        }

        Employee? employee = null;
        if (idsRecord != null)
        {
            employee = await _aaudContext.Employees
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.EmpTermCode == termCodeStr && e.EmpPKey == idsRecord.IdsPKey, ct);
        }

        // Get department simple name lookup to convert raw codes to simple names
        var deptSimpleNameLookup = await GetDepartmentSimpleNameLookupAsync(ct);
        return await DetermineDepartmentAsync(person.MothraId, termCode, employee, deptSimpleNameLookup, ct) ?? "UNK";
    }

    public List<DepartmentDto> GetDepartments()
    {
        return Departments.ToList();
    }

    public List<string> GetValidDepartments()
    {
        return Departments.Select(d => d.Code).ToList();
    }

    public bool IsValidDepartment(string departmentCode)
    {
        return Departments.Any(d => string.Equals(d.Code, departmentCode, StringComparison.OrdinalIgnoreCase));
    }

    public async Task<List<ReportUnitDto>> GetReportUnitsAsync(CancellationToken ct = default)
    {
        var units = await _context.ReportUnits
            .AsNoTracking()
            .Where(u => u.IsActive)
            .OrderBy(u => u.SortOrder ?? 0)
            .ThenBy(u => u.UnitName)
            .ToListAsync(ct);

        return units.Select(u => new ReportUnitDto
        {
            Abbrev = u.UnitCode,
            Unit = u.UnitName
        }).ToList();
    }

    /// <summary>
    /// Determines the effort department from AAUD data.
    /// Priority: 1) Special overrides for known cases, 2) First academic dept from jobs,
    /// 3) Employee-level fields (effort/home/alt dept), 4) Non-academic fallback.
    /// </summary>
    private async Task<string?> DetermineDepartmentAsync(
        string? mothraId,
        int termCode,
        Employee? employee,
        Dictionary<string, string>? deptSimpleNameLookup,
        CancellationToken ct = default)
    {
        // Check for department override
        var deptOverride = EffortConstants.GetDepartmentOverride(mothraId);
        if (deptOverride != null)
        {
            return deptOverride;
        }

        // Helper to resolve raw code to simple name
        string? ToSimpleName(string? rawCode)
        {
            if (string.IsNullOrWhiteSpace(rawCode))
            {
                return null;
            }
            var trimmed = rawCode.Trim();
            // If lookup available, use it; otherwise return raw value (fallback for simple codes)
            if (deptSimpleNameLookup != null && deptSimpleNameLookup.TryGetValue(trimmed, out var simpleName))
            {
                return simpleName;
            }
            // If raw code is already a valid department code (academic or center), return it
            if (Departments.Any(d => string.Equals(d.Code, trimmed, StringComparison.OrdinalIgnoreCase)))
            {
                return trimmed.ToUpperInvariant();
            }
            return null;
        }

        // Step 1: Check AAUD jobs for first academic department
        if (!string.IsNullOrEmpty(mothraId))
        {
            var termCodeStr = termCode.ToString();
            var jobDepts = await _aaudContext.Jobs
                .AsNoTracking()
                .Where(job => job.JobTermCode == termCodeStr)
                .Join(
                    _aaudContext.Ids.Where(i => i.IdsTermCode == termCodeStr && i.IdsMothraid == mothraId),
                    job => job.JobPKey,
                    ids => ids.IdsPKey,
                    (job, ids) => job.JobDepartmentCode)
                .ToListAsync(ct);

            var firstAcademicDept = jobDepts
                .Select(ToSimpleName)
                .FirstOrDefault(simpleName => simpleName != null && AcademicDepts.Contains(simpleName));

            if (firstAcademicDept != null)
            {
                return firstAcademicDept.ToUpperInvariant();
            }
        }

        // Step 2: Fall back to employee fields
        if (employee == null)
        {
            return null;
        }

        // Check effort dept first
        var effortDeptSimple = ToSimpleName(employee.EmpEffortHomeDept);
        if (effortDeptSimple != null && AcademicDepts.Contains(effortDeptSimple))
        {
            return effortDeptSimple.ToUpperInvariant();
        }

        // Check home dept
        var homeDeptSimple = ToSimpleName(employee.EmpHomeDept);
        if (homeDeptSimple != null && AcademicDepts.Contains(homeDeptSimple))
        {
            return homeDeptSimple.ToUpperInvariant();
        }

        // Check alt dept
        var altDeptSimple = ToSimpleName(employee.EmpAltDeptCode);
        if (altDeptSimple != null && AcademicDepts.Contains(altDeptSimple))
        {
            return altDeptSimple.ToUpperInvariant();
        }

        // No academic dept found - fall back to effort dept even if non-academic
        if (effortDeptSimple != null)
        {
            return effortDeptSimple.ToUpperInvariant();
        }

        return null;
    }

    public async Task<Dictionary<string, string>> BatchResolveDepartmentsAsync(
        List<string> mothraIds, int termCode, CancellationToken ct = default)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (mothraIds.Count == 0) return result;

        var validMothraIds = mothraIds.Where(m => !string.IsNullOrEmpty(m)).Distinct().ToList();
        if (validMothraIds.Count == 0) return result;

        var termCodeStr = termCode.ToString();
        var deptSimpleNameLookup = await GetDepartmentSimpleNameLookupAsync(ct);

        // Batch-fetch AAUD IDs and employees
        var idsRecords = await _aaudContext.Ids
            .AsNoTracking()
            .Where(i => i.IdsTermCode == termCodeStr && i.IdsMothraid != null && EF.Parameter(validMothraIds).Contains(i.IdsMothraid))
            .Select(i => new { i.IdsMothraid, i.IdsPKey })
            .ToListAsync(ct);

        var mothraIdToPKey = idsRecords
            .Where(i => !string.IsNullOrEmpty(i.IdsMothraid) && !string.IsNullOrEmpty(i.IdsPKey))
            .GroupBy(i => i.IdsMothraid!, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First().IdsPKey, StringComparer.OrdinalIgnoreCase);

        var pKeys = mothraIdToPKey.Values.Distinct().ToList();

        var employees = await _aaudContext.Employees
            .AsNoTracking()
            .Where(e => e.EmpTermCode == termCodeStr && EF.Parameter(pKeys).Contains(e.EmpPKey))
            .ToDictionaryAsync(e => e.EmpPKey ?? "", e => e, ct);

        // Batch-fetch jobs
        var jobData = await _aaudContext.Jobs
            .AsNoTracking()
            .Where(job => job.JobTermCode == termCodeStr)
            .Join(
                _aaudContext.Ids.Where(i => i.IdsTermCode == termCodeStr && i.IdsMothraid != null && EF.Parameter(validMothraIds).Contains(i.IdsMothraid)),
                job => job.JobPKey,
                ids => ids.IdsPKey,
                (job, ids) => new { ids.IdsMothraid, job.JobDepartmentCode })
            .ToListAsync(ct);

        var jobDeptsByMothraId = jobData
            .Where(item => item.IdsMothraid != null)
            .GroupBy(item => item.IdsMothraid!, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                g => g.Key,
                g => g.Select(item => item.JobDepartmentCode).ToList(),
                StringComparer.OrdinalIgnoreCase);

        // Resolve each person
        foreach (var mothraId in validMothraIds)
        {
            var employee = mothraIdToPKey.TryGetValue(mothraId, out var pKey) && employees.TryGetValue(pKey, out var emp)
                ? emp
                : null;

            var dept = DetermineDepartmentFromJobs(mothraId, employee, jobDeptsByMothraId, deptSimpleNameLookup) ?? "UNK";
            result[mothraId] = dept;
        }

        return result;
    }

    public async Task<bool> HasCahfsAppointmentAsync(string mothraId, int termCode, CancellationToken ct = default)
    {
        return (await GetCahfsMothraIdsAsync([mothraId], termCode, ct)).Count > 0;
    }

    /// <inheritdoc />
    public Task<IReadOnlySet<string>> GetCahfsMothraIdsAsync(IReadOnlyCollection<string> mothraIds, int termCode, CancellationToken ct = default)
    {
        return QueryCahfsMothraIdsAsync(mothraIds, termCode, ct);
    }

    /// <inheritdoc />
    public Task<IReadOnlySet<string>> GetCahfsMothraIdsAsync(int termCode, CancellationToken ct = default)
    {
        return QueryCahfsMothraIdsAsync(null, termCode, ct);
    }

    // mothraIds limits the result to those people; null means everyone.
    private async Task<IReadOnlySet<string>> QueryCahfsMothraIdsAsync(IReadOnlyCollection<string>? mothraIds, int termCode, CancellationToken ct)
    {
        // PPS first: AAUD has no term row for an inactive person (e.g. on unpaid leave).
        // This is the job held now, not during the term, so someone who joined CAHFS after
        // the term is tagged too and someone who has since separated is left to AAUD below.
        var cahfsEmplIds = await _ppsContext.VwPersonJobPositions
            .AsNoTracking()
            .Where(p => p.Deptid == EffortConstants.CahfsDeptCode
                     && p.JobStatus1 != EffortConstants.PpsSeparatedJobStatus
                     && p.Emplid != null)
            .Select(p => p.Emplid!)
            .Distinct()
            .ToListAsync(ct);

        var ppsUsers = _aaudContext.AaudUsers
            .AsNoTracking()
            .Where(u => u.EmployeeId != null && EF.Parameter(cahfsEmplIds).Contains(u.EmployeeId));
        if (mothraIds != null)
        {
            ppsUsers = ppsUsers.Where(u => EF.Parameter(mothraIds).Contains(u.MothraId));
        }
        var result = (await ppsUsers.Select(u => u.MothraId).ToListAsync(ct))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        // Backfill from the AAUD jobs loaded for the term
        var termCodeStr = termCode.ToString();
        var candidates = _aaudContext.Ids.Where(i => i.IdsTermCode == termCodeStr && i.IdsMothraid != null);
        if (mothraIds != null)
        {
            candidates = candidates.Where(i => EF.Parameter(mothraIds).Contains(i.IdsMothraid!));
        }
        result.UnionWith(await _aaudContext.Jobs
            .AsNoTracking()
            .Where(job => job.JobTermCode == termCodeStr && job.JobDepartmentCode == EffortConstants.CahfsDeptCode)
            .Join(
                candidates,
                job => job.JobPKey,
                ids => ids.IdsPKey,
                (job, ids) => ids.IdsMothraid!)
            .Distinct()
            .ToListAsync(ct));
        return result;
    }

    /// <inheritdoc />
    public async Task<List<PpsFacultyMember>> GetPpsFacultyAsync(CancellationToken ct = default)
    {
        // Emeriti hold active WOS jobs, so callers still have to drop excluded title codes
        var jobs = await _ppsContext.VwPersonJobPositions
            .AsNoTracking()
            .Where(p => p.Isprimary == 1
                     && p.SubDivCd == EffortConstants.SvmSubDivCode
                     && p.JobStatus1 != EffortConstants.PpsSeparatedJobStatus
                     && p.Emplid != null
                     && (p.EmpAcdmcSenateFlg == EffortConstants.PpsFlagSet
                      || p.EmpAcdmcFederationFlg == EffortConstants.PpsFlagSet
                      || p.EmpTeachingFacultyFlg == EffortConstants.PpsFlagSet))
            // Effective-dated: newest first, so the DistinctBy below keeps the current job
            .OrderByDescending(p => p.Effdt)
            .ThenByDescending(p => p.Effseq)
            .Select(p => new { Emplid = p.Emplid!, p.FirstName, p.LastName, p.Jobcode, p.JobcodeDesc, p.Deptid })
            .ToListAsync(ct);

        var emplIds = jobs.Select(j => j.Emplid).Distinct().ToList();

        // A reissued MothraId leaves the old aaudUser row behind under the same employee ID,
        // so prefer the current row. Someone on leave may only have a non-current row.
        var mothraIdByEmplId = (await _aaudContext.AaudUsers
            .AsNoTracking()
            .Where(u => u.EmployeeId != null && EF.Parameter(emplIds).Contains(u.EmployeeId))
            .Select(u => new { EmployeeId = u.EmployeeId!, u.MothraId, u.Current, u.AaudUserId })
            .ToListAsync(ct))
            .GroupBy(u => u.EmployeeId)
            .ToDictionary(
                g => g.Key,
                g => g.OrderByDescending(u => u.Current).ThenByDescending(u => u.AaudUserId).First().MothraId);

        return jobs
            .DistinctBy(j => j.Emplid)
            .Select(j => new PpsFacultyMember(
                mothraIdByEmplId.GetValueOrDefault(j.Emplid),
                j.FirstName,
                j.LastName,
                j.Jobcode?.Trim() ?? "",
                j.JobcodeDesc?.Trim() ?? "",
                j.Deptid?.Trim()))
            .ToList();
    }

    /// <summary>
    /// Determine the effort department from AAUD data using pre-fetched job departments.
    /// Used by batch operations to avoid N+1 queries.
    /// </summary>
    private static string? DetermineDepartmentFromJobs(
        string? mothraId,
        Employee? employee,
        Dictionary<string, List<string>>? jobDeptsByMothraId,
        Dictionary<string, string>? deptSimpleNameLookup)
    {
        // Check for department override
        var deptOverride = EffortConstants.GetDepartmentOverride(mothraId);
        if (deptOverride != null)
        {
            return deptOverride;
        }

        // Helper to resolve raw code to simple name
        string? ToSimpleName(string? rawCode)
        {
            if (string.IsNullOrWhiteSpace(rawCode))
            {
                return null;
            }
            var trimmed = rawCode.Trim();
            if (deptSimpleNameLookup != null && deptSimpleNameLookup.TryGetValue(trimmed, out var simpleName))
            {
                return simpleName;
            }
            if (Departments.Any(d => string.Equals(d.Code, trimmed, StringComparison.OrdinalIgnoreCase)))
            {
                return trimmed.ToUpperInvariant();
            }
            return null;
        }

        // Step 1: Check jobs for first academic department
        if (!string.IsNullOrEmpty(mothraId) && jobDeptsByMothraId != null &&
            jobDeptsByMothraId.TryGetValue(mothraId, out var jobDepts))
        {
            var firstAcademicDept = jobDepts
                .Select(ToSimpleName)
                .FirstOrDefault(simpleName => simpleName != null && AcademicDepts.Contains(simpleName));

            if (firstAcademicDept != null)
            {
                return firstAcademicDept.ToUpperInvariant();
            }
        }

        // Step 2: Fall back to employee fields
        if (employee == null)
        {
            return null;
        }

        var effortDeptSimple = ToSimpleName(employee.EmpEffortHomeDept);
        if (effortDeptSimple != null && AcademicDepts.Contains(effortDeptSimple))
        {
            return effortDeptSimple.ToUpperInvariant();
        }

        var homeDeptSimple = ToSimpleName(employee.EmpHomeDept);
        if (homeDeptSimple != null && AcademicDepts.Contains(homeDeptSimple))
        {
            return homeDeptSimple.ToUpperInvariant();
        }

        var altDeptSimple = ToSimpleName(employee.EmpAltDeptCode);
        if (altDeptSimple != null && AcademicDepts.Contains(altDeptSimple))
        {
            return altDeptSimple.ToUpperInvariant();
        }

        if (effortDeptSimple != null)
        {
            return effortDeptSimple.ToUpperInvariant();
        }

        return null;
    }

    /// <summary>
    /// Enriches instructor DTOs with effort record counts for the term.
    /// Used for UI display and visual indicators; instructors with zero records
    /// can still receive verification emails to confirm "no effort" status.
    /// Also detects records with 0 hours/weeks which prevent verification.
    /// Generic R-courses (CRN="RESID") are excluded from zero-hour detection.
    /// </summary>
    private async Task EnrichWithRecordCountsAsync(List<PersonDto> instructors, int termCode, CancellationToken ct)
    {
        if (instructors.Count == 0) return;

        var personIds = instructors.Select(i => i.PersonId).ToList();

        var recordStats = await _context.Records
            .AsNoTracking()
            .Include(r => r.Course)
            .Where(r => r.TermCode == termCode && EF.Parameter(personIds).Contains(r.PersonId))
            .GroupBy(r => r.PersonId)
            .Select(g => new
            {
                PersonId = g.Key,
                Count = g.Count(),
                HasZeroHours = g.Any(r => r.Course.Crn != "RESID" && (r.Hours ?? 0) == 0 && (r.Weeks ?? 0) == 0)
            })
            .ToDictionaryAsync(x => x.PersonId, ct);

        foreach (var instructor in instructors)
        {
            if (recordStats.TryGetValue(instructor.PersonId, out var stats))
            {
                instructor.RecordCount = stats.Count;
                instructor.HasZeroHourRecords = stats.HasZeroHours;
            }
            else
            {
                instructor.RecordCount = 0;
                instructor.HasZeroHourRecords = false;
            }
        }
    }

    /// <summary>
    /// Enriches instructor DTOs with percentage assignment summaries grouped by type class.
    /// Queries the Percentages table for assignments overlapping the term's academic year.
    /// </summary>
    private async Task EnrichWithPercentageSummariesAsync(List<PersonDto> instructors, int termCode, CancellationToken ct)
    {
        if (instructors.Count == 0) return;

        var personIds = instructors.Select(i => i.PersonId).ToList();

        // Get the academic year from vwTerms for the given term code
        var term = await _viperContext.Terms
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.TermCode == termCode, ct);

        if (term == null)
        {
            _logger.LogWarning("Term {TermCode} not found in vwTerms", termCode);
            return;
        }

        var range = AcademicYearHelper.GetDateRange(term.AcademicYear);

        // Get all percentage assignments for these persons that overlap with the academic year
        var allPercentages = await _context.Percentages
            .AsNoTracking()
            .Include(p => p.PercentAssignType)
            .Include(p => p.Unit)
            .Where(p => EF.Parameter(personIds).Contains(p.PersonId))
            .Where(p => p.StartDate < range.EndDateExclusive)
            .Where(p => p.EndDate == null || p.EndDate >= range.StartDate)
            .ToListAsync(ct);

        // Apply display filtering:
        // - Clinical types: only show if percent > 0.01 (> 1%)
        // - Non-Clinical types: only show if percent > 0 OR type_name != "None"
        var percentages = allPercentages
            .Where(p =>
            {
                var isClinical = string.Equals(p.PercentAssignType.Class, "Clinical", StringComparison.OrdinalIgnoreCase);
                if (isClinical)
                {
                    return p.PercentageValue > 0.01;
                }
                return p.PercentageValue > 0 || p.PercentAssignType.Name != "None";
            })
            .ToList();

        // Group by person and type class
        var grouped = percentages
            .GroupBy(p => p.PersonId)
            .ToDictionary(
                g => g.Key,
                g => g.GroupBy(p => p.PercentAssignType.Class?.Trim() ?? string.Empty, StringComparer.OrdinalIgnoreCase)
                    .ToDictionary(
                        c => c.Key,
                        c => c.ToList(),
                        StringComparer.OrdinalIgnoreCase
                    )
            );

        foreach (var instructor in instructors)
        {
            if (!grouped.TryGetValue(instructor.PersonId, out var byClass))
            {
                continue;
            }

            // Format Admin summary
            if (byClass.TryGetValue("Admin", out var adminAssignments))
            {
                instructor.PercentAdminSummary = FormatPercentageSummary(adminAssignments);
            }

            // Format Clinical summary
            if (byClass.TryGetValue("Clinical", out var clinicalAssignments))
            {
                instructor.PercentClinicalSummary = FormatPercentageSummary(clinicalAssignments);
            }

            // Format Other summary (any class that isn't Admin or Clinical)
            var otherAssignments = byClass
                .Where(kvp => !string.Equals(kvp.Key, "Admin", StringComparison.OrdinalIgnoreCase) &&
                              !string.Equals(kvp.Key, "Clinical", StringComparison.OrdinalIgnoreCase))
                .SelectMany(kvp => kvp.Value)
                .ToList();
            if (otherAssignments.Count > 0)
            {
                instructor.PercentOtherSummary = FormatPercentageSummary(otherAssignments);
            }
        }
    }

    /// <summary>
    /// Formats a list of percentage assignments into a summary string for display.
    /// Format:
    ///   {percent}% - {modifier} {type_name}
    ///   {unit_name} ({comment})
    ///   {startDate} - {endDate or INDEF}
    /// </summary>
    private static string FormatPercentageSummary(List<Percentage> assignments)
    {
        var summaries = new List<string>();

        foreach (var a in assignments.OrderByDescending(p => p.PercentageValue))
        {
            var percent = EffortConstants.ToDisplayPercent(a.PercentageValue);
            var lines = new List<string>();

            // Line 1: Percent and type display
            // Only show modifier + type_name if type_name is NOT "None" AND NOT "Clinical"
            var typeName = a.PercentAssignType.Name;
            string line1;
            if (typeName != "None" && !string.Equals(typeName, "Clinical", StringComparison.OrdinalIgnoreCase))
            {
                var typeDisplay = string.IsNullOrWhiteSpace(a.Modifier)
                    ? typeName
                    : $"{a.Modifier.Trim()} {typeName}";
                line1 = $"{percent}% - {typeDisplay}";
            }
            else
            {
                line1 = $"{percent}%";
            }
            lines.Add(line1);

            // Line 2: Unit and comment (legacy shows unit_name then (comment) in parentheses)
            var line2Parts = new List<string>();
            if (a.Unit != null)
            {
                line2Parts.Add(a.Unit.Name);
            }
            if (!string.IsNullOrWhiteSpace(a.Comment))
            {
                line2Parts.Add($"({a.Comment.Trim()})");
            }
            if (line2Parts.Count > 0)
            {
                lines.Add(string.Join(" ", line2Parts));
            }

            // Line 3: Date range (actual dates, not clamped to academic year)
            // Legacy uses "INDEF" for null end date
            var startStr = a.StartDate.ToString("MMM yyyy");
            var endStr = a.EndDate.HasValue ? a.EndDate.Value.ToString("MMM yyyy") : "INDEF";
            lines.Add($"{startStr} - {endStr}");

            summaries.Add(string.Join("\n", lines));
        }

        // Join multiple assignments with blank line between them
        return string.Join("\n\n", summaries);
    }

    /// <summary>
    /// Enriches instructor DTOs with titles from the dictionary database.
    /// Matches EffortTitleCode to dvtTitle_Code (with zero-padding) to get dvtTitle_Abbrv.
    /// </summary>
    /// <remarks>
    /// Uses raw SQL because the dictionary database is on the same SQL Server instance
    /// but in a different database. EF Core contexts are tied to a single database,
    /// so we use cross-database queries via [dictionary].[dbo].[dvtTitle].
    /// Results are cached since title codes are static reference data.
    /// </remarks>
    private async Task EnrichWithTitlesAsync(List<PersonDto> instructors, CancellationToken ct)
    {
        if (instructors.Count == 0) return;

        var titleLookup = await GetTitleLookupAsync(ct);
        if (titleLookup == null) return;

        foreach (var instructor in instructors.Where(i => !string.IsNullOrWhiteSpace(i.EffortTitleCode)))
        {
            var paddedCode = instructor.EffortTitleCode.PadLeft(6, '0');
            if (titleLookup.TryGetValue(paddedCode, out var title))
            {
                instructor.Title = title;
            }
        }
    }

    /// <summary>
    /// Gets the title code to abbreviation lookup dictionary, loading from database if not cached.
    /// </summary>
    private async Task<Dictionary<string, string>?> GetTitleLookupAsync(CancellationToken ct)
    {
        if (_cache.TryGetValue<Dictionary<string, string>>(TitleCacheKey, out var cached) && cached != null)
        {
            return cached;
        }

        try
        {
            var titles = await _dictionaryContext.Titles
                .AsNoTracking()
                .Where(t => t.Code != null && t.Abbreviation != null)
                .Select(t => new { t.Code, t.Abbreviation })
                .Distinct()
                .ToListAsync(ct);

            var titleLookup = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var title in titles.Where(t =>
                !string.IsNullOrEmpty(t.Code) && !string.IsNullOrEmpty(t.Abbreviation)))
            {
                titleLookup[title.Code!] = title.Abbreviation!;
            }

            var cacheOptions = new MemoryCacheEntryOptions()
                .SetSlidingExpiration(TimeSpan.FromHours(24));

            _cache.Set(TitleCacheKey, titleLookup, cacheOptions);

            _logger.LogInformation("Loaded {Count} title codes from dictionary database", titleLookup.Count);

            return titleLookup;
        }
        catch (Exception ex) when (ex is InvalidOperationException or DbException)
        {
            _logger.LogWarning(ex, "Failed to load title lookup from dictionary database");
            return null;
        }
    }

    /// <summary>
    /// Gets a cached lookup of raw department codes to simple names from the dictionary database.
    /// </summary>
    public async Task<Dictionary<string, string>?> GetDepartmentSimpleNameLookupAsync(CancellationToken ct = default)
    {
        if (_cache.TryGetValue<Dictionary<string, string>>(DeptSimpleNameCacheKey, out var cached) && cached != null)
        {
            return cached;
        }

        try
        {
            // Query dvtSVMUnit table to get raw code -> simple name mapping
            // This matches the logic in dictionary.dbo.fn_get_deptSimpleName function
            var units = await _dictionaryContext.SvmUnits
                .AsNoTracking()
                .Where(u => u.Code != null &&
                            u.SimpleName != null &&
                            u.SimpleName != "" &&
                            u.SimpleName != "CCEH" &&
                            ((u.ParentId == null && u.Code == "072000") ||
                             (u.ParentId == 1 && u.Code != "072000") ||
                             (u.ParentId == 47 && u.Code == "072100")))
                .Select(u => new { u.Code, u.SimpleName })
                .Distinct()
                .ToListAsync(ct);

            var deptLookup = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var unit in units.Where(u =>
                !string.IsNullOrEmpty(u.Code) && !string.IsNullOrEmpty(u.SimpleName)))
            {
                deptLookup[unit.Code!] = unit.SimpleName!;
            }

            var cacheOptions = new MemoryCacheEntryOptions()
                .SetSlidingExpiration(TimeSpan.FromHours(24));

            _cache.Set(DeptSimpleNameCacheKey, deptLookup, cacheOptions);

            _logger.LogInformation("Loaded {Count} department simple names from dictionary database", deptLookup.Count);

            return deptLookup;
        }
        catch (Exception ex) when (ex is InvalidOperationException or DbException)
        {
            _logger.LogWarning(ex, "Failed to load department lookup from dictionary database");
            return null;
        }
    }

    public async Task<HashSet<string>> GetExcludedTitleCodesAsync(CancellationToken ct = default)
    {
        if (_cache.TryGetValue<HashSet<string>>(ExcludedTitleCodesCacheKey, out var cached) && cached != null)
        {
            // Return a copy so callers cannot mutate the shared cached instance.
            return new HashSet<string>(cached, StringComparer.OrdinalIgnoreCase);
        }

        var excluded = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        try
        {
            // Emeritus and recall appointments are excluded from harvest. Match by title name
            // in dictionary.dbo.dvtTitle (e.g., "PROF EMERITUS(WOS)", "RECALL FACULTY").
            // ToLower() makes the match case-insensitive: it translates to SQL LOWER(...) LIKE
            // and also evaluates correctly under the in-memory provider used in tests.
            var codes = await _dictionaryContext.Titles
                .AsNoTracking()
                .Where(t => t.Code != null && t.Name != null &&
                            (t.Name.ToLower().Contains("emerit") || t.Name.ToLower().Contains("recall")))
                .Select(t => t.Code!.Trim())
                .ToListAsync(ct);

            foreach (var code in codes.Where(c => !string.IsNullOrEmpty(c)))
            {
                excluded.Add(code);
            }

            var cacheOptions = new MemoryCacheEntryOptions()
                .SetSlidingExpiration(TimeSpan.FromHours(24));

            _cache.Set(ExcludedTitleCodesCacheKey, excluded, cacheOptions);

            _logger.LogInformation("Loaded {Count} excluded (emeritus/recall) title codes from dictionary database", excluded.Count);
        }
        catch (InvalidOperationException ex)
        {
            // Fail open: if the lookup is unavailable, harvest proceeds without exclusions
            // rather than failing outright.
            _logger.LogWarning(ex, "Failed to load excluded title codes from dictionary database");
        }
        catch (DbException ex)
        {
            _logger.LogWarning(ex, "Failed to load excluded title codes from dictionary database");
        }

        // Return a copy so the cached instance is never exposed to callers.
        return new HashSet<string>(excluded, StringComparer.OrdinalIgnoreCase);
    }

    public async Task<List<InstructorEffortRecordDto>> GetInstructorEffortRecordsAsync(
        int personId, int termCode, CancellationToken ct = default)
    {
        // Get the effort records with course and role info
        var records = await _context.Records
            .AsNoTracking()
            .Include(r => r.Course)
            .Include(r => r.RoleNavigation)
            .Include(r => r.EffortTypeNavigation)
            .Where(r => r.PersonId == personId && r.TermCode == termCode)
            .OrderBy(r => r.RoleNavigation.SortOrder)
            .ThenBy(r => r.Course.SubjCode)
            .ThenBy(r => r.Course.CrseNumb)
            .ThenBy(r => r.Course.SeqNumb)
            .ToListAsync(ct);

        // Get the unique course IDs from the records
        var courseIds = records.Select(r => r.CourseId).Distinct().ToList();

        // Fetch child relationships separately to avoid cycle issue with AsNoTracking
        var childRelationships = await _context.CourseRelationships
            .AsNoTracking()
            .Include(cr => cr.ChildCourse)
            .Where(cr => EF.Parameter(courseIds).Contains(cr.ParentCourseId))
            .ToListAsync(ct);

        // Group child relationships by parent course ID
        var childrenByParent = childRelationships
            .GroupBy(cr => cr.ParentCourseId)
            .ToDictionary(g => g.Key, g => g.ToList());

        return records.Select(r => new InstructorEffortRecordDto
        {
            Id = r.Id,
            CourseId = r.CourseId,
            PersonId = r.PersonId,
            TermCode = r.TermCode,
            EffortType = r.EffortTypeId,
            EffortTypeDescription = r.EffortTypeNavigation?.Description ?? string.Empty,
            Role = r.RoleId,
            RoleDescription = r.RoleNavigation?.Description ?? string.Empty,
            Hours = r.Hours,
            Weeks = r.Weeks,
            Crn = r.Crn,
            Notes = r.Notes,
            ModifiedDate = r.ModifiedDate,
            Course = new CourseDto
            {
                Id = r.Course.Id,
                Crn = r.Course.Crn,
                TermCode = r.Course.TermCode,
                SubjCode = r.Course.SubjCode,
                CrseNumb = r.Course.CrseNumb,
                SeqNumb = r.Course.SeqNumb,
                Enrollment = r.Course.Enrollment,
                Units = r.Course.Units,
                CustDept = r.Course.CustDept,
                IsDvm = _classificationService.IsDvmCourse(r.Course.SubjCode),
                Is199299 = _classificationService.Is199299Course(r.Course.CrseNumb),
                IsRCourse = _classificationService.IsRCourse(r.Course.CrseNumb),
                IsGenericRCourse = _classificationService.IsGenericRCourse(r.Course.Crn)
            },
            ChildCourses = childrenByParent.TryGetValue(r.CourseId, out var children)
                ? children
                    .Where(cr => cr.ChildCourse != null)
                    .Select(cr => new ChildCourseDto
                    {
                        Id = cr.ChildCourse.Id,
                        SubjCode = cr.ChildCourse.SubjCode,
                        CrseNumb = cr.ChildCourse.CrseNumb,
                        SeqNumb = cr.ChildCourse.SeqNumb,
                        Units = cr.ChildCourse.Units,
                        Enrollment = cr.ChildCourse.Enrollment,
                        RelationshipType = cr.RelationshipType
                    }).ToList()
                : new List<ChildCourseDto>()
        }).ToList();
    }

    private const string TitleCodesCacheKey = "effort_title_codes_list";
    private const string JobGroupsCacheKey = "effort_job_groups_list";

    public async Task<List<TitleCodeDto>> GetTitleCodesAsync(CancellationToken ct = default)
    {
        if (_cache.TryGetValue<List<TitleCodeDto>>(TitleCodesCacheKey, out var cached) && cached != null)
        {
            return cached;
        }

        try
        {
            var titles = await _dictionaryContext.Titles
                .AsNoTracking()
                .Where(t => t.Code != null)
                .Select(t => new { Code = t.Code!.Trim(), Name = t.Name ?? "", t.JobGroupId })
                .ToListAsync(ct);

            var titleCodes = titles
                .Where(t => !string.IsNullOrEmpty(t.Code))
                .GroupBy(t => t.Code, StringComparer.OrdinalIgnoreCase)
                .Select(g => new TitleCodeDto
                {
                    Code = g.Key,
                    Name = g.First().Name.Trim(),
                    JobGroupId = g.First().JobGroupId?.Trim()
                })
                .OrderBy(t => t.Name)
                .ThenBy(t => t.Code)
                .ToList();

            var cacheOptions = new MemoryCacheEntryOptions()
                .SetSlidingExpiration(TimeSpan.FromHours(24));

            _cache.Set(TitleCodesCacheKey, titleCodes, cacheOptions);

            _logger.LogInformation("Loaded {Count} title codes from dictionary database", titleCodes.Count);

            return titleCodes;
        }
        catch (Exception ex) when (ex is InvalidOperationException or DbException)
        {
            _logger.LogWarning(ex, "Failed to load title codes from dictionary database");
            return [];
        }
    }

    public async Task<List<JobGroupDto>> GetJobGroupsAsync(int? termCode = null, string? department = null, CancellationToken ct = default)
    {
        department = string.IsNullOrWhiteSpace(department) ? null : department.Trim().ToUpperInvariant();
        if (termCode == 0) termCode = null;

        var hasFilters = termCode.HasValue || department != null;
        var cacheKey = hasFilters ? $"{JobGroupsCacheKey}_{termCode}_{department}" : JobGroupsCacheKey;

        if (_cache.TryGetValue<List<JobGroupDto>>(cacheKey, out var cached) && cached != null)
        {
            return cached;
        }

        try
        {
            // Get job groups that are actually in use by instructors
            var query = _context.Persons
                .AsNoTracking()
                .Where(p => p.JobGroupId != null && p.JobGroupId != "");

            if (termCode.HasValue)
            {
                var tc = termCode.Value;
                query = query.Where(p => p.TermCode == tc);
            }

            if (department != null)
            {
                query = query.Where(p => p.EffortDept == department);
            }

            var usedJobGroupIds = await query
                .Select(p => p.JobGroupId!)
                .Distinct()
                .ToListAsync(ct);

            if (usedJobGroupIds.Count == 0)
            {
                return [];
            }

            // Get job group names from dictionary
            var titleJobGroups = await _dictionaryContext.Titles
                .AsNoTracking()
                .Where(t => t.JobGroupId != null && usedJobGroupIds.Contains(t.JobGroupId))
                .Select(t => new { t.JobGroupId, t.JobGroupName })
                .Distinct()
                .ToListAsync(ct);

            var jobGroupNameLookup = titleJobGroups
                .Where(t => !string.IsNullOrEmpty(t.JobGroupId))
                .GroupBy(t => t.JobGroupId!)
                .ToDictionary(g => g.Key, g => g.First().JobGroupName ?? "", StringComparer.OrdinalIgnoreCase);

            // Only include job groups that have a name in the dictionary
            var jobGroups = usedJobGroupIds
                .Where(id => !string.IsNullOrEmpty(id))
                .Select(id => new JobGroupDto
                {
                    Code = id.Trim(),
                    Name = jobGroupNameLookup.TryGetValue(id.Trim(), out var name) ? name.Trim() : ""
                })
                .Where(j => !string.IsNullOrEmpty(j.Name))
                .OrderBy(j => j.Name)
                .ThenBy(j => j.Code)
                .ToList();

            var cacheOptions = new MemoryCacheEntryOptions()
                .SetSlidingExpiration(hasFilters ? TimeSpan.FromMinutes(5) : TimeSpan.FromHours(24));

            _cache.Set(cacheKey, jobGroups, cacheOptions);

            _logger.LogInformation("Loaded {Count} job groups from database (term={TermCode}, dept={Department})",
                jobGroups.Count, termCode, LogSanitizer.SanitizeString(department));

            return jobGroups;
        }
        catch (Exception ex) when (ex is InvalidOperationException or DbException)
        {
            _logger.LogWarning(ex, "Failed to load job groups from database");
            return [];
        }
    }
}
