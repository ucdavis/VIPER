using System.Linq;
using Microsoft.Data.SqlClient;

namespace Viper.Scripts.LegacyMigration.Fixes
{
    /// <summary>
    /// Error text for the console and run.txt. A fix's own THROW (error 50000 and up) is shown as written,
    /// since its author chose the words. Other SQL Server messages can quote data, such as a duplicate key
    /// value, so only the error number and line are shown.
    /// </summary>
    public static class FixErrors
    {
        private const int FirstUserErrorNumber = 50000;

        public static string Describe(SqlException ex)
        {
            var errors = ex.Errors.Cast<SqlError>().ToList();
            var own = errors.FirstOrDefault(e => e.Number >= FirstUserErrorNumber);
            if (own != null)
            {
                return own.Message;
            }
            var first = errors.FirstOrDefault();
            return Withheld(first?.Number ?? ex.Number, first?.LineNumber ?? 0);
        }

        // The message is never passed in, so no part of it can be shown.
        public static string Withheld(int number, int line) =>
            $"SQL Server error {number}{(line > 0 ? $" at line {line} of the section" : "")}. " +
            "The message is withheld, since it can quote data. sys.messages holds its wording without the data.";
    }
}
