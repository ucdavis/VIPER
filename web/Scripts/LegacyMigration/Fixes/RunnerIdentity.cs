using System;
using System.Data;
using System.Linq;
using Microsoft.Data.SqlClient;
using Viper.Scripts.LegacyMigration.Analysis;

namespace Viper.Scripts.LegacyMigration.Fixes
{
    /// <summary>
    /// Finds who is running a fix: the Windows user name matched to VIPER.users.Person.LoginId. The
    /// MothraId found is passed to the fix as @RunBy and recorded in run.txt.
    /// </summary>
    public static class RunnerIdentity
    {
        public static string FindMothraId(IAnalysisDatabase viper, string windowsUserName)
        {
            if (string.IsNullOrWhiteSpace(windowsUserName))
            {
                throw new InvalidOperationException("The Windows user name is empty, so the runner can't be identified.");
            }

            var mothraIds = viper.QueryRows(
                    "SELECT DISTINCT p.MothraId FROM [users].[Person] AS p WHERE p.LoginId = @loginId",
                    new SqlParameter("@loginId", SqlDbType.VarChar, 50) { Value = windowsUserName })
                .Select(row => (row[0] as string)?.Trim())
                .Where(id => !string.IsNullOrEmpty(id))
                .ToList();

            return mothraIds.Count switch
            {
                1 => mothraIds[0]!,
                0 => throw new InvalidOperationException(
                    $"No person in VIPER has LoginId '{windowsUserName}' (your Windows user name), so the runner can't be identified. " +
                    "Run the tool as your own Windows user."),
                _ => throw new InvalidOperationException(
                    $"LoginId '{windowsUserName}' matches {mothraIds.Count} MothraIds in VIPER, so the runner can't be identified.")
            };
        }
    }
}
