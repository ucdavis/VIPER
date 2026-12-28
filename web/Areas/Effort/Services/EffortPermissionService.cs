using Microsoft.EntityFrameworkCore;
using Viper.Areas.Effort.Constants;
using Viper.Classes.SQLContext;

namespace Viper.Areas.Effort.Services;

/// <summary>
/// Service for checking Effort system permissions.
/// Implements two-layer permission model:
/// - RAPS permissions (ViewAllDepartments, ViewDept, etc.)
/// - Logins.dbo.AppsApprovers for department filtering, the list VIPER 1 uses and staff maintain
/// </summary>
public class EffortPermissionService : IEffortPermissionService
{
    /// <summary>Effort's application ID in the Logins database.</summary>
    public const int EffortAppId = 2;

    private readonly EffortDbContext _context;
    private readonly RAPSContext _rapsContext;
    private readonly LoginsContext _loginsContext;
    private readonly DictionaryContext _dictionaryContext;
    private readonly IUserHelper _userHelper;
    // Checked several times in one request, and each load queries two databases
    private List<string>? _authorizedDepartments;

    public EffortPermissionService(
        EffortDbContext context,
        RAPSContext rapsContext,
        LoginsContext loginsContext,
        DictionaryContext dictionaryContext,
        IUserHelper? userHelper = null)
    {
        _context = context;
        _rapsContext = rapsContext;
        _loginsContext = loginsContext;
        _dictionaryContext = dictionaryContext;
        _userHelper = userHelper ?? new UserHelper();
    }

    /// <inheritdoc />
    public Task<bool> HasFullAccessAsync(CancellationToken ct = default)
    {
        var user = _userHelper.GetCurrentUser();
        if (user == null)
        {
            return Task.FromResult(false);
        }

        var hasFullAccess = _userHelper.HasPermission(_rapsContext, user, EffortPermissions.ViewAllDepartments);
        return Task.FromResult(hasFullAccess);
    }

    /// <inheritdoc />
    public Task<bool> HasDepartmentLevelAccessAsync(CancellationToken ct = default)
    {
        var user = _userHelper.GetCurrentUser();
        if (user == null)
        {
            return Task.FromResult(false);
        }

        var hasDeptAccess = _userHelper.HasPermission(_rapsContext, user, EffortPermissions.ViewDept);
        return Task.FromResult(hasDeptAccess);
    }

    /// <inheritdoc />
    public Task<bool> HasSelfServiceAccessAsync(CancellationToken ct = default)
    {
        var user = _userHelper.GetCurrentUser();
        if (user == null)
        {
            return Task.FromResult(false);
        }

        var hasSelfService = _userHelper.HasPermission(_rapsContext, user, EffortPermissions.VerifyEffort);
        return Task.FromResult(hasSelfService);
    }

    /// <inheritdoc />
    public async Task<bool> CanViewDepartmentAsync(string departmentCode, CancellationToken ct = default)
    {
        if (await HasFullAccessAsync(ct))
        {
            return true;
        }

        var user = _userHelper.GetCurrentUser();
        if (user == null)
        {
            return false;
        }

        if (!_userHelper.HasPermission(_rapsContext, user, EffortPermissions.ViewDept))
        {
            return false;
        }

        var authorizedDepts = await GetAuthorizedDepartmentsAsync(ct);
        return authorizedDepts.Contains(departmentCode, StringComparer.OrdinalIgnoreCase);
    }

    /// <inheritdoc />
    public async Task<bool> CanViewInstructorAsync(string effortDept, string? reportUnit, CancellationToken ct = default)
    {
        return await HasFullAccessAsync(ct)
            || (await HasDepartmentLevelAccessAsync(ct)
                && IsInDepartments(effortDept, reportUnit, await GetAuthorizedDepartmentsAsync(ct)));
    }

    /// <inheritdoc />
    public async Task<bool> CanEditDepartmentAsync(string departmentCode, CancellationToken ct = default)
    {
        if (await HasFullAccessAsync(ct))
        {
            return true;
        }

        var user = _userHelper.GetCurrentUser();
        if (user == null)
        {
            return false;
        }

        if (!_userHelper.HasPermission(_rapsContext, user, EffortPermissions.EditEffort))
        {
            return false;
        }

        var authorizedDepts = await GetAuthorizedDepartmentsAsync(ct);
        return authorizedDepts.Contains(departmentCode, StringComparer.OrdinalIgnoreCase);
    }

    /// <inheritdoc />
    public async Task<List<string>> GetAuthorizedDepartmentsAsync(CancellationToken ct = default)
    {
        if (await HasFullAccessAsync(ct))
        {
            return new List<string>();
        }

        return _authorizedDepartments ??= await LoadAuthorizedDepartmentsAsync(ct);
    }

    private async Task<List<string>> LoadAuthorizedDepartmentsAsync(CancellationToken ct)
    {
        var mothraId = _userHelper.GetCurrentUser()?.MothraId;
        if (string.IsNullOrWhiteSpace(mothraId))
        {
            return [];
        }

        var deptCodes = await _loginsContext.AppsApprovers
            .AsNoTracking()
            .Where(a => a.AppId == EffortAppId && a.MothraId == mothraId && a.DeptCode != null)
            .Select(a => a.DeptCode)
            .Distinct()
            .ToListAsync(ct);
        if (deptCodes.Count == 0)
        {
            return [];
        }

        // Approvers are stored by campus department code, Effort uses the simple name (VME).
        // Several units can share a code, so take the one VIPER 1 does.
        var units = await _dictionaryContext.SvmUnits
            .AsNoTracking()
            .Where(u => deptCodes.Contains(u.Code))
            .OrderByDescending(u => u.PrimaryForDeptCode)
            .ThenBy(u => u.ParentId)
            .Select(u => new { u.Code, u.SimpleName })
            .ToListAsync(ct);

        return units
            .GroupBy(u => u.Code?.Trim(), StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First().SimpleName?.Trim())
            .OfType<string>()
            .Where(name => name.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <inheritdoc />
    public async Task<bool> CanViewPersonEffortAsync(int personId, int termCode, CancellationToken ct = default)
    {
        var user = _userHelper.GetCurrentUser();
        if (user == null)
        {
            return false;
        }

        if (IsCurrentUser(personId) && _userHelper.HasPermission(_rapsContext, user, EffortPermissions.VerifyEffort))
        {
            return true;
        }

        if (await HasFullAccessAsync(ct))
        {
            return true;
        }

        return await HasPersonTermAccessAsync(personId, termCode, EffortPermissions.ViewDept, ct);
    }

    /// <inheritdoc />
    public async Task<bool> CanEditPersonEffortAsync(int personId, int termCode, CancellationToken ct = default)
    {
        var user = _userHelper.GetCurrentUser();
        if (user == null)
        {
            return false;
        }

        // Term editability applies to ALL edit paths
        if (!await IsTermEditableAsync(termCode, ct))
        {
            return false;
        }

        if (await HasFullAccessAsync(ct))
        {
            return true;
        }

        // Self-edit path (no need to check term again - already checked above)
        if (await HasSelfServiceAccessAsync(ct) && IsCurrentUser(personId))
        {
            return true;
        }

        // Department-level edit
        return await HasPersonTermAccessAsync(personId, termCode, EffortPermissions.EditEffort, ct);
    }

    /// <inheritdoc />
    public int GetCurrentPersonId()
    {
        var user = _userHelper.GetCurrentUser();
        return user?.AaudUserId ?? 0;
    }

    /// <inheritdoc />
    public bool IsCurrentUser(int personId)
    {
        return GetCurrentPersonId() == personId && personId != 0;
    }

    /// <inheritdoc />
    public string? GetCurrentUserEmail()
    {
        var user = _userHelper.GetCurrentUser();
        if (user == null || string.IsNullOrWhiteSpace(user.MailId))
        {
            return null;
        }

        return $"{user.MailId.Trim()}@ucdavis.edu";
    }

    /// <inheritdoc />
    public Task<bool> CanViewPersonPercentagesAsync(int personId, CancellationToken ct = default)
    {
        return HasPersonAccessAsync(personId, EffortPermissions.ViewDept, ct);
    }

    /// <inheritdoc />
    public Task<bool> CanEditPersonPercentagesAsync(int personId, CancellationToken ct = default)
    {
        return HasPersonAccessAsync(personId, EffortPermissions.EditInstructor, ct);
    }

    /// <summary>
    /// Checks if the current user holds the permission and is authorized for the person's
    /// department or report unit in the term.
    /// </summary>
    private async Task<bool> HasPersonTermAccessAsync(int personId, int termCode, string requiredPermission, CancellationToken ct)
    {
        if (!await HasPermissionAsync(requiredPermission, ct))
        {
            return false;
        }

        var person = await _context.Persons
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.PersonId == personId && p.TermCode == termCode, ct);

        if (person == null)
        {
            return false;
        }

        var authorizedDepts = await GetAuthorizedDepartmentsAsync(ct);

        return IsInDepartments(person.EffortDept, person.ReportUnit, authorizedDepts);
    }

    /// <summary>
    /// Checks if the current user has access to a person's data based on department authorization.
    /// </summary>
    private async Task<bool> HasPersonAccessAsync(int personId, string requiredPermission, CancellationToken ct)
    {
        var user = _userHelper.GetCurrentUser();
        if (user == null)
        {
            return false;
        }

        if (await HasFullAccessAsync(ct))
        {
            return true;
        }

        if (!_userHelper.HasPermission(_rapsContext, user, requiredPermission))
        {
            return false;
        }

        var authorizedDepts = await GetAuthorizedDepartmentsAsync(ct);

        // Load person records then check in memory (ReportUnit can contain comma-separated values)
        var persons = await _context.Persons
            .AsNoTracking()
            .Where(p => p.PersonId == personId)
            .Select(p => new { p.EffortDept, p.ReportUnit })
            .ToListAsync(ct);

        return persons.Any(p => IsInDepartments(p.EffortDept, p.ReportUnit, authorizedDepts));
    }

    /// <summary>
    /// The in-memory form of <see cref="Helpers.EffortPersonQueryExtensions.InDepartments"/>.
    /// </summary>
    private static bool IsInDepartments(string effortDept, string? reportUnit, List<string> authorizedDepts) =>
        authorizedDepts.Contains(effortDept, StringComparer.OrdinalIgnoreCase)
        || HasMatchingReportUnit(reportUnit, authorizedDepts);

    /// <summary>
    /// Checks if any of the comma-separated report units match an authorized department.
    /// Handles edge cases: null/empty input, whitespace segments, and case-insensitive matching.
    /// Example: "DEPT1, , DEPT2 " matches if "dept1" or "dept2" are in authorizedDepts.
    /// </summary>
    private static bool HasMatchingReportUnit(string? reportUnit, List<string> authorizedDepts)
    {
        ArgumentNullException.ThrowIfNull(authorizedDepts);

        if (string.IsNullOrEmpty(reportUnit))
        {
            return false;
        }

        var units = reportUnit.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return units.Any(unit => authorizedDepts.Contains(unit, StringComparer.OrdinalIgnoreCase));
    }

    /// <inheritdoc />
    public async Task<bool> IsTermEditableAsync(int termCode, CancellationToken ct = default)
    {
        var term = await _context.Terms
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.TermCode == termCode, ct);

        if (term == null)
        {
            return false;
        }

        // Term is editable if status is "Opened" OR user has EditWhenClosed permission
        if (term.Status == "Opened")
        {
            return true;
        }

        return await HasPermissionAsync(EffortPermissions.EditWhenClosed, ct);
    }

    /// <inheritdoc />
    public Task<bool> HasPermissionAsync(string permission, CancellationToken ct = default)
    {
        var user = _userHelper.GetCurrentUser();
        if (user == null)
        {
            return Task.FromResult(false);
        }

        var hasPermission = _userHelper.HasPermission(_rapsContext, user, permission);
        return Task.FromResult(hasPermission);
    }
}
