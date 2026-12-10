using Viper.Scripts.LegacyMigration.Fixes;

namespace Viper.test.LegacyMigration;

/// <summary>
/// Tests what a fix run writes. Text is written only for columns the fix lists under @safeText and is
/// masked otherwise, while numbers, dates and flags are written as they are. run.txt says what happened
/// and labels each row count and result set with its statement. SQL Server's own error messages are
/// withheld, leaving the error number and line.
/// </summary>
[InvariantCulture]
public class FixOutputTests
{
    private static readonly FixResultSet Rows = new(
        ["Id", "role", "LastName", "Evaluator", "Modified"],
        [false, true, true, false, false],
        [
            [17411143, "Faculty", "Smith", true, new DateTime(2026, 9, 8, 14, 0, 44, 123, DateTimeKind.Local)],
            [17411144, null, "Jones, \"Jr\"", false, null],
        ]);

    private static readonly HashSet<string> SafeRole = new(["ROLE"], StringComparer.OrdinalIgnoreCase);

    // Shaped like ClinicalScheduler's 03 fix: a preview SELECT under a comment, then a table-variable
    // insert and an aliased DELETE with OUTPUT.
    private static readonly FixScript Script = FixScript.Parse("""
        -- @safeText: role
        -- @preview
        -- Every row in a duplicate group and what the fix does to it. More detail here.
        SELECT 1 AS Id;
        -- @apply
        DECLARE @Groups TABLE (Id int);
        INSERT INTO @Groups (Id) SELECT 1;
        DELETE sc
        OUTPUT deleted.id
        FROM ClinicalScheduler.dbo.ServiceChief AS sc
        INNER JOIN @Groups AS g ON g.Id = sc.id;
        """, "fix.sql");

    [Fact]
    public void Csv_TextNotDeclaredSafe_IsMasked()
    {
        var csv = FixOutput.Csv(Rows, SafeRole);

        Assert.DoesNotContain("Smith", csv);
        Assert.DoesNotContain("Jones", csv);
        Assert.Contains(FixOutput.Masked, csv);
    }

    [Fact]
    public void Csv_SafeTextNumbersDatesAndFlags_AreWrittenAsTheyAre()
    {
        var lines = FixOutput.Csv(Rows, SafeRole).Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);

        Assert.Equal("Id,role,LastName,Evaluator,Modified", lines[0]);
        Assert.Equal("17411143,Faculty,<masked>,1,2026-09-08 14:00:44.123", lines[1]);
        Assert.Equal("17411144,,<masked>,0,", lines[2]);
    }

    [Fact]
    public void Csv_SafeTextWithCommaOrQuote_IsQuoted()
    {
        var set = new FixResultSet(["Name"], [true], [["Jones, \"Jr\""]]);

        var csv = FixOutput.Csv(set, new HashSet<string>(["Name"], StringComparer.OrdinalIgnoreCase));

        Assert.Contains("\"Jones, \"\"Jr\"\"\"", csv);
    }

    [Fact]
    public void Csv_NullAndEmptyText_AreToldApart()
    {
        var set = new FixResultSet(["role"], [true], [[null], [""]]);

        var csv = FixOutput.Csv(set, new HashSet<string>(["role"], StringComparer.OrdinalIgnoreCase));

        Assert.Equal(["role", "", "\"\""], csv.Split(Environment.NewLine)[..3]);
    }

    [Fact]
    public void Csv_DecimalTooLargeForDotNet_IsWrittenAsItsDigits()
    {
        // A decimal(38) value past .NET's decimal arrives as its text (AnalysisDatabase.ValueOf).
        const string digits = "12345678901234567890123456789012345678";
        var set = new FixResultSet(["Total"], [false], [[digits]]);

        var csv = FixOutput.Csv(set, new HashSet<string>());

        Assert.Equal(["Total", digits], csv.Split(Environment.NewLine)[..2]);
    }

    [Fact]
    public void Write_WritesRunTxtAndOneCsvPerResultSet_ListingMaskedColumns()
    {
        var dir = Path.Join(Path.GetTempPath(), $"fix-output-{Guid.NewGuid():N}");
        try
        {
            var section = new FixSectionResult([Rows], [1, 1]);
            var result = new FixRunResult(FixRunOutcome.Committed, section, section, section, null, null);

            var text = FixOutput.Write(dir, Info(applying: true), result, Script);

            Assert.True(File.Exists(Path.Join(dir, "run.txt")));
            Assert.True(File.Exists(Path.Join(dir, "preview-1.csv")));
            Assert.True(File.Exists(Path.Join(dir, "apply-dryrun-1.csv")));
            Assert.True(File.Exists(Path.Join(dir, "apply-1.csv")));
            Assert.False(File.Exists(Path.Join(dir, "verify-1.csv")));
            Assert.Contains("Outcome:     Committed.", text);
            Assert.Contains("Masked text columns (not listed under @safeText): LastName", text);
            Assert.DoesNotContain("Smith", File.ReadAllText(Path.Join(dir, "apply-1.csv")));
        }
        finally
        {
            if (Directory.Exists(dir))
            {
                Directory.Delete(dir, recursive: true);
            }
        }
    }

    [Fact]
    public void Write_AfterTheDryRunWasWritten_LeavesItsFilesAndWritesTheRest()
    {
        var dir = Path.Join(Path.GetTempPath(), $"fix-output-{Guid.NewGuid():N}");
        try
        {
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Join(dir, "preview-1.csv"), "dry run copy");
            File.WriteAllText(Path.Join(dir, "apply-dryrun-1.csv"), "dry run copy");
            var section = new FixSectionResult([Rows], [1, 1]);
            var result = new FixRunResult(FixRunOutcome.Committed, section, section, section, null, null);

            var text = FixOutput.Write(dir, Info(applying: true), result, Script, dryRunWritten: true);

            Assert.Equal("dry run copy", File.ReadAllText(Path.Join(dir, "preview-1.csv")));
            Assert.Equal("dry run copy", File.ReadAllText(Path.Join(dir, "apply-dryrun-1.csv")));
            Assert.True(File.Exists(Path.Join(dir, "apply-1.csv")));
            Assert.Contains("Outcome:     Committed.", text);
            Assert.Equal(text.ReplaceLineEndings(), File.ReadAllText(Path.Join(dir, "run.txt")).ReplaceLineEndings());
        }
        finally
        {
            if (Directory.Exists(dir))
            {
                Directory.Delete(dir, recursive: true);
            }
        }
    }

    [Fact]
    public void RunText_LabelsEachCountWithItsStatement()
    {
        var result = new FixRunResult(FixRunOutcome.DryRun, null, new FixSectionResult([], [1, 1]), null, null, null);

        var text = FixOutput.RunText(Info(applying: false), result, Script);

        Assert.Contains("Apply, dry run (rolled back), rows per statement:", text);
        Assert.Contains("  1. INSERT INTO @Groups: 1 row", text);
        Assert.Contains("  2. DELETE FROM ClinicalScheduler.dbo.ServiceChief: 1 row", text);
    }

    [Fact]
    public void RunText_CountsThatDontMatchTheStatements_AreNumberedWithoutLabels()
    {
        var result = new FixRunResult(FixRunOutcome.DryRun, null, new FixSectionResult([], [5, 6, 7]), null, null, null);

        var text = FixOutput.RunText(Info(applying: false), result, Script);

        Assert.Contains("  1. 5 rows", text);
        Assert.Contains("  3. 7 rows", text);
        Assert.Contains("couldn't be matched", text);
        Assert.DoesNotContain("INSERT INTO", text);
    }

    [Fact]
    public void Files_DescribeEachResultSetBySectionAndStatement()
    {
        var preview = new FixSectionResult([Rows], []);
        var apply = new FixSectionResult([new FixResultSet(["id"], [false], [[73]])], [1, 1]);
        var result = new FixRunResult(FixRunOutcome.DryRun, preview, apply, null, null, null);

        var files = FixOutput.Files(result, Script);

        Assert.Equal(
            [
                new FixResultFile("Preview (what the fix would change)",
                    "preview-1.csv, 2 lines: Every row in a duplicate group and what the fix does to it."),
                new FixResultFile("Apply, dry run (rolled back)",
                    "apply-dryrun-1.csv: id = 73. DELETE FROM ClinicalScheduler.dbo.ServiceChief."),
            ],
            files);
    }

    [Fact]
    public void Details_DryRun_ListsCountsAndFilesUnderSectionHeadings()
    {
        var result = new FixRunResult(FixRunOutcome.DryRun, new FixSectionResult([Rows], []),
            new FixSectionResult([new FixResultSet(["id"], [false], [[73]])], [1, 1]), null, null, null);

        var text = FixOutput.Details(result, Script);

        Assert.DoesNotContain("Fix:", text);
        Assert.Contains("  2. DELETE FROM ClinicalScheduler.dbo.ServiceChief: 1 row", text);
        Assert.Contains(
            "  Preview (what the fix would change):" + Environment.NewLine +
            "    preview-1.csv, 2 lines: Every row in a duplicate group and what the fix does to it." + Environment.NewLine +
            "  Apply, dry run (rolled back):" + Environment.NewLine +
            "    apply-dryrun-1.csv: id = 73. DELETE FROM ClinicalScheduler.dbo.ServiceChief.", text);
    }

    [Fact]
    public void Files_SingleTextValue_IsMaskedUnlessSafe_AndNullIsShown()
    {
        var script = FixScript.Parse("-- @safeText: Code\n-- @apply\nSELECT 'x' AS Code;\nSELECT 'y' AS Name;\nSELECT NULL AS Missing;\n", "fix.sql");
        var apply = new FixSectionResult(
            [
                new FixResultSet(["Code"], [true], [["Open"]]),
                new FixResultSet(["Name"], [true], [["Smith"]]),
                new FixResultSet(["Missing"], [false], [[null]]),
            ], [1, 1, 1]);
        var result = new FixRunResult(FixRunOutcome.DryRun, null, apply, null, null, null);

        var lines = FixOutput.Files(result, script).Select(f => f.Line).ToList();

        Assert.Equal("apply-dryrun-1.csv: Code = Open. SELECT.", lines[0]);
        Assert.Equal("apply-dryrun-2.csv: Name = <masked>. SELECT.", lines[1]);
        Assert.Equal("apply-dryrun-3.csv: Missing = NULL. SELECT.", lines[2]);
    }

    [Fact]
    public void Files_WithoutLabels_GiveTheSizeOnly()
    {
        var script = FixScript.Parse("-- @apply\nIF 1 = 1\n    SELECT 1 AS a;\n", "fix.sql");
        var apply = new FixSectionResult([new FixResultSet(["a"], [false], [[1], [2], [3]])], [3]);
        var result = new FixRunResult(FixRunOutcome.DryRun, null, apply, null, null, null);

        Assert.Equal("apply-dryrun-1.csv, 3 lines.", Assert.Single(FixOutput.Files(result, script)).Line);
    }

    [Fact]
    public void RunText_DryRun_SaysNothingChangedAndWhoRanIt()
    {
        var result = new FixRunResult(FixRunOutcome.DryRun, null, new FixSectionResult([], [1, 1]), null, null, null);

        var text = FixOutput.RunText(Info(applying: false), result, Script);

        Assert.Contains("Run by:      12345678", text);
        Assert.Contains("Mode:        Dry run", text);
        Assert.Contains("Dry run, rolled back. Nothing was changed.", text);
        Assert.Contains("  (none)", text);
    }

    [Fact]
    public void RunText_CountsChanged_GivesTheMessageAndBothCounts()
    {
        var result = new FixRunResult(FixRunOutcome.CountsChanged, null, new FixSectionResult([], [1, 1]),
            new FixSectionResult([], [1, 2]), null, "Rolled back: the data changed since the dry run (statement 2: 1 rows in the dry run, 2 now).");

        var text = FixOutput.RunText(Info(applying: true), result, Script);

        Assert.Contains("Not committed (counts changed since the dry run).", text);
        Assert.Contains("statement 2: 1 rows in the dry run, 2 now", text);
        Assert.Contains("Apply, rolled back, rows per statement:", text);
        Assert.Contains("  2. DELETE FROM ClinicalScheduler.dbo.ServiceChief: 2 rows", text);
    }

    [Theory]
    [InlineData(FixRunOutcome.VerifyFailed, "Committed, but the verify section failed.", "Apply, committed, rows per statement:")]
    [InlineData(FixRunOutcome.CommitUncertain, "Commit failed; it may or may not have taken effect.", "Apply, commit uncertain, rows per statement:")]
    public void RunText_FailureAtOrAfterTheCommit_DoesNotSayRolledBack(FixRunOutcome outcome, string outcomeText, string applyTitle)
    {
        var section = new FixSectionResult([], [1, 1]);
        var result = new FixRunResult(outcome, null, section, section, null, "error text");

        var text = FixOutput.RunText(Info(applying: true), result, Script);

        Assert.Contains(outcomeText, text);
        Assert.Contains(applyTitle, text);
        Assert.DoesNotContain("Apply, rolled back", text);
    }

    [Theory]
    [InlineData(typeof(string), true)]
    [InlineData(typeof(char[]), true)]
    [InlineData(typeof(byte[]), true)]
    [InlineData(typeof(object), true)]
    [InlineData(typeof(int), false)]
    [InlineData(typeof(DateTime), false)]
    [InlineData(typeof(bool), false)]
    public void IsText_MasksTextAndSqlVariantColumns(Type type, bool expected)
    {
        Assert.Equal(expected, FixDatabase.IsText(type));
    }

    [Fact]
    public void FolderName_HasTimeFixAndMode()
    {
        Assert.Equal("20261130-143005-03-ServiceChief-duplicates-dryrun",
            FixOutput.FolderName(new DateTime(2026, 11, 30, 14, 30, 5, DateTimeKind.Local), "03-ServiceChief-duplicates", applying: false));
    }

    [Fact]
    public void Withheld_GivesTheNumberAndLine()
    {
        Assert.Equal(
            "SQL Server error 2627 at line 12 of the section. The message is withheld, since it can quote data. sys.messages holds its wording without the data.",
            FixErrors.Withheld(2627, 12));
    }

    [Fact]
    public void Withheld_NoLine_LeavesTheLineOut()
    {
        var text = FixErrors.Withheld(-2, 0);

        Assert.StartsWith("SQL Server error -2. The message is withheld", text);
        Assert.DoesNotContain("at line", text);
    }

    private static FixRunInfo Info(bool applying) =>
        new("03-ServiceChief-duplicates", "ClinicalScheduler", "Test", "server", "ClinicalScheduler", "12345678",
            new DateTime(2026, 11, 30, 14, 30, 5, DateTimeKind.Local), applying);
}
