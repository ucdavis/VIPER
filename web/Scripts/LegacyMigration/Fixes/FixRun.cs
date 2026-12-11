using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Data.SqlClient;

namespace Viper.Scripts.LegacyMigration.Fixes
{
    public enum FixRunOutcome
    {
        DryRun,
        Committed,
        Canceled,
        NothingToChange,
        CountsChanged,
        Failed,
        CommitUncertain,
        VerifyFailed
    }

    /// <summary>
    /// What a run did, section by section. Sections that didn't run are null.
    /// </summary>
    public sealed record FixRunResult(
        FixRunOutcome Outcome,
        FixSectionResult? Preview,
        FixSectionResult? DryRunApply,
        FixSectionResult? Apply,
        FixSectionResult? Verify,
        string? Message)
    {
        public bool Succeeded => Outcome is FixRunOutcome.DryRun or FixRunOutcome.Committed or FixRunOutcome.NothingToChange;
    }

    /// <summary>
    /// Runs a fix: preview and apply in a transaction that is always rolled back (the dry run), then, when
    /// asked to apply and confirmed, apply again in a new transaction, committed only if every statement
    /// reports the same row count as in the dry run. Verify runs after a commit, and its failure is told
    /// apart from a failure before the commit. No transaction is open
    /// while waiting for confirmation, so a live app isn't blocked meanwhile. When the dry run changed
    /// no table rows, there is nothing to confirm or commit.
    /// </summary>
    public static class FixRun
    {
        /// <summary>
        /// Runs the fix as a dry run, or, when applying and confirm returns true, commits it.
        /// confirm is called with the dry run's result.
        /// </summary>
        public static FixRunResult Execute(FixScript script, IFixDatabase db, string runBy, bool apply,
            Func<FixRunResult, bool> confirm)
        {
            FixSectionResult? preview = null;
            FixSectionResult? dryRunApply = null;
            FixSectionResult? applied = null;
            try
            {
                db.BeginTransaction();
                try
                {
                    preview = HasSql(script.Preview) ? db.Run(script.Preview, runBy) : null;
                    dryRunApply = db.Run(script.Apply, runBy);
                }
                catch (SqlException ex)
                {
                    return new FixRunResult(FixRunOutcome.Failed, preview, dryRunApply, null, null,
                        "Nothing was committed: " + FixErrors.Describe(ex) + RollbackAfterError(db));
                }
                catch (InvalidOperationException ex)
                {
                    return new FixRunResult(FixRunOutcome.Failed, preview, dryRunApply, null, null,
                        "Nothing was committed: " + ex.Message + RollbackAfterError(db));
                }
                if (RollbackError(db) is { } dryRunRollbackError)
                {
                    return new FixRunResult(FixRunOutcome.Failed, preview, dryRunApply, null, null,
                        "Nothing was committed, but the dry run's rollback couldn't be confirmed, so the connection was closed: " + dryRunRollbackError);
                }

                var dryRun = new FixRunResult(FixRunOutcome.DryRun, preview, dryRunApply, null, null, null);
                if (ChangesNothing(script.ApplyStatements, dryRunApply.StatementCounts))
                {
                    return apply
                        ? dryRun with { Outcome = FixRunOutcome.NothingToChange }
                        : dryRun with { Message = "The dry run changed no rows, so applying this fix now would change nothing." };
                }
                if (!apply)
                {
                    return dryRun;
                }
                if (!confirm(dryRun))
                {
                    return dryRun with { Outcome = FixRunOutcome.Canceled, Message = "Not confirmed; nothing was committed." };
                }

                db.BeginTransaction();
                try
                {
                    applied = db.Run(script.Apply, runBy);
                }
                catch (SqlException ex)
                {
                    return new FixRunResult(FixRunOutcome.Failed, preview, dryRunApply, null, null,
                        "Nothing was committed: " + FixErrors.Describe(ex) + RollbackAfterError(db));
                }
                catch (InvalidOperationException ex)
                {
                    return new FixRunResult(FixRunOutcome.Failed, preview, dryRunApply, null, null,
                        "Nothing was committed: " + ex.Message + RollbackAfterError(db));
                }

                var difference = CountDifference(dryRunApply.StatementCounts, applied.StatementCounts);
                if (difference != null)
                {
                    if (RollbackError(db) is { } rollbackError)
                    {
                        return new FixRunResult(FixRunOutcome.Failed, preview, dryRunApply, applied, null,
                            $"Nothing was committed. The data changed since the dry run ({difference}), and the rollback couldn't be confirmed, so the connection was closed: {rollbackError}");
                    }
                    return new FixRunResult(FixRunOutcome.CountsChanged, preview, dryRunApply, applied, null,
                        $"Rolled back: the data changed since the dry run ({difference}). Run it again to see the new counts.");
                }
                try
                {
                    db.Commit();
                }
                catch (SqlException ex)
                {
                    return CommitUncertain(preview, dryRunApply, applied, FixErrors.Describe(ex));
                }
                catch (InvalidOperationException ex)
                {
                    return CommitUncertain(preview, dryRunApply, applied, ex.Message);
                }

                FixSectionResult? verify;
                try
                {
                    verify = HasSql(script.Verify) ? db.Run(script.Verify, runBy) : null;
                }
                catch (SqlException ex)
                {
                    return new FixRunResult(FixRunOutcome.VerifyFailed, preview, dryRunApply, applied, null,
                        $"The verify section failed: {FixErrors.Describe(ex)}");
                }
                catch (InvalidOperationException ex)
                {
                    return new FixRunResult(FixRunOutcome.VerifyFailed, preview, dryRunApply, applied, null,
                        $"The verify section failed: {ex.Message}");
                }
                return new FixRunResult(FixRunOutcome.Committed, preview, dryRunApply, applied, verify, null);
            }
            catch (SqlException ex)
            {
                return new FixRunResult(FixRunOutcome.Failed, preview, dryRunApply, applied, null,
                    "Nothing was committed: " + FixErrors.Describe(ex));
            }
            catch (InvalidOperationException ex)
            {
                return new FixRunResult(FixRunOutcome.Failed, preview, dryRunApply, applied, null,
                    "Nothing was committed: " + ex.Message);
            }
        }

        // A lost connection during the commit leaves it unknown whether SQL Server committed.
        private static FixRunResult CommitUncertain(FixSectionResult? preview, FixSectionResult dryRunApply,
            FixSectionResult applied, string error) =>
            new(FixRunOutcome.CommitUncertain, preview, dryRunApply, applied, null,
                $"The commit failed and may or may not have taken effect: {error} " +
                "Run the fix again as a dry run to see what is left to change.");

        /// <summary>
        /// Rolls back after a section fails. A rollback that also fails is described after the section's
        /// error, which stays the main one.
        /// </summary>
        private static string RollbackAfterError(IFixDatabase db) =>
            RollbackError(db) is { } error ? $" Rolling back also failed, so the connection was closed: {error}" : "";

        // Null when the rollback succeeded, otherwise why it couldn't be confirmed.
        private static string? RollbackError(IFixDatabase db)
        {
            try
            {
                db.Rollback();
                return null;
            }
            catch (SqlException ex)
            {
                return FixErrors.Describe(ex);
            }
            catch (InvalidOperationException ex)
            {
                return ex.Message;
            }
        }

        /// <summary>
        /// True when the counts match the statements and every statement that changes a table changed no
        /// rows. False when they can't be matched, since then it can't be told.
        /// </summary>
        public static bool ChangesNothing(IReadOnlyList<FixStatement>? statements, IReadOnlyList<int> counts)
        {
            if (statements == null || statements.Count != counts.Count || !statements.Any(s => s.ChangesData))
            {
                return false;
            }
            return statements.Select((s, i) => (s.ChangesData, Count: counts[i])).All(s => !s.ChangesData || s.Count == 0);
        }

        /// <summary>
        /// Null when the counts match; otherwise which statements differ, numbered from 1.
        /// </summary>
        public static string? CountDifference(IReadOnlyList<int> dryRun, IReadOnlyList<int> actual)
        {
            if (dryRun.Count != actual.Count)
            {
                return $"{dryRun.Count} statements reported counts in the dry run, {actual.Count} now";
            }

            var differences = dryRun
                .Select((count, i) => (Statement: i + 1, DryRun: count, Actual: actual[i]))
                .Where(s => s.DryRun != s.Actual)
                .Select(s => $"statement {s.Statement}: {s.DryRun} rows in the dry run, {s.Actual} now")
                .ToList();
            return differences.Count == 0 ? null : string.Join("; ", differences);
        }

        private static bool HasSql(string section) => section.Trim().Length > 0;
    }
}
