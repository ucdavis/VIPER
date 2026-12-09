using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Viper.Scripts.LegacyMigration.Analysis;

namespace Viper.Scripts.LegacyMigration.Fixes
{
    /// <summary>
    /// The fix command: runs Areas/{connection}/fixes/{fix}.sql against the connection's database. The
    /// one command in the toolkit that writes. Without --apply it is a dry run, rolled back; with it, the
    /// dry run comes first, then a typed confirmation, then the commit. Output goes to
    /// Output/{connection}/fixes/{environment}/{timestamp}-{fix}-{mode}/.
    /// </summary>
    public static class FixRunner
    {
        public static int Run(string[] args)
        {
            var runTimer = Stopwatch.StartNew();
            Console.WriteLine($"Started: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            try
            {
                var connectionName = LegacyMigrationScriptHelper.ValidateConnectionName(
                    LegacyMigrationScriptHelper.GetRequiredArg(args, "connection"));
                var fixName = ValidateFixName(LegacyMigrationScriptHelper.GetRequiredArg(args, "fix"));
                var applying = args.Any(a => a.Equals("--apply", StringComparison.OrdinalIgnoreCase));
                var environment = LegacyMigrationScriptHelper.RequireEnvironment();
                var toolRoot = LegacyMigrationScriptHelper.GetToolRoot();

                // The file is checked before connecting, so a mistake in it costs nothing.
                var script = FixScript.Load(Path.Join(toolRoot, "Areas", connectionName, "fixes", fixName + ".sql"));
                if (applying && Console.IsInputRedirected)
                {
                    throw new ArgumentException("Applying needs a person at the console to confirm, and input is redirected.");
                }

                var configuration = LegacyMigrationScriptHelper.LoadConfiguration(environment);
                string runBy;
                using (var viper = AnalysisDatabase.Open(LegacyMigrationScriptHelper.GetConnectionString(configuration, "VIPER", environment)))
                {
                    runBy = RunnerIdentity.FindMothraId(viper, Environment.UserName);
                }

                var connectionString = LegacyMigrationScriptHelper.GetConnectionString(configuration, connectionName, environment, readOnly: false);
                using var db = FixDatabase.Open(connectionString);
                var started = DateTime.Now;
                var info = new FixRunInfo(fixName, connectionName, environment, db.DataSource, db.Database, runBy, started, applying);
                var outputDir = Path.Join(toolRoot, "Output", connectionName, "fixes", environment, FixOutput.FolderName(started, fixName, applying));

                Console.WriteLine();
                Console.WriteLine($"Running {fixName} on {connectionName} ({environment}), {db.DataSource}/{db.Database}, as {runBy}.");
                Console.WriteLine(applying
                    ? "Dry run first; you'll be asked before anything is committed."
                    : "Dry run: everything is rolled back.");

                var dryRunWritten = false;
                var result = FixRun.Execute(script, db, runBy, applying, dryRun =>
                {
                    // The dry run's files are written before asking, so they can be read first.
                    FixOutput.Write(outputDir, info, dryRun, script);
                    dryRunWritten = true;
                    Console.Write(FixOutput.Details(dryRun, script));
                    return Confirm(environment, outputDir);
                });

                // After a commit the console may be the only record, so a failed save is reported and the run carries on.
                var saveError = SaveOutput(outputDir, info, result, script, dryRunWritten);
                Console.WriteLine();
                Console.Write(FixOutput.RunText(info, result, script));
                Console.WriteLine();
                if (saveError == null)
                {
                    Console.WriteLine($"Saved to: {outputDir}");
                }
                else
                {
                    LegacyMigrationScriptHelper.WriteError("OUTPUT NOT SAVED",
                        $"{saveError} Copy the summary above. Any run.txt already in {outputDir} is from the dry run.");
                }
                LegacyMigrationScriptHelper.WriteFinished(runTimer);
                return ExitCode(result.Outcome, outputSaved: saveError == null);
            }
            catch (IOException ex)
            {
                LegacyMigrationScriptHelper.WriteError("FILE ERROR", $"nothing was changed. {ex.Message}");
            }
            catch (UnauthorizedAccessException ex)
            {
                LegacyMigrationScriptHelper.WriteError("FILE ERROR", $"nothing was changed. {ex.Message}");
            }
            catch (ArgumentException ex)
            {
                LegacyMigrationScriptHelper.WriteError("ERROR", ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                LegacyMigrationScriptHelper.WriteError("ERROR", ex.Message);
            }
            catch (SqlException ex)
            {
                LegacyMigrationScriptHelper.WriteError("DATABASE ERROR", $"nothing was changed. {FixErrors.Describe(ex)}");
            }
            return 1;
        }

        /// <summary>
        /// 0 for a dry run, a commit, or a run with nothing to change, 2 when the person declined to commit (RunFix.bat reports it as a
        /// normal stop), 3 when the commit succeeded but verify failed, 4 when the commit itself failed and may have taken effect,
        /// and 1 when the run failed before committing or the counts changed since the dry run. When the output wasn't saved, 5
        /// takes the place of 0, so a commit without its undo record doesn't look like a clean run. The other codes already
        /// report a problem, and a failed save doesn't change them.
        /// </summary>
        public static int ExitCode(FixRunOutcome outcome, bool outputSaved = true) => outcome switch
        {
            FixRunOutcome.DryRun or FixRunOutcome.Committed or FixRunOutcome.NothingToChange => outputSaved ? 0 : 5,
            FixRunOutcome.Canceled => 2,
            FixRunOutcome.VerifyFailed => 3,
            FixRunOutcome.CommitUncertain => 4,
            _ => 1
        };

        /// <summary>
        /// Fix names become file and folder names: letters, digits, hyphens and underscores.
        /// </summary>
        public static string ValidateFixName(string? name)
        {
            if (string.IsNullOrWhiteSpace(name) || !Regex.IsMatch(name, "^[A-Za-z0-9_-]+$", RegexOptions.None, TimeSpan.FromSeconds(1)))
            {
                throw new ArgumentException($"Fix name must contain only letters, digits, hyphens, and underscores (was '{name}').");
            }
            return name;
        }

        /// <summary>
        /// Writes the run folder, returning null, or the error when it couldn't be written.
        /// </summary>
        private static string? SaveOutput(string outputDir, FixRunInfo info, FixRunResult result, FixScript script, bool dryRunWritten)
        {
            try
            {
                FixOutput.Write(outputDir, info, result, script, dryRunWritten);
                return null;
            }
            catch (IOException ex)
            {
                return ex.Message;
            }
            catch (UnauthorizedAccessException ex)
            {
                return ex.Message;
            }
        }

        private static bool Confirm(string environment, string outputDir)
        {
            Console.WriteLine();
            Console.WriteLine($"Dry run done and rolled back. Its result sets are in {outputDir}.");
            Console.Write($"Type {environment} to apply the fix and commit, or anything else to stop: ");
            var answer = Console.ReadLine();
            return string.Equals(answer?.Trim(), environment, StringComparison.OrdinalIgnoreCase);
        }
    }
}
