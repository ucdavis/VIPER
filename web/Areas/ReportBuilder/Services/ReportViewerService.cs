using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Viper.Areas.ReportBuilder.Models;
using Viper.Areas.ReportBuilder.Models.Entities;

namespace Viper.Areas.ReportBuilder.Services;

/// <summary>The reports the signed-in user may view, and what the viewer needs to show one.</summary>
public interface IReportViewerService
{
    /// <summary>The reports the user may view, by area and then title.</summary>
    Task<IReadOnlyList<ReportCatalogItem>> GetCatalogAsync(CancellationToken ct);

    /// <summary>A report's form and columns; its view permission is checked first.</summary>
    Task<ReportDefinitionOutcome> GetDefinitionAsync(string slug, CancellationToken ct);
}

public sealed class ReportViewerService : IReportViewerService
{
    private readonly ReportBuilderDbContext _context;
    private readonly IReportUserService _users;
    private readonly IReportSourceCatalogService _catalog;
    private readonly IReportChoiceService _choices;
    private readonly ILogger<ReportViewerService> _logger;

    public ReportViewerService(
        ReportBuilderDbContext context,
        IReportUserService users,
        IReportSourceCatalogService catalog,
        IReportChoiceService choices,
        ILogger<ReportViewerService> logger)
    {
        _context = context;
        _users = users;
        _catalog = catalog;
        _choices = choices;
        _logger = logger;
    }

    public async Task<IReadOnlyList<ReportCatalogItem>> GetCatalogAsync(CancellationToken ct)
    {
        if (_users.GetCurrentUser() is null)
        {
            return [];
        }

        List<ReportDefinition> reports = await _context.Reports
            .AsNoTracking()
            .Include(r => r.Permissions)
            .Where(r => r.DeletedOn == null)
            .OrderBy(r => r.Area)
            .ThenBy(r => r.Title)
            .ToListAsync(ct);

        return [.. reports.Where(report => ReportAccess.CanView(_users, report)).Select(ReportBuilderMapper.ToCatalogItem)];
    }

    public async Task<ReportDefinitionOutcome> GetDefinitionAsync(string slug, CancellationToken ct)
    {
        if (_users.GetCurrentUser() is null)
        {
            return new ReportDefinitionOutcome { Status = ReportRunStatus.Forbidden };
        }

        ReportDefinition? report = await ReportAccess.FindAsync(_context, slug, ct);
        if (report is null)
        {
            return new ReportDefinitionOutcome { Status = ReportRunStatus.NotFound };
        }

        if (!ReportAccess.CanView(_users, report))
        {
            return new ReportDefinitionOutcome { Status = ReportRunStatus.Forbidden };
        }

        IReadOnlyList<ReportParameter> parameters = ReportAccess.UserParameters(report);
        IReadOnlyDictionary<string, IReadOnlyList<ReportChoice>> choices;
        try
        {
            choices = await _choices.GetChoicesAsync(parameters, ct);
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "Couldn't load the choices for report {ReportId}", report.Id);
            return new ReportDefinitionOutcome
            {
                Status = ReportRunStatus.Unavailable,
                Errors = ["This report's choices couldn't be loaded. Try again later."],
            };
        }

        // A required choice with nothing to choose from (its choices view was removed, or a
        // fixed list was emptied) can never be filled in; the form would demand a selection the
        // binder then always rejects. An optional one left empty is fine: nothing to pick means
        // nothing to filter on.
        ReportParameter? unavailableChoice = parameters.FirstOrDefault(p =>
            p.Required == true
            && p.Type is ReportParameterType.Choice or ReportParameterType.MultiChoice
            && choices.GetValueOrDefault(p.Name!, []).Count == 0);
        if (unavailableChoice is not null)
        {
            return new ReportDefinitionOutcome
            {
                Status = ReportRunStatus.Unavailable,
                Errors = [$"The '{(string.IsNullOrWhiteSpace(unavailableChoice.Label) ? unavailableChoice.Name : unavailableChoice.Label)}' choices aren't available right now."],
            };
        }

        bool paginate = ReportAccess.Paginates(report);
        ReportSourceDetail? source;
        try
        {
            source = await _catalog.GetSourceAsync(report.Source, ct);
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "Couldn't load the source metadata for report {ReportId}", report.Id);
            return new ReportDefinitionOutcome
            {
                Status = ReportRunStatus.Unavailable,
                Errors = ["This report's data source couldn't be loaded. Try again later."],
            };
        }

        // A procedure that pages itself in SQL hands back one page in its own order; the viewer
        // can't ask it for another sort or search rows it never returned (ReportRunService.Plan
        // rejects both for the same reason, at run time).
        bool sqlPagedProcedure = paginate && source is { Kind: ReportSourceKind.Procedure, PagesInSql: true };
        IReadOnlyList<ReportResultColumn> visibleColumns = ReportAccess.VisibleColumns(report);

        // A buffered procedure's search scans every string value in a row (ReportRunService.Matches),
        // not catalog metadata, so it still works even when SQL Server couldn't describe the
        // procedure's result columns; a view's search is a SQL LIKE restricted to known text columns.
        bool columnMetadataUnavailable = source is { Kind: ReportSourceKind.Procedure, ColumnsError: not null };
        bool canSearch = !sqlPagedProcedure
            && (columnMetadataUnavailable
                || ReportAccess.SearchableColumns(visibleColumns, source, requireSqlLike: source?.Kind == ReportSourceKind.View).Count > 0);

        return new ReportDefinitionOutcome
        {
            Status = ReportRunStatus.Ok,
            Definition = new ReportViewerDefinition
            {
                Slug = report.Slug,
                Title = report.Title,
                Description = report.Description,
                Area = report.Area,
                SensitiveNotice = string.IsNullOrWhiteSpace(report.SensitiveNotice) ? null : report.SensitiveNotice.Trim(),
                Paginate = paginate,
                PageSize = ReportAccess.PageSize(report),
                AllowExcel = report.AllowExcel,
                AllowPdf = report.AllowPdf,
                SortBy = string.IsNullOrWhiteSpace(report.OrderBy) ? null : report.OrderBy.Trim(),
                SortDescending = report.OrderByDescending == true,
                CanSort = !sqlPagedProcedure,
                CanSearch = canSearch,
                Columns = visibleColumns,
                Parameters = [.. parameters.Select(p => ToViewerParameter(p, choices))],
            },
        };
    }

    private static ReportViewerParameter ToViewerParameter(
        ReportParameter parameter, IReadOnlyDictionary<string, IReadOnlyList<ReportChoice>> choices)
    {
        ReportParameterType type = parameter.Type ?? ReportParameterType.Text;
        bool isChoice = type is ReportParameterType.Choice or ReportParameterType.MultiChoice;
        return new ReportViewerParameter
        {
            Name = parameter.Name!,
            Label = string.IsNullOrWhiteSpace(parameter.Label) ? parameter.Name! : parameter.Label,
            Type = type,
            Required = parameter.Required == true,
            DefaultValue = string.IsNullOrWhiteSpace(parameter.DefaultValue) ? null : parameter.DefaultValue.Trim(),
            Choices = isChoice ? choices.GetValueOrDefault(parameter.Name!, []) : null,
        };
    }
}
