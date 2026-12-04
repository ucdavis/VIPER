using System;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace Viper.Scripts.LegacyMigration.Fixes
{
    /// <summary>
    /// Error text for the console and run.txt. A fix's own THROW (error 50000 and up) is shown as written,
    /// since its author chose the words. Other SQL Server messages can quote data, such as a duplicate key
    /// value, so quoted and bracketed text in them is withheld and the error number kept.
    /// </summary>
    public static class FixErrors
    {
        private const int FirstUserErrorNumber = 50000;

        private static readonly Regex Quoted = new(@"'[^']*'", RegexOptions.Compiled, TimeSpan.FromSeconds(1));

        private static readonly Regex Bracketed = new(@"\([^)]*\)", RegexOptions.Compiled, TimeSpan.FromSeconds(1));

        public static string Describe(SqlException ex)
        {
            var own = ex.Errors.Cast<SqlError>().FirstOrDefault(e => e.Number >= FirstUserErrorNumber);
            return own != null ? own.Message : Mask(ex.Message, ex.Number);
        }

        public static string Mask(string message, int number)
        {
            var withheld = Bracketed.Replace(Quoted.Replace(message, "'<withheld>'"), "(<withheld>)");
            return $"{withheld} (error {number})";
        }
    }
}
