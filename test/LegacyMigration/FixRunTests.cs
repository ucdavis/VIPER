using Viper.Scripts.LegacyMigration.Fixes;
using Viper.test.ClinicalScheduler;

namespace Viper.test.LegacyMigration;

/// <summary>
/// Tests the order a fix runs in. The dry run is always rolled back. Applying needs confirmation, runs
/// @apply again in a new transaction, and commits only when every statement's row count matches the
/// dry run. @verify runs only after a commit, and no transaction is open while waiting for confirmation.
/// </summary>
[InvariantCulture]
public class FixRunTests
{
    private static readonly FixScript Script = FixScript.Parse("""
        -- @preview
        SELECT 1 AS Preview;
        -- @apply
        DELETE FROM dbo.T WHERE Id = 0;
        -- @verify
        SELECT 1 AS Verify;
        """, "fix.sql");

    [Fact]
    public void DryRun_RunsPreviewAndApply_ThenRollsBack()
    {
        var db = new FakeFixDatabase().CountsForApply([3]);

        var result = FixRun.Execute(Script, db, "12345678", apply: false, _ => throw new InvalidOperationException("not asked"));

        Assert.Equal(FixRunOutcome.DryRun, result.Outcome);
        Assert.True(result.Succeeded);
        Assert.Equal(["begin", "run preview", "run apply", "rollback"], db.Log);
        Assert.Null(result.Apply);
        Assert.Null(result.Verify);
        Assert.Equal([3], result.DryRunApply!.StatementCounts);
    }

    [Fact]
    public void Apply_NothingToChange_DoesNotAskOrCommit()
    {
        var db = new FakeFixDatabase().CountsForApply([0]);

        var result = FixRun.Execute(Script, db, "12345678", apply: true, _ => throw new InvalidOperationException("not asked"));

        Assert.Equal(FixRunOutcome.NothingToChange, result.Outcome);
        Assert.True(result.Succeeded);
        Assert.Equal(["begin", "run preview", "run apply", "rollback"], db.Log);
    }

    [Fact]
    public void DryRun_NothingToChange_SaysSo()
    {
        var db = new FakeFixDatabase().CountsForApply([0]);

        var result = FixRun.Execute(Script, db, "12345678", apply: false, _ => throw new InvalidOperationException("not asked"));

        Assert.Equal(FixRunOutcome.DryRun, result.Outcome);
        Assert.Contains("changed no rows", result.Message);
    }

    [Fact]
    public void ChangesNothing_CountsOnlyTableChanges()
    {
        IReadOnlyList<FixStatement> statements =
        [
            new("Duplicate groups found", ReturnsRows: false, ChangesData: false),
            new("DELETE FROM dbo.T", ReturnsRows: true, ChangesData: true),
        ];

        Assert.True(FixRun.ChangesNothing(statements, [5, 0]));
        Assert.False(FixRun.ChangesNothing(statements, [5, 1]));
    }

    [Fact]
    public void ChangesNothing_UnmatchedOrNoTableChanges_IsNotClaimed()
    {
        IReadOnlyList<FixStatement> selectOnly = [new("SELECT", ReturnsRows: true, ChangesData: false)];
        IReadOnlyList<FixStatement> oneChange = [new("DELETE FROM dbo.T", ReturnsRows: false, ChangesData: true)];

        Assert.False(FixRun.ChangesNothing(null, [0]));
        Assert.False(FixRun.ChangesNothing(oneChange, [0, 0]));
        Assert.False(FixRun.ChangesNothing(selectOnly, [0]));
    }

    [Fact]
    public void Apply_Confirmed_CommitsThenVerifies()
    {
        var db = new FakeFixDatabase().CountsForApply([3], [3]);

        var result = FixRun.Execute(Script, db, "12345678", apply: true, _ => true);

        Assert.Equal(FixRunOutcome.Committed, result.Outcome);
        Assert.Equal(
            ["begin", "run preview", "run apply", "rollback", "begin", "run apply", "commit", "run verify"],
            db.Log);
        Assert.NotNull(result.Verify);
    }

    [Fact]
    public void Apply_NoTransactionOpenWhileConfirming()
    {
        var db = new FakeFixDatabase().CountsForApply([3], [3]);
        var openWhenAsked = true;

        FixRun.Execute(Script, db, "12345678", apply: true, _ =>
        {
            openWhenAsked = db.InTransaction;
            return true;
        });

        Assert.False(openWhenAsked);
    }

    [Fact]
    public void Apply_NotConfirmed_CommitsNothing()
    {
        var db = new FakeFixDatabase().CountsForApply([3]);

        var result = FixRun.Execute(Script, db, "12345678", apply: true, _ => false);

        Assert.Equal(FixRunOutcome.Canceled, result.Outcome);
        Assert.False(result.Succeeded);
        Assert.DoesNotContain("commit", db.Log);
        Assert.Equal(["begin", "run preview", "run apply", "rollback"], db.Log);
    }

    [Fact]
    public void Apply_CountsChangedSinceDryRun_RollsBackAndSaysWhich()
    {
        var db = new FakeFixDatabase().CountsForApply([3, 3], [4, 3]);

        var result = FixRun.Execute(Script, db, "12345678", apply: true, _ => true);

        Assert.Equal(FixRunOutcome.CountsChanged, result.Outcome);
        Assert.DoesNotContain("commit", db.Log);
        Assert.Equal("rollback", db.Log[^1]);
        Assert.Contains("statement 1: 3 rows in the dry run, 4 now", result.Message);
        Assert.Null(result.Verify);
    }

    [Fact]
    public void RunBy_IsPassedToEverySection()
    {
        var db = new FakeFixDatabase().CountsForApply([1], [1]);

        FixRun.Execute(Script, db, "12345678", apply: true, _ => true);

        Assert.All(db.RunByValues, v => Assert.Equal("12345678", v));
        Assert.Equal(4, db.RunByValues.Count);
    }

    [Fact]
    public void NoPreviewOrVerify_SkipsThem()
    {
        var script = FixScript.Parse("-- @apply\nDELETE FROM dbo.T;\n", "fix.sql");
        var db = new FakeFixDatabase().CountsForApply([2], [2]);

        var result = FixRun.Execute(script, db, "12345678", apply: true, _ => true);

        Assert.Equal(["begin", "run apply", "rollback", "begin", "run apply", "commit"], db.Log);
        Assert.Null(result.Preview);
        Assert.Null(result.Verify);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DryRun_Fails_RollsBackAndSaysNothingWasCommitted(bool lostConnection)
    {
        var db = new FakeFixDatabase().CountsForApply([3]).FailAt("run apply", lostConnection: lostConnection);

        var result = FixRun.Execute(Script, db, "12345678", apply: true, _ => throw new InvalidOperationException("not asked"));

        Assert.Equal(FixRunOutcome.Failed, result.Outcome);
        Assert.Equal(["begin", "run preview", "run apply", "rollback"], db.Log);
        Assert.StartsWith("Nothing was committed: ", result.Message);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Apply_FailsAfterConfirming_RollsBackAndCommitsNothing(bool lostConnection)
    {
        var db = new FakeFixDatabase().CountsForApply([3], [3]).FailAt("run apply", occurrence: 2, lostConnection);

        var result = FixRun.Execute(Script, db, "12345678", apply: true, _ => true);

        Assert.Equal(FixRunOutcome.Failed, result.Outcome);
        Assert.DoesNotContain("commit", db.Log);
        Assert.Equal("rollback", db.Log[^1]);
        Assert.Null(result.Apply);
        Assert.StartsWith("Nothing was committed: ", result.Message);
    }

    [Theory]
    [InlineData("run preview", 1, 1)]
    [InlineData("run apply", 2, 2)]
    public void SectionFailsAndRollbackFails_KeepsTheSectionErrorFirst(string step, int occurrence, int rollback)
    {
        var db = new FakeFixDatabase().CountsForApply([3]).FailAt(step, occurrence).FailRollback(rollback);

        var result = FixRun.Execute(Script, db, "12345678", apply: true, _ => true);

        Assert.Equal(FixRunOutcome.Failed, result.Outcome);
        Assert.DoesNotContain("commit", db.Log);
        Assert.StartsWith("Nothing was committed: ", result.Message);
        var original = result.Message!.IndexOf("SQL Server error 2627", StringComparison.Ordinal);
        var rollbackNote = result.Message.IndexOf("Rolling back also failed, so the connection was closed: ", StringComparison.Ordinal);
        Assert.True(original >= 0, "The section's own error is missing.");
        Assert.True(rollbackNote > original, "The rollback note is missing or comes before the section's error.");
        Assert.Contains("SQL Server error 3903", result.Message);
    }

    [Fact]
    public void SectionFailsAndRollbackCannotBeConfirmed_KeepsTheSectionErrorFirst()
    {
        var db = new FakeFixDatabase().CountsForApply([3]).FailAt("run apply").FailRollback(1, lostConnection: true);

        var result = FixRun.Execute(Script, db, "12345678", apply: true, _ => throw new InvalidOperationException("not asked"));

        Assert.Equal(FixRunOutcome.Failed, result.Outcome);
        Assert.StartsWith("Nothing was committed: SQL Server error 2627", result.Message);
        Assert.EndsWith("Rolling back also failed, so the connection was closed: The connection to SQL Server was lost.", result.Message);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DryRunRollbackFails_StopsBeforeAsking(bool lostConnection)
    {
        var db = new FakeFixDatabase().CountsForApply([3]).FailRollback(1, lostConnection);

        var result = FixRun.Execute(Script, db, "12345678", apply: true, _ => throw new InvalidOperationException("not asked"));

        Assert.Equal(FixRunOutcome.Failed, result.Outcome);
        Assert.Equal(["begin", "run preview", "run apply", "rollback"], db.Log);
        Assert.StartsWith("Nothing was committed, but the dry run's rollback couldn't be confirmed, so the connection was closed: ", result.Message);
    }

    [Fact]
    public void CountsChangedAndRollbackFails_SaysNothingWasCommitted()
    {
        var db = new FakeFixDatabase().CountsForApply([3], [4]).FailRollback(2, lostConnection: true);

        var result = FixRun.Execute(Script, db, "12345678", apply: true, _ => true);

        Assert.Equal(FixRunOutcome.Failed, result.Outcome);
        Assert.DoesNotContain("commit", db.Log);
        Assert.StartsWith("Nothing was committed. The data changed since the dry run (statement 1: 3 rows in the dry run, 4 now)", result.Message);
        Assert.Contains("the rollback couldn't be confirmed, so the connection was closed", result.Message);
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(1, true)]
    [InlineData(2, false)]
    [InlineData(2, true)]
    public void BeginFails_SaysNothingWasCommitted(int occurrence, bool lostConnection)
    {
        var db = new FakeFixDatabase().CountsForApply([3], [3]).FailAt("begin", occurrence, lostConnection);

        var result = FixRun.Execute(Script, db, "12345678", apply: true, _ => true);

        Assert.Equal(FixRunOutcome.Failed, result.Outcome);
        Assert.DoesNotContain("commit", db.Log);
        Assert.StartsWith("Nothing was committed: ", result.Message);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Apply_CommitFails_SaysItMayHaveTakenEffect(bool lostConnection)
    {
        var db = new FakeFixDatabase().CountsForApply([3], [3]).FailAt("commit", lostConnection: lostConnection);

        var result = FixRun.Execute(Script, db, "12345678", apply: true, _ => true);

        Assert.Equal(FixRunOutcome.CommitUncertain, result.Outcome);
        Assert.DoesNotContain("run verify", db.Log);
        Assert.NotNull(result.Apply);
        Assert.Contains("may or may not have taken effect", result.Message);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Apply_VerifyFails_SaysTheFixWasCommitted(bool lostConnection)
    {
        var db = new FakeFixDatabase().CountsForApply([3], [3]).FailAt("run verify", lostConnection: lostConnection);

        var result = FixRun.Execute(Script, db, "12345678", apply: true, _ => true);

        Assert.Equal(FixRunOutcome.VerifyFailed, result.Outcome);
        Assert.Equal(
            ["begin", "run preview", "run apply", "rollback", "begin", "run apply", "commit", "run verify"],
            db.Log);
        Assert.NotNull(result.Apply);
        Assert.StartsWith("The verify section failed: ", result.Message);
    }

    [Fact]
    public void Apply_SectionRunningExec_IsNotTakenToChangeNothing()
    {
        var script = FixScript.Parse("-- @apply\nEXEC dbo.Cleanup;\nDELETE FROM dbo.T WHERE Id = 0;\n", "fix.sql");
        var db = new FakeFixDatabase().CountsForApply([0]);
        var asked = false;

        var result = FixRun.Execute(script, db, "12345678", apply: true, _ =>
        {
            asked = true;
            return false;
        });

        Assert.True(asked);
        Assert.Equal(FixRunOutcome.Canceled, result.Outcome);
    }

    [Theory]
    [InlineData("TRUNCATE TABLE dbo.Log;\nDELETE FROM dbo.T WHERE Id = 0;\n")]
    [InlineData("DELETE FROM dbo.T WHERE Id = 0;\nALTER TABLE dbo.T ADD CONSTRAINT UQ_T_Code UNIQUE (Code);\n")]
    [InlineData("SELECT Id INTO dbo.T_Backup FROM dbo.T WHERE Id = 0;\nDELETE FROM dbo.T WHERE Id = 0;\n")]
    public void Apply_SectionChangingWithoutACount_IsNotTakenToChangeNothing(string sql)
    {
        var script = FixScript.Parse("-- @apply\n" + sql, "fix.sql");
        var db = new FakeFixDatabase().CountsForApply([0]);
        var asked = false;

        var result = FixRun.Execute(script, db, "12345678", apply: true, _ =>
        {
            asked = true;
            return false;
        });

        Assert.True(asked);
        Assert.Equal(FixRunOutcome.Canceled, result.Outcome);
    }

    [Theory]
    [InlineData(FixRunOutcome.DryRun, 0)]
    [InlineData(FixRunOutcome.Committed, 0)]
    [InlineData(FixRunOutcome.NothingToChange, 0)]
    [InlineData(FixRunOutcome.Canceled, 2)]
    [InlineData(FixRunOutcome.CountsChanged, 1)]
    [InlineData(FixRunOutcome.Failed, 1)]
    [InlineData(FixRunOutcome.VerifyFailed, 3)]
    [InlineData(FixRunOutcome.CommitUncertain, 4)]
    public void ExitCode_DecliningIsNotAnError(FixRunOutcome outcome, int expected)
    {
        Assert.Equal(expected, FixRunner.ExitCode(outcome));
    }

    [Theory]
    [InlineData(FixRunOutcome.DryRun, 5)]
    [InlineData(FixRunOutcome.Committed, 5)]
    [InlineData(FixRunOutcome.NothingToChange, 5)]
    [InlineData(FixRunOutcome.Canceled, 2)]
    [InlineData(FixRunOutcome.Failed, 1)]
    [InlineData(FixRunOutcome.VerifyFailed, 3)]
    [InlineData(FixRunOutcome.CommitUncertain, 4)]
    public void ExitCode_OutputNotSaved_ReplacesOnlyTheCleanCode(FixRunOutcome outcome, int expected)
    {
        Assert.Equal(expected, FixRunner.ExitCode(outcome, outputSaved: false));
    }

    [Theory]
    [InlineData(new[] { 1, 2 }, new[] { 1, 2 }, null)]
    [InlineData(new int[0], new int[0], null)]
    [InlineData(new[] { 1, 2 }, new[] { 1 }, "2 statements reported counts in the dry run, 1 now")]
    [InlineData(new[] { 1, 2, 3 }, new[] { 1, 5, 4 }, "statement 2: 2 rows in the dry run, 5 now; statement 3: 3 rows in the dry run, 4 now")]
    public void CountDifference_DescribesEachMismatch(int[] dryRun, int[] actual, string? expected)
    {
        Assert.Equal(expected, FixRun.CountDifference(dryRun, actual));
    }

    /// <summary>
    /// Records what the runner asks of the database, and answers apply with the given row counts in turn.
    /// FailAt makes one step throw after it is logged: SqlException 2627, or, with lostConnection, the
    /// InvalidOperationException SqlClient throws when the connection is gone.
    /// </summary>
    private sealed class FakeFixDatabase : IFixDatabase
    {
        private readonly Queue<int[]> _applyCounts = new();
        private string? _failStep;
        private int _failOccurrence;
        private bool _failLostConnection;
        private int _failRollbackOccurrence;
        private bool _failRollbackLostConnection;

        public FakeFixDatabase FailAt(string step, int occurrence = 1, bool lostConnection = false)
        {
            _failStep = step;
            _failOccurrence = occurrence;
            _failLostConnection = lostConnection;
            return this;
        }

        /// <summary>
        /// Makes the given rollback throw error 3903, told apart from FailAt's 2627, or, with lostConnection,
        /// the InvalidOperationException FixDatabase throws when the connection is gone.
        /// </summary>
        public FakeFixDatabase FailRollback(int occurrence, bool lostConnection = false)
        {
            _failRollbackOccurrence = occurrence;
            _failRollbackLostConnection = lostConnection;
            return this;
        }

        public List<string> Log { get; } = [];

        public List<string> RunByValues { get; } = [];

        public bool InTransaction { get; private set; }

        public string DataSource => "fake";

        public string Database => "Legacy";

        public FakeFixDatabase CountsForApply(params int[][] counts)
        {
            foreach (var c in counts)
            {
                _applyCounts.Enqueue(c);
            }
            return this;
        }

        public void BeginTransaction()
        {
            Step("begin");
            InTransaction = true;
        }

        public void Commit()
        {
            Step("commit");
            InTransaction = false;
        }

        public void Rollback()
        {
            Log.Add("rollback");
            InTransaction = false;
            if (Log.Count(s => s == "rollback") == _failRollbackOccurrence)
            {
                if (_failRollbackLostConnection)
                {
                    throw new InvalidOperationException("The connection to SQL Server was lost.");
                }
                throw SqlExceptionFactory.Create(3903);
            }
        }

        public FixSectionResult Run(string sql, string runBy)
        {
            RunByValues.Add(runBy);
            var section = "apply";
            if (sql.Contains("Preview", StringComparison.Ordinal))
            {
                section = "preview";
            }
            else if (sql.Contains("Verify", StringComparison.Ordinal))
            {
                section = "verify";
            }
            Step($"run {section}");
            var counts = section == "apply" ? _applyCounts.Dequeue() : [1];
            return new FixSectionResult([], counts);
        }

        private void Step(string step)
        {
            Log.Add(step);
            if (step == _failStep && Log.Count(s => s == step) == _failOccurrence)
            {
                if (_failLostConnection)
                {
                    throw new InvalidOperationException("The connection to SQL Server was lost.");
                }
                throw SqlExceptionFactory.Create(2627);
            }
        }

        public void Dispose()
        {
        }
    }
}
