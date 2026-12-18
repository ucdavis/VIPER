using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Viper.Areas.ReportBuilder.Models;

namespace Viper.Areas.ReportBuilder.Services;

/// <summary>A SQL statement and its parameter values, ready for the query executor.</summary>
public sealed record ReportSqlCommand
{
    public required string Text { get; init; }

    /// <summary>A second statement returning the total row count, for paged views.</summary>
    public string? CountText { get; init; }

    public required IReadOnlyDictionary<string, object> Parameters { get; init; }
}

/// <summary>
/// A filter's value list, passed as one JSON-array parameter instead of one parameter per value
/// so a handful of multi-choice filters can't add up to SQL Server's 2,100-parameter limit.
/// </summary>
public sealed record ReportJsonListParameter
{
    public required string Json { get; init; }
}

/// <summary>What to read from a view: columns, filters, search, order and paging.</summary>
public sealed record ReportViewQuery
{
    public required string Source { get; init; }
    public required IReadOnlyList<string> Columns { get; init; }
    public IReadOnlyList<BoundReportParameter> Filters { get; init; } = [];

    /// <summary>Text columns the search looks in.</summary>
    public IReadOnlyList<string> SearchColumns { get; init; } = [];

    /// <summary>
    /// The shown columns SQL Server can order by; a report with no explicit sort falls back to
    /// these instead of all shown columns, since <c>text</c>/<c>ntext</c>/<c>xml</c> columns
    /// aren't valid in ORDER BY even though they can be displayed.
    /// </summary>
    public IReadOnlyList<string> OrderableColumns { get; init; } = [];

    public string? Search { get; init; }
    public string? SortColumn { get; init; }
    public bool SortDescending { get; init; }

    /// <summary>Rows to skip and take for one page; both null to read up to <see cref="MaxRows"/>.</summary>
    public int? Skip { get; init; }

    public int? Take { get; init; }

    /// <summary>The cap when not paging. One extra row is read so the caller can tell it was hit.</summary>
    public int MaxRows { get; init; } = ReportLimits.MaxRows;
}

/// <summary>
/// Writes the SQL that reads a report. Object, column and parameter names come only from the
/// saved report, already checked against the [report] catalog, and are always bracket-quoted;
/// every value is a SQL parameter, never part of the SQL text.
/// </summary>
public static partial class ReportSqlBuilder
{
    internal const string SkipParameter = "@__skip";
    internal const string TakeParameter = "@__take";
    internal const string TopParameter = "@__top";
    internal const string SearchParameter = "@__search";

    private const char LikeEscape = '\\';

    /// <summary>The SELECT (and, when paged, the COUNT) for a view.</summary>
    public static ReportSqlCommand BuildView(ReportViewQuery query)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (query.Columns.Count == 0)
        {
            throw new ArgumentException("A report needs at least one column.", nameof(query));
        }

        var parameters = new Dictionary<string, object>(StringComparer.Ordinal);
        string where = WhereClause(query, parameters);
        string source = Qualified(query.Source);
        string columns = string.Join(", ", query.Columns.Select(Quote));
        string direction = query.SortDescending ? "DESC" : "ASC";
        // Paged queries need a real order so OFFSET/FETCH doesn't skip or repeat rows across
        // pages; with no explicit sort, the shown orderable columns give a stable one. A
        // text/ntext/xml column can be shown but SQL Server rejects it in ORDER BY, so it's
        // excluded even when it would otherwise help with stability.
        string orderBy;
        if (query.SortColumn is not null)
        {
            // The chosen column alone may not be unique, which would let OFFSET/FETCH repeat or
            // skip rows across pages when SQL Server breaks a tie differently each time; the
            // other orderable columns make the order - and so the paging - deterministic, same
            // as the no-sort branch below already relies on.
            IEnumerable<string> tieBreakers = query.OrderableColumns
                .Where(c => !string.Equals(c, query.SortColumn, StringComparison.OrdinalIgnoreCase))
                .Select(Quote);
            orderBy = $"ORDER BY {string.Join(", ", [$"{Quote(query.SortColumn)} {direction}", .. tieBreakers])}";
        }
        else if (query.OrderableColumns.Count > 0)
        {
            orderBy = $"ORDER BY {string.Join(", ", query.OrderableColumns.Select(Quote))}";
        }
        else if (query.Skip is not null && query.Take is not null)
        {
            // OFFSET/FETCH requires an ORDER BY; nothing shown can serve as one, so this page's
            // order is left to SQL Server rather than failing the query outright.
            orderBy = "ORDER BY (SELECT NULL)";
        }
        else
        {
            orderBy = string.Empty;
        }

        if (query.Skip is { } skip && query.Take is { } take)
        {
            parameters[SkipParameter] = skip;
            parameters[TakeParameter] = take;
            return new ReportSqlCommand
            {
                Text = $"SELECT {columns} FROM {source}{where} {orderBy} OFFSET {SkipParameter} ROWS FETCH NEXT {TakeParameter} ROWS ONLY",
                CountText = $"SELECT COUNT(*) FROM {source}{where}",
                Parameters = parameters,
            };
        }

        parameters[TopParameter] = query.MaxRows + 1;
        return new ReportSqlCommand
        {
            Text = $"SELECT TOP ({TopParameter}) {columns} FROM {source}{where} {orderBy}",
            Parameters = parameters,
        };
    }

    /// <summary>
    /// The EXEC for a procedure. Skip and take are passed only to procedures that page in SQL;
    /// their names are the catalog's <c>@Skip</c> and <c>@Take</c>.
    /// </summary>
    public static ReportSqlCommand BuildProcedure(
        string source, IReadOnlyList<BoundReportParameter> arguments, int? skip = null, int? take = null)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        var parameters = new Dictionary<string, object>(StringComparer.Ordinal);
        var assignments = new List<string>();
        for (int i = 0; i < arguments.Count; i++)
        {
            string placeholder = Placeholder(i);
            assignments.Add($"{ParameterName(arguments[i].Name)} = {placeholder}");
            parameters[placeholder] = ScalarValue(arguments[i]);
        }

        if (skip is { } skipRows && take is { } takeRows)
        {
            assignments.Add($"@{ReportSourceCatalogService.SkipParameter} = {SkipParameter}");
            assignments.Add($"@{ReportSourceCatalogService.TakeParameter} = {TakeParameter}");
            parameters[SkipParameter] = skipRows;
            parameters[TakeParameter] = takeRows;
        }

        string call = $"EXEC {Qualified(source)}";
        return new ReportSqlCommand
        {
            Text = assignments.Count == 0 ? call : $"{call} {string.Join(", ", assignments)}",
            Parameters = parameters,
        };
    }

    /// <summary>The value and label columns of a choice list's view, ordered by label.</summary>
    public static ReportSqlCommand BuildChoices(string source)
    {
        return new ReportSqlCommand
        {
            Text = $"SELECT TOP ({TopParameter}) [Value], [Label] FROM {Qualified(source)} ORDER BY [Label]",
            Parameters = new Dictionary<string, object> { [TopParameter] = ReportLimits.MaxChoices },
        };
    }

    /// <summary>A name in brackets, with any closing bracket doubled.</summary>
    public static string Quote(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        return $"[{name.Replace("]", "]]", StringComparison.Ordinal)}]";
    }

    private static string Qualified(string source)
    {
        return $"{Quote(ReportBuilderDbContext.Schema)}.{Quote(source)}";
    }

    private static string WhereClause(ReportViewQuery query, Dictionary<string, object> parameters)
    {
        var conditions = new List<string>();
        for (int i = 0; i < query.Filters.Count; i++)
        {
            conditions.Add(Condition(query.Filters[i], Placeholder(i), parameters));
        }

        if (!string.IsNullOrWhiteSpace(query.Search) && query.SearchColumns.Count > 0)
        {
            parameters[SearchParameter] = ContainsPattern(query.Search.Trim());
            conditions.Add("(" + string.Join(" OR ", query.SearchColumns.Select(c => Like(Quote(c), SearchParameter))) + ")");
        }

        return conditions.Count == 0 ? string.Empty : " WHERE " + string.Join(" AND ", conditions);
    }

    private static string Condition(BoundReportParameter filter, string placeholder, Dictionary<string, object> parameters)
    {
        string column = Quote(filter.Name);
        if (filter.Value is IReadOnlyList<string> list)
        {
            return InList(column, placeholder, list, parameters);
        }

        ReportFilterOperator op = filter.Operator ?? ReportFilterOperator.Equals;
        switch (op)
        {
            case ReportFilterOperator.Contains:
                parameters[placeholder] = ContainsPattern(Convert.ToString(filter.Value, CultureInfo.InvariantCulture) ?? string.Empty);
                return Like(column, placeholder);
            case ReportFilterOperator.From:
                parameters[placeholder] = filter.Value;
                return $"{column} >= {placeholder}";
            case ReportFilterOperator.To when filter.Value is DateTime date:
                {
                    // 9999-12-31 has no following day, so there's no upper bound left to add: the
                    // executor sends a DateTime parameter as SqlDbType.Date, which would truncate
                    // an inclusive bound's time and wrongly exclude a datetime2 row later that day.
                    // A row's own date can't be later than that anyway, so only NULL needs
                    // excluding here, same as every other date comparison already does.
                    if (date.Date == DateTime.MaxValue.Date)
                    {
                        return $"{column} IS NOT NULL";
                    }

                    parameters[placeholder] = date.Date.AddDays(1);
                    return $"{column} < {placeholder}";
                }

            case ReportFilterOperator.To:
                parameters[placeholder] = filter.Value;
                return $"{column} <= {placeholder}";
            case ReportFilterOperator.Equals when filter.Value is DateTime date:
                {
                    // A date column may carry a time of day; a date filter matches the whole day.
                    parameters[placeholder] = date.Date;
                    if (date.Date == DateTime.MaxValue.Date)
                    {
                        return $"{column} >= {placeholder}";
                    }

                    string endPlaceholder = placeholder + "_end";
                    parameters[endPlaceholder] = date.Date.AddDays(1);
                    return $"{column} >= {placeholder} AND {column} < {endPlaceholder}";
                }

            case ReportFilterOperator.In:
                return InList(column, placeholder, [Convert.ToString(filter.Value, CultureInfo.InvariantCulture) ?? string.Empty], parameters);
            default:
                parameters[placeholder] = filter.Value;
                return $"{column} = {placeholder}";
        }
    }

    /// <summary>
    /// One value per selected item would risk SQL Server's 2,100-parameter limit across several
    /// large filters, so the list goes as a single JSON-array parameter instead.
    /// </summary>
    private static string InList(string column, string placeholder, IReadOnlyList<string> values, Dictionary<string, object> parameters)
    {
        parameters[placeholder] = new ReportJsonListParameter { Json = JsonSerializer.Serialize(values) };
        return $"{column} IN (SELECT [value] FROM OPENJSON({placeholder}))";
    }

    private static string Like(string column, string placeholder)
    {
        return $"{column} LIKE {placeholder} ESCAPE '{LikeEscape}'";
    }

    /// <summary>%text%, with LIKE's own wildcards in the text escaped so they match literally.</summary>
    internal static string ContainsPattern(string text)
    {
        var escaped = new StringBuilder(text.Length + 2).Append('%');
        foreach (char c in text)
        {
            if (c is '%' or '_' or '[' or LikeEscape)
            {
                escaped.Append(LikeEscape);
            }

            escaped.Append(c);
        }

        return escaped.Append('%').ToString();
    }

    private static object ScalarValue(BoundReportParameter argument)
    {
        // A procedure takes one value per parameter, so a multi-choice list is passed comma-separated.
        return argument.Value is IReadOnlyList<string> list ? string.Join(",", list) : argument.Value;
    }

    private static string Placeholder(int index)
    {
        return string.Create(CultureInfo.InvariantCulture, $"@p{index}");
    }

    /// <summary>
    /// A procedure parameter name for EXEC. Names come from sys.parameters, but they can't be
    /// bracket-quoted, so anything other than a plain identifier is refused.
    /// </summary>
    private static string ParameterName(string name)
    {
        string bare = name.TrimStart('@');
        if (!IdentifierPattern().IsMatch(bare))
        {
            throw new ArgumentException($"'{bare}' is not a valid parameter name.", nameof(name));
        }

        return "@" + bare;
    }

    /// <summary>
    /// Whether a procedure parameter's bare name (without its leading '@') is one this builder
    /// can send in an EXEC call. SQL Server allows parameter names <see cref="ReportSqlBuilder"/>
    /// doesn't (Unicode letters, for instance), so the catalog marks such a parameter unsupported
    /// with this same check, rather than letting an admin save a report that fails at run time.
    /// </summary>
    internal static bool IsValidParameterName(string bareName)
    {
        return IdentifierPattern().IsMatch(bareName);
    }

    [GeneratedRegex(@"^[A-Za-z_][A-Za-z0-9_]*\z", RegexOptions.None, matchTimeoutMilliseconds: 100)]
    private static partial Regex IdentifierPattern();
}
