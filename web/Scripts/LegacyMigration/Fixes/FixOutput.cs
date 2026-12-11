using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace Viper.Scripts.LegacyMigration.Fixes
{
    /// <summary>
    /// The facts about a run that go at the top of run.txt.
    /// </summary>
    public sealed record FixRunInfo(
        string FixName, string Connection, string Environment, string Server, string Database, string RunBy, DateTime Started, bool Applying);

    /// <summary>
    /// The section a result set's CSV came from, and the CSV's line in the summary.
    /// </summary>
    public sealed record FixResultFile(string Section, string Line);

    /// <summary>
    /// Writes a run's folder: run.txt, and one CSV per result set. Text values are written only for
    /// columns the fix lists under @safeText; any other text is masked, so a fix can't put names or free
    /// text in the output by mistake. Numbers, dates and flags are written as they are.
    /// </summary>
    public static class FixOutput
    {
        public const string Masked = "<masked>";

        public static string FolderName(DateTime started, string fixName, bool applying) =>
            $"{started:yyyyMMdd-HHmmss}-{fixName}-{(applying ? "apply" : "dryrun")}";

        /// <summary>
        /// Writes (or rewrites) every file for the run so far, and returns run.txt's text. With
        /// dryRunWritten, the preview and dry-run CSVs already on disk are left alone, since the person
        /// may have them open, and a file Excel holds open can't be rewritten.
        /// </summary>
        public static string Write(string dir, FixRunInfo info, FixRunResult result, FixScript script, bool dryRunWritten = false)
        {
            Directory.CreateDirectory(dir);
            foreach (var (part, section) in Parts(result, script))
            {
                if (dryRunWritten && part.FilePrefix is "preview" or "apply-dryrun")
                {
                    continue;
                }
                for (var i = 0; i < section.ResultSets.Count; i++)
                {
                    LegacyMigrationScriptHelper.WriteCrlfFile(Path.Join(dir, $"{part.FilePrefix}-{i + 1}.csv"),
                        Csv(section.ResultSets[i], script.SafeText));
                }
            }

            var text = RunText(info, result, script);
            LegacyMigrationScriptHelper.WriteCrlfFile(Path.Join(dir, "run.txt"), text);
            return text;
        }

        public static string RunText(FixRunInfo info, FixRunResult result, FixScript script)
        {
            var text = new StringBuilder();
            text.AppendLine($"Fix:         {info.FixName}");
            text.AppendLine($"Connection:  {info.Connection} ({info.Environment})");
            text.AppendLine($"Database:    {info.Server}/{info.Database}");
            text.AppendLine($"Run by:      {info.RunBy}");
            text.AppendLine(CultureInfo.InvariantCulture, $"Started:     {info.Started:yyyy-MM-dd HH:mm:ss}");
            text.AppendLine($"Mode:        {(info.Applying ? "Apply" : "Dry run")}");
            text.AppendLine($"Outcome:     {OutcomeText(result)}");
            if (result.Message != null)
            {
                text.AppendLine($"             {result.Message}");
            }
            text.Append(Details(result, script));
            return text.ToString();
        }

        /// <summary>
        /// The row counts, result sets and masked columns, without the header: what the prompt before a
        /// commit shows about the dry run.
        /// </summary>
        public static string Details(FixRunResult result, FixScript script)
        {
            var text = new StringBuilder();
            foreach (var (part, section) in Parts(result, script).Where(p => p.Part.ShowCounts))
            {
                text.AppendLine();
                text.AppendLine($"{part.Title}, rows per statement:");
                text.Append(CountLines(section, part.Statements));
            }

            text.AppendLine();
            text.AppendLine("Result sets (one CSV each), by section:");
            var files = Files(result, script);
            if (files.Count == 0)
            {
                text.AppendLine("  (none)");
            }
            foreach (var section in files.GroupBy(f => f.Section))
            {
                text.AppendLine($"  {section.Key}:");
                foreach (var file in section)
                {
                    text.AppendLine($"    {file.Line}");
                }
            }

            var masked = MaskedColumns(result, script);
            if (masked.Count > 0)
            {
                text.AppendLine();
                text.AppendLine($"Masked text columns (not listed under @safeText): {string.Join(", ", masked)}");
            }
            return text.ToString();
        }

        /// <summary>
        /// Each CSV with its summary line. A result of one row and one column, such as a count to check,
        /// shows its value ("GroupsLeft = 0"); any other shows its size in CSV lines, kept apart from its
        /// description so the size isn't read as the answer.
        /// </summary>
        public static IReadOnlyList<FixResultFile> Files(FixRunResult result, FixScript script)
        {
            var files = new List<FixResultFile>();
            foreach (var (part, section) in Parts(result, script))
            {
                var labels = ResultSetLabels(section, part.Statements);
                for (var i = 0; i < section.ResultSets.Count; i++)
                {
                    var set = section.ResultSets[i];
                    var file = $"{part.FilePrefix}-{i + 1}.csv";
                    var label = labels != null ? $" {labels[i]}." : "";
                    var line = set.Rows.Count == 1 && set.Columns.Count == 1
                        ? $"{file}: {set.Columns[0]} = {SingleValue(set, script.SafeText)}.{label}"
                        : $"{file}, {Lines(set.Rows.Count)}{(label.Length > 0 ? ":" + label : ".")}";
                    files.Add(new FixResultFile(part.Title, line));
                }
            }
            return files;
        }

        private static string SingleValue(FixResultSet set, IReadOnlySet<string> safeText)
        {
            var value = set.Rows[0][0];
            return value == null ? "NULL" : Value(value, set.IsText[0] && !safeText.Contains(set.Columns[0]));
        }

        private static string Lines(int count) =>
            $"{count.ToString("N0", CultureInfo.InvariantCulture)} {(count == 1 ? "line" : "lines")}";

        public static string Csv(FixResultSet set, IReadOnlySet<string> safeText)
        {
            var text = new StringBuilder();
            text.AppendLine(string.Join(",", set.Columns.Select(Field)));
            foreach (var row in set.Rows)
            {
                var fields = row.Select((value, i) =>
                    value == null ? "" : Field(Value(value, set.IsText[i] && !safeText.Contains(set.Columns[i]))));
                text.AppendLine(string.Join(",", fields));
            }
            return text.ToString();
        }

        /// <summary>
        /// One line per statement count, labeled with its statement when the counts match the statements.
        /// </summary>
        private static string CountLines(FixSectionResult section, IReadOnlyList<FixStatement>? statements)
        {
            var counts = section.StatementCounts;
            if (counts.Count == 0)
            {
                return "  (no statement reported a row count)" + Environment.NewLine;
            }

            var labeled = statements != null && statements.Count == counts.Count;
            var text = new StringBuilder();
            for (var i = 0; i < counts.Count; i++)
            {
                var label = labeled ? $"{statements![i].Label}: " : "";
                text.AppendLine($"  {i + 1}. {label}{Rows(counts[i])}");
            }
            if (!labeled)
            {
                text.AppendLine("  (statement names not shown: the counts couldn't be matched to the fix's statements)");
            }
            return text.ToString();
        }

        /// <summary>
        /// The label of the statement behind each result set, or null when they can't be matched.
        /// </summary>
        private static List<string>? ResultSetLabels(FixSectionResult section, IReadOnlyList<FixStatement>? statements)
        {
            var returning = statements?.Where(s => s.ReturnsRows).Select(s => s.Label).ToList();
            return returning != null && returning.Count == section.ResultSets.Count ? returning : null;
        }

        private static string Rows(int count) =>
            $"{count.ToString("N0", CultureInfo.InvariantCulture)} {(count == 1 ? "row" : "rows")}";

        private static string Value(object? value, bool mask) => value switch
        {
            null => "",
            _ when mask => Masked,
            DateTime d => d.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture),
            bool b => b ? "1" : "0",
            IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
            _ => value.ToString() ?? ""
        };

        private static string Field(string value) =>
            value.Length == 0 || value.IndexOfAny([',', '"', '\r', '\n']) >= 0
                ? $"\"{value.Replace("\"", "\"\"")}\""
                : value;

        private static IReadOnlyList<string> MaskedColumns(FixRunResult result, FixScript script) =>
            Parts(result, script)
                .SelectMany(p => p.Result.ResultSets)
                .SelectMany(set => set.Columns.Where((column, i) => set.IsText[i] && !script.SafeText.Contains(column)))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Order(StringComparer.OrdinalIgnoreCase)
                .ToList();

        private sealed record Part(string FilePrefix, string Title, bool ShowCounts, IReadOnlyList<FixStatement>? Statements);

        /// <summary>
        /// The sections that ran, in order. Counts are shown for apply only, since those are what the
        /// runner compares.
        /// </summary>
        private static IEnumerable<(Part Part, FixSectionResult Result)> Parts(FixRunResult result, FixScript script)
        {
            if (result.Preview != null)
            {
                yield return (new Part("preview", "Preview (what the fix would change)", false, script.PreviewStatements), result.Preview);
            }
            if (result.DryRunApply != null)
            {
                yield return (new Part("apply-dryrun", "Apply, dry run (rolled back)", true, script.ApplyStatements), result.DryRunApply);
            }
            if (result.Apply != null)
            {
                var title = result.Outcome switch
                {
                    FixRunOutcome.Committed or FixRunOutcome.VerifyFailed => "Apply, committed",
                    FixRunOutcome.CommitUncertain => "Apply, commit uncertain",
                    _ => "Apply, rolled back"
                };
                yield return (new Part("apply", title, true, script.ApplyStatements), result.Apply);
            }
            if (result.Verify != null)
            {
                yield return (new Part("verify", "Verify (after the commit)", false, script.VerifyStatements), result.Verify);
            }
        }

        private static string OutcomeText(FixRunResult result) => result.Outcome switch
        {
            FixRunOutcome.DryRun => "Dry run, rolled back. Nothing was changed.",
            FixRunOutcome.Committed => "Committed.",
            FixRunOutcome.Canceled => "Not committed (not confirmed).",
            FixRunOutcome.NothingToChange => "Nothing to change, so nothing was committed.",
            FixRunOutcome.CountsChanged => "Not committed (counts changed since the dry run).",
            FixRunOutcome.Failed => "Failed.",
            FixRunOutcome.CommitUncertain => "Commit failed; it may or may not have taken effect.",
            FixRunOutcome.VerifyFailed => "Committed, but the verify section failed.",
            _ => result.Outcome.ToString()
        };
    }
}
