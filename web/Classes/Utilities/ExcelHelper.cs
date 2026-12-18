using System.Text.RegularExpressions;
using ClosedXML.Excel;

namespace Viper.Classes.Utilities;

public record ExportFilenameOptions
{
    public required string ReportName { get; init; }
    public string? AcademicYear { get; init; }
    public string? Department { get; init; }
    public string? TermName { get; init; }
    public string? ClinicalType { get; init; }
    public string? InstructorName { get; init; }
    public int? StartYear { get; init; }
    public int? EndYear { get; init; }
    public string Extension { get; init; } = ".xlsx";
}

public static partial class ExcelHelper
{
    /// <summary>
    /// Prevent CSV/Excel formula injection (OWASP CWE-1236).
    /// Prefixes a leading apostrophe when the first character that is not whitespace or a control
    /// character is =, +, -, or @. Leading tabs, line breaks and spaces are skipped rather than
    /// trusted, because some spreadsheet apps strip them on import and then evaluate the formula.
    /// A value whose literal first character is already an apostrophe gets one more: ClosedXML
    /// treats a leading apostrophe as Excel's own "format as text" marker and drops it, so without
    /// this the value's own apostrophe would silently disappear.
    /// </summary>
    public static string SanitizeStringCell(string? value)
    {
        if (string.IsNullOrEmpty(value)) return value ?? string.Empty;
        if (value[0] == '\'') return "'" + value;
        var first = value.FirstOrDefault(c => !char.IsWhiteSpace(c) && !char.IsControl(c));
        return first is '=' or '+' or '-' or '@' ? "'" + value : value;
    }

    /// <summary>
    /// Save a workbook to a new stream, rewound so it can be returned as a file download.
    /// </summary>
    public static MemoryStream SaveToStream(XLWorkbook workbook)
    {
        var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;
        return stream;
    }

    /// <summary>
    /// Build a sanitized export filename from report metadata.
    /// Joins non-null tokens with hyphens and removes invalid filename characters.
    /// </summary>
    public static string BuildExportFilename(ExportFilenameOptions options)
    {
        var parts = new List<string> { options.ReportName };

        // AcademicYear and TermName are mutually exclusive time identifiers;
        // prefer AcademicYear when both are set to avoid duplicate segments.
        if (!string.IsNullOrWhiteSpace(options.AcademicYear)) parts.Add(options.AcademicYear);
        else if (!string.IsNullOrWhiteSpace(options.TermName)) parts.Add(options.TermName);
        if (!string.IsNullOrWhiteSpace(options.Department)) parts.Add(options.Department);
        if (!string.IsNullOrWhiteSpace(options.ClinicalType)) parts.Add(options.ClinicalType);
        if (!string.IsNullOrWhiteSpace(options.InstructorName)) parts.Add(options.InstructorName);
        if (options.StartYear.HasValue && options.EndYear.HasValue)
            parts.Add($"{options.StartYear}-{options.EndYear}");

        var joined = string.Join("-", parts);

        // Remove invalid filename characters
        var sanitized = InvalidFilenameCharsRegex().Replace(joined, "");

        // Collapse whitespace
        sanitized = WhitespaceRegex().Replace(sanitized, " ").Trim();

        if (string.IsNullOrWhiteSpace(sanitized)) sanitized = "Report";

        return sanitized + options.Extension;
    }

    /// <summary>
    /// Sanitize a string for use as an Excel worksheet name.
    /// Strips characters forbidden by Excel (<c>\ / ? * [ ] :</c>),
    /// collapses whitespace, and truncates to 31 characters.
    /// </summary>
    public static string SanitizeSheetName(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return "Sheet";

        var sanitized = InvalidSheetNameCharsRegex().Replace(name, "");
        // ClosedXML rejects a sheet name that begins or ends with an apostrophe, so one left by
        // truncation below must be trimmed too, not just one already at an edge of the title.
        sanitized = WhitespaceRegex().Replace(sanitized, " ").Trim().Trim('\'');

        if (sanitized.Length > 31)
        {
            sanitized = sanitized[..31].TrimEnd().TrimEnd('\'');
        }

        return string.IsNullOrWhiteSpace(sanitized) ? "Sheet" : sanitized;
    }

    [GeneratedRegex(@"[<>:""/\\|?*]")]
    private static partial Regex InvalidFilenameCharsRegex();

    [GeneratedRegex(@"[\\/?*\[\]:]")]
    private static partial Regex InvalidSheetNameCharsRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();
}
