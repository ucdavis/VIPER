using Viper.Areas.ReportBuilder.Models;

namespace Viper.Areas.ReportBuilder.Services;

/// <summary>Maps SQL Server type names to the kinds of value a report can show or take.</summary>
public static class ReportSqlTypes
{
    private static readonly Dictionary<string, ReportValueKind> Kinds = new(StringComparer.OrdinalIgnoreCase)
    {
        ["char"] = ReportValueKind.Text,
        ["varchar"] = ReportValueKind.Text,
        ["nchar"] = ReportValueKind.Text,
        ["nvarchar"] = ReportValueKind.Text,
        ["text"] = ReportValueKind.Text,
        ["ntext"] = ReportValueKind.Text,
        ["sysname"] = ReportValueKind.Text,
        ["xml"] = ReportValueKind.Text,
        ["tinyint"] = ReportValueKind.WholeNumber,
        ["smallint"] = ReportValueKind.WholeNumber,
        ["int"] = ReportValueKind.WholeNumber,
        ["bigint"] = ReportValueKind.WholeNumber,
        ["decimal"] = ReportValueKind.FractionalNumber,
        ["numeric"] = ReportValueKind.FractionalNumber,
        ["money"] = ReportValueKind.FractionalNumber,
        ["smallmoney"] = ReportValueKind.FractionalNumber,
        ["float"] = ReportValueKind.FractionalNumber,
        ["real"] = ReportValueKind.FractionalNumber,
        ["date"] = ReportValueKind.Date,
        ["datetime"] = ReportValueKind.DateTime,
        ["datetime2"] = ReportValueKind.DateTime,
        ["smalldatetime"] = ReportValueKind.DateTime,
        ["datetimeoffset"] = ReportValueKind.DateTime,
        ["time"] = ReportValueKind.Time,
        ["bit"] = ReportValueKind.Boolean,
        ["uniqueidentifier"] = ReportValueKind.UniqueId,
        ["binary"] = ReportValueKind.Binary,
        ["varbinary"] = ReportValueKind.Binary,
        ["image"] = ReportValueKind.Binary,
        ["timestamp"] = ReportValueKind.Binary,
        ["rowversion"] = ReportValueKind.Binary,
    };

    /// <summary>
    /// The kind of a type such as "nvarchar(50)" or "decimal(9,2)"; the length or precision is
    /// ignored. Unknown types (sql_variant, geography, ...) are <see cref="ReportValueKind.Other"/>.
    /// </summary>
    public static ReportValueKind KindOf(string? sqlType)
    {
        if (string.IsNullOrWhiteSpace(sqlType))
        {
            return ReportValueKind.Other;
        }

        int paren = sqlType.IndexOf('(', StringComparison.Ordinal);
        string baseType = (paren < 0 ? sqlType : sqlType[..paren]).Trim();
        return Kinds.TryGetValue(baseType, out ReportValueKind kind) ? kind : ReportValueKind.Other;
    }

    /// <summary>Whether a report can show or take values of this kind.</summary>
    public static bool IsSupported(ReportValueKind kind)
    {
        return kind is not (ReportValueKind.Binary or ReportValueKind.Other);
    }

    private static readonly HashSet<string> NotOrderable = new(StringComparer.OrdinalIgnoreCase) { "text", "ntext", "xml" };

    /// <summary>
    /// Whether a column of this SQL type can appear in an ORDER BY; SQL Server rejects
    /// <c>text</c>, <c>ntext</c> and <c>xml</c> there even though they can be shown or searched.
    /// </summary>
    public static bool IsOrderable(string? sqlType)
    {
        if (string.IsNullOrWhiteSpace(sqlType))
        {
            return true;
        }

        int paren = sqlType.IndexOf('(', StringComparison.Ordinal);
        string baseType = (paren < 0 ? sqlType : sqlType[..paren]).Trim();
        return !NotOrderable.Contains(baseType);
    }

    private static readonly HashSet<string> NotSearchable = new(StringComparer.OrdinalIgnoreCase) { "xml" };

    /// <summary>
    /// Whether a column of this SQL type can take <c>LIKE</c> directly; SQL Server rejects it
    /// against <c>xml</c> without an explicit conversion to text, which this report builder
    /// doesn't do, even though <see cref="KindOf"/> classifies xml as displayable text.
    /// </summary>
    public static bool IsSearchable(string? sqlType)
    {
        if (string.IsNullOrWhiteSpace(sqlType))
        {
            return true;
        }

        int paren = sqlType.IndexOf('(', StringComparison.Ordinal);
        string baseType = (paren < 0 ? sqlType : sqlType[..paren]).Trim();
        return !NotSearchable.Contains(baseType);
    }

    private static readonly HashSet<string> WideEnoughForPaging = new(StringComparer.OrdinalIgnoreCase) { "int", "bigint" };

    /// <summary>
    /// Whether a column of this SQL type can hold the skip/take values a report's own paging
    /// (and the one-past-the-cap read used for exports) may generate. <c>smallint</c>'s 32,767
    /// maximum can't hold <see cref="ReportLimits.MaxRows"/> + 1, let alone a deep page's skip.
    /// </summary>
    public static bool CanHoldPagingValues(string? sqlType)
    {
        if (string.IsNullOrWhiteSpace(sqlType))
        {
            return false;
        }

        int paren = sqlType.IndexOf('(', StringComparison.Ordinal);
        string baseType = (paren < 0 ? sqlType : sqlType[..paren]).Trim();
        return WideEnoughForPaging.Contains(baseType);
    }
}
