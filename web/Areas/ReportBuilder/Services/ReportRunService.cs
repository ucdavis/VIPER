using System.Data.Common;
using System.Globalization;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Viper.Areas.ReportBuilder.Models;
using Viper.Areas.ReportBuilder.Models.Entities;
using Viper.Classes.Utilities;

namespace Viper.Areas.ReportBuilder.Services;

/// <summary>Runs a saved report for the signed-in user, on screen or for a download.</summary>
public interface IReportRunService
{
    /// <summary>
    /// One page of the report (or, for downloads, every row up to the cap). The user's view
    /// permission is checked before anything they sent is read.
    /// </summary>
    Task<ReportRunOutcome> RunAsync(string slug, ReportRunRequest request, ReportRunMode mode, CancellationToken ct);

    /// <summary>
    /// A page of a report that isn't saved yet, for the admin form's preview: admins only, a
    /// fixed page size, and not logged. A database error comes back with SQL Server's message.
    /// </summary>
    Task<ReportRunOutcome> PreviewAsync(ReportDefinition report, ReportRunRequest request, CancellationToken ct);
}

/// <summary>
/// Runs a report: finds it by slug, checks the user may view it, checks its source and columns
/// against the [report] catalog, binds the parameters, builds and runs the SQL, and logs the run,
/// including why it failed when the report itself is at fault.
/// Views are filtered, searched, sorted and paged in SQL. Procedures that take @Skip and @Take
/// page themselves; other procedures are read up to the row cap and searched, sorted and paged
/// here.
/// </summary>
public sealed class ReportRunService : IReportRunService
{
    /// <summary>The column a self-paging procedure returns its total row count in.</summary>
    internal const string TotalRowsColumn = "TotalRows";

    private const string DateFormat = "yyyy-MM-dd";

    private readonly ReportBuilderDbContext _context;
    private readonly IReportUserService _users;
    private readonly IReportSourceCatalogService _catalog;
    private readonly IReportChoiceService _choices;
    private readonly IReportQueryExecutor _executor;
    private readonly ILogger<ReportRunService> _logger;
    private readonly TimeProvider _clock;

    public ReportRunService(
        ReportBuilderDbContext context,
        IReportUserService users,
        IReportSourceCatalogService catalog,
        IReportChoiceService choices,
        IReportQueryExecutor executor,
        ILogger<ReportRunService> logger,
        TimeProvider? clock = null)
    {
        _context = context;
        _users = users;
        _catalog = catalog;
        _choices = choices;
        _executor = executor;
        _logger = logger;
        _clock = clock ?? TimeProvider.System;
    }

    public async Task<ReportRunOutcome> RunAsync(string slug, ReportRunRequest request, ReportRunMode mode, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        ReportCurrentUser? user = _users.GetCurrentUser();
        if (user is null)
        {
            return ReportRunOutcome.Fail(ReportRunStatus.Forbidden);
        }

        ReportDefinition? report;
        try
        {
            report = await ReportAccess.FindAsync(_context, slug, ct);
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "Report {Slug} failed to load", LogSanitizer.SanitizeString(slug));
            return ReportRunOutcome.Fail(ReportRunStatus.Unavailable, "The report couldn't be run. Try again later.");
        }

        if (report is null)
        {
            return ReportRunOutcome.Fail(ReportRunStatus.NotFound);
        }

        if (!ReportAccess.CanView(_users, report) || !AllowsMode(report, mode))
        {
            return ReportRunOutcome.Fail(ReportRunStatus.Forbidden);
        }

        return await ExecuteAsync(report, user, request, mode, logRun: true, ct);
    }

    public async Task<ReportRunOutcome> PreviewAsync(ReportDefinition report, ReportRunRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(report);
        ArgumentNullException.ThrowIfNull(request);
        ReportCurrentUser? user = _users.GetCurrentUser();
        if (user is null || !_users.HasPermission(ReportBuilderPermissions.Admin))
        {
            return ReportRunOutcome.Fail(ReportRunStatus.Forbidden);
        }

        report.Paginate = true;
        report.PageSize = ReportLimits.PreviewRows;
        return await ExecuteAsync(report, user, request with { PerPage = null }, ReportRunMode.Screen, logRun: false, ct);
    }

    private async Task<ReportRunOutcome> ExecuteAsync(
        ReportDefinition report,
        ReportCurrentUser user,
        ReportRunRequest request,
        ReportRunMode mode,
        bool logRun,
        CancellationToken ct)
    {
        long started = _clock.GetTimestamp();
        var attempt = new RunAttempt();
        ReportRunOutcome outcome;
        try
        {
            outcome = await RunReportAsync(report, request, mode, user, attempt, ct);
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "Report {ReportId} failed to run", report.Id);
            attempt.ErrorNumber = (ex as SqlException)?.Number;
            attempt.ErrorMessage = ex.Message;

            // Viewers get a general message; an admin previewing a draft sees SQL Server's reason.
            outcome = logRun
                ? ReportRunOutcome.Fail(ReportRunStatus.Unavailable, "The report couldn't be run. Try again later.")
                : ReportRunOutcome.Fail(ReportRunStatus.Unavailable, $"SQL Server couldn't run the report: {ex.Message}");
        }

        // A run that was cancelled tells nothing about the report; one the user sent bad values
        // for is the user's mistake, not the report's.
        if (logRun && !ct.IsCancellationRequested && (outcome.Result is not null || outcome.Status == ReportRunStatus.Unavailable))
        {
            await LogRunAsync(report, user, mode, attempt, outcome, _clock.GetElapsedTime(started), ct);
        }

        return outcome;
    }

    /// <summary>What a run got as far as, for the log: the values bound and any database error.</summary>
    private sealed class RunAttempt
    {
        public IReadOnlyList<BoundReportParameter> Parameters { get; set; } = [];
        public int? ErrorNumber { get; set; }
        public string? ErrorMessage { get; set; }
    }

    private async Task<ReportRunOutcome> RunReportAsync(
        ReportDefinition report,
        ReportRunRequest request,
        ReportRunMode mode,
        ReportCurrentUser user,
        RunAttempt attempt,
        CancellationToken ct)
    {
        ReportSourceDetail? source = await _catalog.GetSourceAsync(report.Source, ct);
        if (source is null)
        {
            return ReportRunOutcome.Fail(ReportRunStatus.Unavailable, "This report's data source is no longer available.");
        }

        IReadOnlyDictionary<string, IReadOnlyList<ReportChoice>> choices =
            await _choices.GetChoicesAsync(ParametersNeedingChoices(report.Parameters, request.Parameters), ct);
        ReportBindResult bound = ReportParameterBinder.Bind(report.Parameters, request.Parameters, user, choices);
        if (bound.Errors.Count > 0)
        {
            return ReportRunOutcome.Fail(ReportRunStatus.Invalid, [.. bound.Errors]);
        }

        attempt.Parameters = bound.Parameters;
        ReportRunOutcome outcome = Plan(report, source, request, mode, bound.Parameters, out RunPlan? plan);
        if (plan is null)
        {
            return outcome;
        }

        return new ReportRunOutcome
        {
            Status = ReportRunStatus.Ok,
            Result = source.Kind == ReportSourceKind.View
                ? await RunViewAsync(plan, ct)
                : await RunProcedureAsync(plan, ct),
            Details = new ReportRunDetails
            {
                Title = report.Title,
                SensitiveNotice = string.IsNullOrWhiteSpace(report.SensitiveNotice) ? null : report.SensitiveNotice.Trim(),
                PdfLandscape = report.PdfLandscape == true,
                Filters = DescribeFilters(report, bound.Parameters, choices),
            },
        };
    }

    /// <summary>
    /// The choice parameters a run actually needs the list for: one the request sent a value for,
    /// or - since <c>ReportParameterBinder.BindInput</c> falls back to it when the key is omitted
    /// - one with a configured default. An optional choice field the viewer left blank is skipped,
    /// so its view (up to <see cref="ReportLimits.MaxChoices"/> rows) isn't re-read on every page
    /// turn, sort or search.
    /// </summary>
    private static IEnumerable<ReportParameter> ParametersNeedingChoices(
        IEnumerable<ReportParameter> parameters, IReadOnlyDictionary<string, IReadOnlyList<string>> input)
    {
        var given = new HashSet<string>(input.Keys, StringComparer.OrdinalIgnoreCase);
        return parameters.Where(p => !string.IsNullOrWhiteSpace(p.Name)
            && (given.Contains(p.Name) || !string.IsNullOrWhiteSpace(p.DefaultValue)));
    }

    private static bool AllowsMode(ReportDefinition report, ReportRunMode mode)
    {
        return mode switch
        {
            ReportRunMode.ExportExcel => report.AllowExcel,
            ReportRunMode.ExportPdf => report.AllowPdf,
            _ => true,
        };
    }

    /// <summary>Everything a run needs, checked against the catalog and the request.</summary>
    private sealed record RunPlan
    {
        public required ReportSourceDetail Source { get; init; }
        public required IReadOnlyList<ReportResultColumn> Columns { get; init; }
        public required IReadOnlyList<BoundReportParameter> Parameters { get; init; }
        public string? SortColumn { get; init; }
        public bool SortDescending { get; init; }
        public string? Search { get; init; }
        public required bool Paginate { get; init; }
        public required int Page { get; init; }
        public required int PerPage { get; init; }
        public required TimeSpan Timeout { get; init; }

        public int Skip => (Page - 1) * PerPage;
    }

    private static ReportRunOutcome Plan(
        ReportDefinition report,
        ReportSourceDetail source,
        ReportRunRequest request,
        ReportRunMode mode,
        IReadOnlyList<BoundReportParameter> parameters,
        out RunPlan? plan)
    {
        plan = null;
        var known = new Dictionary<string, ReportSourceColumn>(StringComparer.OrdinalIgnoreCase);
        foreach (ReportSourceColumn column in source.Columns)
        {
            known.TryAdd(column.Name, column);
        }

        // A procedure whose result SQL Server couldn't describe has no known columns; its
        // columns are then taken on trust and a missing one shows as empty.
        bool checkColumns = known.Count > 0;

        List<ReportResultColumn> columns = [.. ReportAccess.VisibleColumns(report)
            .Select(c => known.TryGetValue(c.Name, out ReportSourceColumn? match) ? c with { Name = match.Name } : c)];
        if (columns.Count == 0)
        {
            return ReportRunOutcome.Fail(ReportRunStatus.Unavailable, "This report has no columns to show.");
        }

        string? missing = columns.Select(c => c.Name).FirstOrDefault(name => checkColumns && !known.ContainsKey(name));
        if (missing is not null)
        {
            return ReportRunOutcome.Fail(ReportRunStatus.Unavailable, $"The column '{missing}' is no longer in this report's data source.");
        }

        if (!TryMatchParameters(source, parameters, known, out IReadOnlyList<BoundReportParameter> matched, out string? stale))
        {
            return ReportRunOutcome.Fail(ReportRunStatus.Unavailable, $"The parameter '{stale}' is no longer in this report's data source.");
        }

        bool screen = mode == ReportRunMode.Screen;
        bool paginate = screen && ReportAccess.Paginates(report);

        // A procedure that pages itself in SQL hands back one page in its own order; the
        // viewer's search box and an explicit sort request can't reach rows it never returned.
        bool sqlPagedProcedure = paginate && source.Kind == ReportSourceKind.Procedure && source.PagesInSql;

        var errors = new List<string>();
        if (source.Kind == ReportSourceKind.Procedure)
        {
            CheckProcedureArguments(matched, errors);
        }

        (string? sortColumn, bool descending, bool sortMissing) = Sort(
            report, request, columns, known, checkColumns, source.Kind == ReportSourceKind.View, sqlPagedProcedure, errors);
        string? search = string.IsNullOrWhiteSpace(request.Search) ? null : request.Search.Trim();
        CheckSearch(search, sqlPagedProcedure, source, columns, errors);

        int perPage = ReportAccess.PageSize(report);
        if (paginate && request.PerPage is { } asked)
        {
            if (asked is < 1 or > ReportLimits.MaxPageSize)
            {
                errors.Add($"Rows per page must be between 1 and {ReportLimits.MaxPageSize}.");
            }

            perPage = asked;
        }

        if (paginate && !PageExists(request.Page, perPage, source.PagesInSql))
        {
            errors.Add("That page doesn't exist.");
        }

        if (errors.Count > 0)
        {
            return ReportRunOutcome.Fail(ReportRunStatus.Invalid, [.. errors]);
        }

        if (sortMissing)
        {
            return ReportRunOutcome.Fail(ReportRunStatus.Unavailable, $"The sort column '{report.OrderBy}' is no longer in this report's data source.");
        }

        plan = new RunPlan
        {
            Source = source,
            Columns = columns,
            Parameters = matched,
            SortColumn = sortColumn,
            SortDescending = descending,
            Search = search,
            Paginate = paginate,
            Page = paginate ? request.Page : 1,
            PerPage = perPage,
            Timeout = screen ? ReportLimits.ScreenTimeout : ReportLimits.ExportTimeout,
        };
        return new ReportRunOutcome { Status = ReportRunStatus.Ok };
    }

    /// <summary>
    /// Validates an explicit search request: it must fit the length limit, and the report must
    /// actually be searchable. A procedure that pages itself in SQL never is (its search box
    /// can't reach rows it never returned); a view needs at least one searchable shown column,
    /// or nothing would reach WhereClause's search condition (it's skipped when there are no
    /// search columns), so an explicit request would otherwise return unfiltered rows instead of
    /// the input error a search box the viewer never sees would give it.
    /// </summary>
    private static void CheckSearch(
        string? search, bool sqlPagedProcedure, ReportSourceDetail source, IReadOnlyList<ReportResultColumn> columns, List<string> errors)
    {
        if (search is null)
        {
            return;
        }

        if (search.Length > ReportLimits.MaxTextLength)
        {
            errors.Add($"Search text must be {ReportLimits.MaxTextLength} characters or fewer.");
        }
        else if (sqlPagedProcedure)
        {
            errors.Add("This report can't be searched.");
        }
        else if (source.Kind == ReportSourceKind.View && ReportAccess.SearchableColumns(columns, source).Count == 0)
        {
            errors.Add("This report can't be searched.");
        }
    }

    /// <summary>
    /// A procedure takes one value per parameter, so a multi-choice argument is passed as a
    /// single comma-joined string (see <c>ReportSqlBuilder.ScalarValue</c>); a selected value that
    /// itself contains a comma would collapse the boundary between it and its neighbors, so it's
    /// refused here rather than silently merged into the wrong choices.
    /// </summary>
    private static void CheckProcedureArguments(IReadOnlyList<BoundReportParameter> parameters, List<string> errors)
    {
        foreach (BoundReportParameter parameter in parameters.Where(p =>
            p.Value is IReadOnlyList<string> list && list.Any(v => v.Contains(',', StringComparison.Ordinal))))
        {
            errors.Add($"The parameter '{parameter.Name}' has a choice containing a comma, which this report's data source can't accept.");
        }
    }

    /// <summary>
    /// Whether a requested page could hold rows. A view or a procedure that pages itself in SQL
    /// has no row cap to enforce here (its page is read straight from the database); one that
    /// doesn't must be buffered up to the row cap, so a page past it can't hold rows. Either way
    /// the skip must fit an Int32.
    /// </summary>
    private static bool PageExists(int page, int perPage, bool pagesInSql)
    {
        if (page < 1)
        {
            return false;
        }

        long skip = (long)(page - 1) * perPage;
        return skip <= int.MaxValue && (pagesInSql || skip < ReportLimits.MaxRows);
    }

    /// <summary>
    /// The requested sort, which must be a visible sortable column, or else the report's default
    /// order. <c>Missing</c> is true when the default sort column is no longer in the source, or
    /// (for a view) is no longer a SQL-orderable type. An explicit request is refused for a
    /// procedure that pages itself in SQL.
    /// </summary>
    private static (string? Column, bool Descending, bool Missing) Sort(
        ReportDefinition report,
        ReportRunRequest request,
        IReadOnlyList<ReportResultColumn> columns,
        Dictionary<string, ReportSourceColumn> known,
        bool checkColumns,
        bool isView,
        bool sqlPagedProcedure,
        List<string> errors)
    {
        if (!string.IsNullOrWhiteSpace(request.SortBy))
        {
            if (sqlPagedProcedure)
            {
                errors.Add("This report's order is set by its data source and can't be changed.");
                return (null, false, false);
            }

            ReportResultColumn? column = columns.FirstOrDefault(c =>
                c.Sortable && string.Equals(c.Name, request.SortBy, StringComparison.OrdinalIgnoreCase));
            if (column is null || !IsOrderableColumn(column.Name, known, isView))
            {
                errors.Add("This report can't be sorted by that column.");
                return (null, false, false);
            }

            return (column.Name, request.SortDescending, false);
        }

        // A procedure that pages itself returns rows in its own order regardless of this
        // report's configured default, so a default sort no longer in the source can't block
        // the run the way it must for a buffered run or export, which do apply it.
        if (sqlPagedProcedure || string.IsNullOrWhiteSpace(report.OrderBy))
        {
            return (null, false, false);
        }

        string orderBy = report.OrderBy.Trim();
        bool descending = report.OrderByDescending == true;
        if (!checkColumns)
        {
            return (orderBy, descending, false);
        }

        return known.TryGetValue(orderBy, out ReportSourceColumn? match) && IsOrderableColumn(match.Name, known, isView)
            ? (match.Name, descending, false)
            : (null, false, true);
    }

    /// <summary>
    /// Whether a view can put this column in SQL's <c>ORDER BY</c>; a procedure sorts a buffered
    /// result in memory instead, so it has no such restriction. A name <paramref name="known"/>
    /// doesn't have is taken on trust, same as elsewhere when column metadata is unavailable.
    /// </summary>
    private static bool IsOrderableColumn(string name, Dictionary<string, ReportSourceColumn> known, bool isView)
    {
        return !isView || !known.TryGetValue(name, out ReportSourceColumn? column) || ReportSqlTypes.IsOrderable(column.SqlType);
    }

    /// <summary>
    /// Each parameter's name as the source spells it: a column for a view's filters, a supported
    /// parameter for a procedure. False, with the name, if one is no longer there.
    /// </summary>
    private static bool TryMatchParameters(
        ReportSourceDetail source,
        IReadOnlyList<BoundReportParameter> parameters,
        Dictionary<string, ReportSourceColumn> columns,
        out IReadOnlyList<BoundReportParameter> matched,
        out string? stale)
    {
        var names = source.Kind == ReportSourceKind.View
            ? columns.Keys.ToDictionary(name => name, StringComparer.OrdinalIgnoreCase)
            : source.Parameters.Where(p => p.IsSupported).Select(p => p.Name)
                .Distinct(StringComparer.OrdinalIgnoreCase).ToDictionary(name => name, StringComparer.OrdinalIgnoreCase);
        var list = new List<BoundReportParameter>();
        foreach (BoundReportParameter parameter in parameters)
        {
            if (!names.TryGetValue(parameter.Name, out string? name))
            {
                matched = [];
                stale = parameter.Name;
                return false;
            }

            list.Add(parameter with { Name = name });
        }

        matched = list;
        stale = null;
        return true;
    }

    private async Task<ReportRunResult> RunViewAsync(RunPlan plan, CancellationToken ct)
    {
        IReadOnlyList<string> textColumns = ReportAccess.SearchableColumns(plan.Columns, plan.Source);
        IReadOnlyList<string> orderableColumns = [.. plan.Columns
            .Where(c => plan.Source.Columns.Any(s => ReportSqlTypes.IsOrderable(s.SqlType) && string.Equals(s.Name, c.Name, StringComparison.OrdinalIgnoreCase)))
            .Select(c => c.Name)];
        ReportSqlCommand command = ReportSqlBuilder.BuildView(new ReportViewQuery
        {
            Source = plan.Source.Name,
            Columns = [.. plan.Columns.Select(c => c.Name)],
            Filters = plan.Parameters,
            SearchColumns = textColumns,
            OrderableColumns = orderableColumns,
            Search = plan.Search,
            SortColumn = plan.SortColumn,
            SortDescending = plan.SortDescending,
            Skip = plan.Paginate ? plan.Skip : null,
            Take = plan.Paginate ? plan.PerPage : null,
        });

        ReportQueryResult result = await _executor.QueryAsync(
            command, plan.Paginate ? plan.PerPage : ReportLimits.MaxRows, plan.Timeout, ct);
        IReadOnlyList<IReadOnlyDictionary<string, object?>> rows = Project(result.Rows, plan.Columns);
        return new ReportRunResult
        {
            Columns = plan.Columns,
            Rows = rows,
            Page = plan.Page,
            PerPage = plan.Paginate ? plan.PerPage : rows.Count,
            TotalRows = plan.Paginate ? result.TotalRows : rows.Count,
            Truncated = !plan.Paginate && result.Truncated,
        };
    }

    private async Task<ReportRunResult> RunProcedureAsync(RunPlan plan, CancellationToken ct)
    {
        // A procedure that takes @Skip/@Take needs them on every call, not only a paginated
        // screen run: a bounded window starting at zero, so a download or an unpaginated run
        // doesn't fall back to whatever the procedure defaults to (or fail outright if it must
        // have them).
        bool needsPagingArgs = plan.Source.PagesInSql;
        bool sqlPaged = plan.Paginate && needsPagingArgs;
        int? skip = null;
        int? take = null;
        if (needsPagingArgs)
        {
            skip = sqlPaged ? plan.Skip : 0;
            // One extra row past the cap, same as a view's TOP (MaxRows + 1): without it, the
            // procedure itself would never return the row the executor needs to see to mark the
            // result truncated.
            take = sqlPaged ? plan.PerPage : ReportLimits.MaxRows + 1;
        }

        ReportSqlCommand command = ReportSqlBuilder.BuildProcedure(plan.Source.Name, plan.Parameters, skip, take);
        ReportQueryResult result = await _executor.QueryAsync(
            command, sqlPaged ? plan.PerPage : ReportLimits.MaxRows, plan.Timeout, ct);

        if (sqlPaged)
        {
            // The procedure picks the page, so its own order stands; it reports the total in a TotalRows column.
            IReadOnlyList<IReadOnlyDictionary<string, object?>> page = Project(result.Rows, plan.Columns);
            return new ReportRunResult
            {
                Columns = plan.Columns,
                Rows = page,
                Page = plan.Page,
                PerPage = plan.PerPage,
                TotalRows = TotalFrom(result.Rows),
                Truncated = false,
            };
        }

        // Sorted before it's projected: the report's default sort column may not be one it shows.
        IEnumerable<IReadOnlyDictionary<string, object?>> sorted = result.Rows;
        if (plan.SortColumn is not null)
        {
            var comparer = new ReportValueComparer();
            sorted = plan.SortDescending
                ? sorted.OrderByDescending(row => Value(row, plan.SortColumn), comparer)
                : sorted.OrderBy(row => Value(row, plan.SortColumn), comparer);
        }

        List<IReadOnlyDictionary<string, object?>> projected = [.. Project([.. sorted], plan.Columns)];
        IEnumerable<IReadOnlyDictionary<string, object?>> rows = plan.Search is null
            ? projected
            : projected.Where(row => Matches(row, plan.Search));

        List<IReadOnlyDictionary<string, object?>> all = [.. rows];
        List<IReadOnlyDictionary<string, object?>> shown = plan.Paginate
            ? [.. all.Skip(plan.Skip).Take(plan.PerPage)]
            : all;
        return new ReportRunResult
        {
            Columns = plan.Columns,
            Rows = shown,
            Page = plan.Page,
            PerPage = plan.Paginate ? plan.PerPage : shown.Count,
            TotalRows = all.Count,
            Truncated = result.Truncated,
        };
    }

    /// <summary>Each row reduced to the report's columns, in order, keyed by column name.</summary>
    private static IReadOnlyList<IReadOnlyDictionary<string, object?>> Project(
        IReadOnlyList<IReadOnlyDictionary<string, object?>> rows, IReadOnlyList<ReportResultColumn> columns)
    {
        return [.. rows.Select(row =>
        {
            var projected = new Dictionary<string, object?>(columns.Count, StringComparer.OrdinalIgnoreCase);
            foreach (string name in columns.Select(column => column.Name))
            {
                projected[name] = Value(row, name);
            }

            return (IReadOnlyDictionary<string, object?>)projected;
        })];
    }

    private static object? Value(IReadOnlyDictionary<string, object?> row, string column)
    {
        return row.TryGetValue(column, out object? value) ? value : null;
    }

    private static bool Matches(IReadOnlyDictionary<string, object?> row, string search)
    {
        return row.Values.OfType<string>().Any(text => text.Contains(search, StringComparison.OrdinalIgnoreCase));
    }

    private static int? TotalFrom(IReadOnlyList<IReadOnlyDictionary<string, object?>> rows)
    {
        if (rows.Count == 0 || !rows[0].TryGetValue(TotalRowsColumn, out object? total) || total is null)
        {
            return null;
        }

        try
        {
            return Convert.ToInt32(total, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (ex is FormatException or InvalidCastException or OverflowException)
        {
            return null;
        }
    }

    /// <summary>Logs a run: the rows it returned, or why it failed.</summary>
    private async Task LogRunAsync(
        ReportDefinition report,
        ReportCurrentUser user,
        ReportRunMode mode,
        RunAttempt attempt,
        ReportRunOutcome outcome,
        TimeSpan duration,
        CancellationToken ct)
    {
        string? error = outcome.Result is not null
            ? null
            : attempt.ErrorMessage ?? string.Join(" ", outcome.Errors);
        _context.ReportRunLog.Add(new ReportRunLog
        {
            ReportId = report.Id,
            Action = mode switch
            {
                ReportRunMode.ExportExcel => ReportRunAction.ExportExcel,
                ReportRunMode.ExportPdf => ReportRunAction.ExportPdf,
                _ => ReportRunAction.Run,
            },
            LoginId = user.LoginId,
            RanOn = _clock.GetLocalNow().DateTime,
            Parameters = LoggedParameters(attempt.Parameters),
            RowsReturned = outcome.Result?.Rows.Count,
            DurationMs = (int)Math.Min(int.MaxValue, Math.Round(duration.TotalMilliseconds)),
            ErrorNumber = outcome.Result is null ? attempt.ErrorNumber : null,
            ErrorMessage = error is { Length: > ReportLimits.MaxErrorLength } ? error[..ReportLimits.MaxErrorLength] : error,
        });

        try
        {
            await _context.SaveChangesAsync(ct);
        }
        catch (Exception ex) when (ex is DbUpdateException or DbException)
        {
            // The user still gets their report (or its error); a missing log entry isn't worth
            // failing the request over.
            _logger.LogWarning(ex, "Couldn't log a run of report {ReportId}", report.Id);
        }
    }

    /// <summary>
    /// The values the user chose, labelled as on the form, for the heading of a download:
    /// dates as MM/dd/yyyy, choices by their labels, and true/false as Yes/No.
    /// </summary>
    private static IReadOnlyList<ReportAppliedFilter> DescribeFilters(
        ReportDefinition report,
        IReadOnlyList<BoundReportParameter> parameters,
        IReadOnlyDictionary<string, IReadOnlyList<ReportChoice>> choices)
    {
        var labels = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (ReportParameter definition in report.Parameters.Where(p => !string.IsNullOrWhiteSpace(p.Name)))
        {
            labels.TryAdd(definition.Name!, string.IsNullOrWhiteSpace(definition.Label) ? definition.Name! : definition.Label);
        }

        return [.. parameters.Where(p => p.FromUser).Select(parameter =>
        {
            Func<string, string?> choiceLabel = choices.TryGetValue(parameter.Name, out IReadOnlyList<ReportChoice>? list)
                ? ReportParameterBinder.ChoiceLookup(list, c => c.Label)
                : static _ => null;
            return new ReportAppliedFilter
            {
                Label = labels.GetValueOrDefault(parameter.Name, parameter.Name),
                Value = FilterValue(parameter.Value, choiceLabel),
            };
        })];
    }

    private static string FilterValue(object value, Func<string, string?> choiceLabel)
    {
        return value switch
        {
            DateTime date => ReportCellFormatter.Text(date, ReportColumnFormat.Date),
            bool flag => ReportCellFormatter.Text(flag, ReportColumnFormat.YesNo),
            IReadOnlyList<string> values => string.Join(", ", values.Select(v => choiceLabel(v) ?? v)),
            string text => choiceLabel(text) ?? text,
            _ => ReportCellFormatter.Text(value, ReportColumnFormat.Number),
        };
    }

    /// <summary>The values the user chose, as JSON; current-user values aren't repeated.</summary>
    private static string? LoggedParameters(IReadOnlyList<BoundReportParameter> parameters)
    {
        var values = new SortedDictionary<string, object>(StringComparer.OrdinalIgnoreCase);
        foreach (BoundReportParameter parameter in parameters.Where(p => p.FromUser))
        {
            values[parameter.Name] = parameter.Value switch
            {
                DateTime date => date.ToString(DateFormat, CultureInfo.InvariantCulture),
                decimal number => number.ToString(CultureInfo.InvariantCulture),
                bool flag => flag,
                IReadOnlyList<string> list => list,
                _ => Convert.ToString(parameter.Value, CultureInfo.InvariantCulture) ?? string.Empty,
            };
        }

        return values.Count == 0 ? null : JsonSerializer.Serialize(values);
    }

    /// <summary>
    /// Orders a column's values for in-memory sorting: empty values first, then by the values'
    /// own order, with text compared ignoring case.
    /// </summary>
    private sealed class ReportValueComparer : IComparer<object?>
    {
        public int Compare(object? x, object? y)
        {
            if (x is null || y is null)
            {
                return (x is null ? 0 : 1) - (y is null ? 0 : 1);
            }

            if (x is string a && y is string b)
            {
                return string.Compare(a, b, StringComparison.OrdinalIgnoreCase);
            }

            if (x.GetType() == y.GetType() && x is IComparable comparable)
            {
                return comparable.CompareTo(y);
            }

            return string.Compare(
                Convert.ToString(x, CultureInfo.InvariantCulture),
                Convert.ToString(y, CultureInfo.InvariantCulture),
                StringComparison.OrdinalIgnoreCase);
        }
    }
}
