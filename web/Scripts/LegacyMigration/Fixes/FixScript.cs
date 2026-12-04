using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.SqlServer.TransactSql.ScriptDom;

namespace Viper.Scripts.LegacyMigration.Fixes
{
    /// <summary>
    /// A fix file split into its sections: preview (what the fix would change), apply (the change) and
    /// verify (checks after a commit), each started by a "-- @preview", "-- @apply" or "-- @verify" line.
    /// A "-- @safeText: col1, col2" line names the text columns whose values may be written to output.
    /// Text before the first section is documentation and may hold only comments. These lines are found
    /// line by line before parsing, so they count even inside a /* */ comment or a multi-line string.
    ///
    /// The runner owns the transaction, so a section may not begin, commit, roll back or save one, and
    /// may not turn off row counts (SET NOCOUNT ON), which the runner compares between the dry run and
    /// the commit. Each section is one batch, since the runner sends it as one command.
    /// </summary>
    public sealed class FixScript
    {
        private static readonly Regex SectionLine = new(
            @"^\s*--\s*@(preview|apply|verify)\s*$", RegexOptions.IgnoreCase | RegexOptions.Compiled, TimeSpan.FromSeconds(1));

        private static readonly Regex SafeTextLine = new(
            @"^\s*--\s*@safeText\s*:(.*)$", RegexOptions.IgnoreCase | RegexOptions.Compiled, TimeSpan.FromSeconds(1));

        public string Preview { get; }

        public string Apply { get; }

        public string Verify { get; }

        /// <summary>
        /// Column names, compared ignoring case.
        /// </summary>
        public IReadOnlySet<string> SafeText { get; }

        /// <summary>
        /// Each section's statements that report row counts, for labeling the output; null for a section
        /// whose statements can't be matched to its counts (see FixStatements), empty for an absent one.
        /// </summary>
        public IReadOnlyList<FixStatement>? PreviewStatements { get; }

        public IReadOnlyList<FixStatement>? ApplyStatements { get; }

        public IReadOnlyList<FixStatement>? VerifyStatements { get; }

        private FixScript(Dictionary<string, (string Sql, IReadOnlyList<FixStatement>? Statements)> sections, IReadOnlySet<string> safeText)
        {
            (Preview, PreviewStatements) = Section(sections, "preview");
            (Apply, ApplyStatements) = Section(sections, "apply");
            (Verify, VerifyStatements) = Section(sections, "verify");
            SafeText = safeText;
        }

        private static (string Sql, IReadOnlyList<FixStatement>? Statements) Section(
            Dictionary<string, (string Sql, IReadOnlyList<FixStatement>? Statements)> sections, string name) =>
            sections.TryGetValue(name, out var section) ? section : (string.Empty, []);

        public static FixScript Load(string path)
        {
            if (!File.Exists(path))
            {
                throw new ArgumentException($"Fix file not found: {path}");
            }
            return Parse(File.ReadAllText(path), Path.GetFileName(path));
        }

        public static FixScript Parse(string text, string fileName)
        {
            var sections = new Dictionary<string, StringBuilder>(StringComparer.OrdinalIgnoreCase);
            var preamble = new StringBuilder();
            var safeText = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var current = preamble;
            var errors = new List<string>();

            var lines = text.Replace("\r\n", "\n").Split('\n');
            foreach (var line in lines)
            {
                var section = SectionLine.Match(line);
                if (section.Success)
                {
                    var name = section.Groups[1].Value.ToLowerInvariant();
                    if (sections.ContainsKey(name))
                    {
                        errors.Add($"the @{name} section appears more than once");
                    }
                    current = new StringBuilder();
                    sections[name] = current;
                    continue;
                }

                var safe = SafeTextLine.Match(line);
                if (safe.Success)
                {
                    foreach (var column in safe.Groups[1].Value.Split(',').Select(c => c.Trim()).Where(c => c.Length > 0))
                    {
                        safeText.Add(column);
                    }
                    continue;
                }

                current.Append(line).Append('\n');
            }

            if (!sections.TryGetValue("apply", out var applyBody) || applyBody.ToString().Trim().Length == 0)
            {
                errors.Add("the @apply section is missing or empty");
            }

            if (ParseSection(preamble.ToString(), "the text before the first section", errors) is { } preambleScript
                && preambleScript.Batches.Any(b => b.Statements.Count > 0))
            {
                errors.Add("the text before the first section holds SQL, which would never run; put it in a section");
            }

            var parsed = new Dictionary<string, (string Sql, IReadOnlyList<FixStatement>? Statements)>(StringComparer.OrdinalIgnoreCase);
            foreach (var (name, body) in sections)
            {
                var sql = body.ToString();
                var where = $"the @{name} section";
                if (ParseSection(sql, where, errors) is { } script)
                {
                    CheckSection(script, where, errors, WriteRefusal(name));
                    if (name == "apply" && sql.Trim().Length > 0 && !script.Batches.Any(b => b.Statements.Count > 0))
                    {
                        errors.Add("the @apply section holds only comments");
                    }
                    parsed[name] = (sql, FixStatements.Describe(script));
                }
            }

            if (errors.Count > 0)
            {
                throw new ArgumentException($"{fileName} cannot be run: {string.Join("; ", errors)}.");
            }

            return new FixScript(parsed, safeText);
        }

        /// <summary>
        /// The parsed SQL, or null after adding the first syntax error to errors.
        /// </summary>
        private static TSqlScript? ParseSection(string sql, string where, List<string> errors)
        {
            var parser = new TSql170Parser(true);
            using var reader = new StringReader(sql);
            var fragment = parser.Parse(reader, out var parseErrors);
            if (parseErrors.Count > 0)
            {
                var first = parseErrors[0];
                errors.Add($"{where} has a syntax error near line {first.Line}: {first.Message}");
                return null;
            }
            return (TSqlScript)fragment;
        }

        // Why a section may only read, or null when it may write.
        private static string? WriteRefusal(string section) => section switch
        {
            "preview" => "which would change what @apply sees in the dry run",
            "verify" => "which can change data after the commit",
            _ => null
        };

        private static void CheckSection(TSqlScript script, string where, List<string> errors, string? writeRefusal)
        {
            if (script.ScriptTokenStream.Any(t => t.TokenType == TSqlTokenType.Go))
            {
                errors.Add($"{where} uses GO, which only SQL client tools understand; each section runs as one command");
            }

            var visitor = new RefusedStatementVisitor(writeRefusal);
            script.Accept(visitor);
            errors.AddRange(visitor.Refused.Distinct().Select(refused => $"{where} {refused}"));
        }

        private sealed class RefusedStatementVisitor(string? writeRefusal) : TSqlFragmentVisitor
        {
            public List<string> Refused { get; } = [];

            public override void Visit(BeginTransactionStatement node) => Refused.Add("begins a transaction; the runner owns it");

            public override void Visit(CommitTransactionStatement node) => Refused.Add("commits; the runner owns the transaction");

            public override void Visit(RollbackTransactionStatement node) => Refused.Add("rolls back; the runner owns the transaction");

            public override void Visit(SaveTransactionStatement node) => Refused.Add("saves a transaction point; the runner owns the transaction");

            public override void Visit(PredicateSetStatement node)
            {
                if (node.IsOn && node.Options.HasFlag(SetOptions.NoCount))
                {
                    Refused.Add("turns on SET NOCOUNT, which hides the row counts the runner compares");
                }
            }

            public override void Visit(InsertStatement node) => RefuseWrite("INSERT");

            public override void Visit(UpdateStatement node) => RefuseWrite("UPDATE");

            public override void Visit(DeleteStatement node) => RefuseWrite("DELETE");

            public override void Visit(MergeStatement node) => RefuseWrite("MERGE");

            public override void Visit(TruncateTableStatement node) => RefuseWrite("TRUNCATE TABLE");

            public override void Visit(ExecuteStatement node) => RefuseWrite("EXEC");

            public override void Visit(SelectStatement node)
            {
                if (node.Into != null)
                {
                    RefuseWrite("SELECT ... INTO");
                }
            }

            // In a read-only section, anything else could change data or the schema.
            public override void Visit(TSqlStatement node)
            {
                if (writeRefusal != null && node is not (SelectStatement or DeclareVariableStatement or DeclareTableVariableStatement
                    or SetVariableStatement or IfStatement or WhileStatement or BeginEndBlockStatement or PrintStatement
                    or ThrowStatement or RaiseErrorStatement or PredicateSetStatement
                    or DataModificationStatement or TruncateTableStatement or ExecuteStatement))
                {
                    RefuseWrite(Keywords(node));
                }
            }

            // The statement's first two words, such as "DROP TABLE", for the message.
            private static string Keywords(TSqlStatement node) =>
                string.Join(" ", node.ScriptTokenStream
                    .Skip(node.FirstTokenIndex)
                    .Take(node.LastTokenIndex - node.FirstTokenIndex + 1)
                    .Where(t => t.TokenType is not (TSqlTokenType.WhiteSpace or TSqlTokenType.SingleLineComment or TSqlTokenType.MultilineComment))
                    .Take(2)
                    .Select(t => t.Text.ToUpperInvariant()));

            // Refuses a write in a section that may only read, saying why.
            private void RefuseWrite(string statement)
            {
                if (writeRefusal != null)
                {
                    Refused.Add($"uses {statement}, {writeRefusal}");
                }
            }
        }
    }
}
