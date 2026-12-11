using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Data.SqlClient;
using Viper.Scripts.LegacyMigration.Analysis;

namespace Viper.Scripts.LegacyMigration.Fixes
{
    /// <summary>
    /// One result set a section returned. IsText marks the columns whose values are text, which output
    /// masks unless the fix lists them under @safeText.
    /// </summary>
    public sealed record FixResultSet(IReadOnlyList<string> Columns, IReadOnlyList<bool> IsText, IReadOnlyList<object?[]> Rows);

    /// <summary>
    /// What one section returned: its result sets, and the row count of each statement that reported one,
    /// in order. The counts are what the runner compares between the dry run and the commit.
    /// </summary>
    public sealed record FixSectionResult(IReadOnlyList<FixResultSet> ResultSets, IReadOnlyList<int> StatementCounts);

    /// <summary>
    /// What the runner writes through, so tests can stand in for SQL Server.
    /// </summary>
    public interface IFixDatabase : IDisposable
    {
        string DataSource { get; }

        string Database { get; }

        void BeginTransaction();

        void Commit();

        /// <summary>
        /// Rolls back the open transaction, if SQL Server hasn't already (an error under XACT_ABORT does).
        /// When the rollback can't be confirmed, it closes the connection and throws.
        /// </summary>
        void Rollback();

        /// <summary>
        /// Runs one section inside the open transaction, or on its own when none is open.
        /// </summary>
        FixSectionResult Run(string sql, string runBy);
    }

    /// <summary>
    /// A connection opened for writing. XACT_ABORT is on, so any error ends the transaction. NOCOUNT is off.
    /// </summary>
    public sealed class FixDatabase : IFixDatabase
    {
        // A fix touches a few tables and should finish in seconds; a long wait means blocking.
        private const int CommandTimeoutSeconds = 300;

        private readonly SqlConnection _conn;
        private SqlTransaction? _transaction;

        private FixDatabase(SqlConnection conn)
        {
            _conn = conn;
        }

        public static FixDatabase Open(string connectionString)
        {
            var conn = new SqlConnection(connectionString);
            try
            {
                conn.Open();
                // Turns NOCOUNT off even where the server's user options setting turns it on for every session.
                // The runner compares row counts between the dry run and the commit, and with no counts that
                // check passes without comparing anything.
                using var cmd = new SqlCommand("SET XACT_ABORT ON; SET NOCOUNT OFF;", conn);
                cmd.ExecuteNonQuery();
                return new FixDatabase(conn);
            }
            catch (SqlException)
            {
                conn.Dispose();
                throw;
            }
        }

        public string DataSource => _conn.DataSource ?? "";

        public string Database => _conn.Database;

        public void BeginTransaction()
        {
            _transaction = _conn.BeginTransaction();
        }

        public void Commit()
        {
            _transaction?.Commit();
            _transaction = null;
        }

        public void Rollback()
        {
            var transaction = _transaction;
            _transaction = null;
            try
            {
                // SQL Server ends the transaction itself on an error under XACT_ABORT, and Connection is then null.
                if (transaction?.Connection != null)
                {
                    transaction.Rollback();
                }
            }
            catch (SqlException)
            {
                CloseAfterFailedRollback();
                throw;
            }
            catch (InvalidOperationException)
            {
                CloseAfterFailedRollback();
                throw;
            }
            if (_conn.State != ConnectionState.Open)
            {
                CloseAfterFailedRollback();
                throw new InvalidOperationException("The connection to SQL Server was lost.");
            }
        }

        // Discards the connection instead of returning it to the pool, so its session ends and SQL Server rolls back anything still open.
        private void CloseAfterFailedRollback()
        {
            SqlConnection.ClearPool(_conn);
            _conn.Close();
        }

        public FixSectionResult Run(string sql, string runBy)
        {
            using var cmd = new SqlCommand(sql, _conn, _transaction);
            cmd.CommandTimeout = CommandTimeoutSeconds;
            cmd.Parameters.Add(new SqlParameter("@RunBy", SqlDbType.VarChar, 8) { Value = runBy });

            var counts = new List<int>();
            cmd.StatementCompleted += (_, e) => counts.Add(e.RecordCount);

            var resultSets = new List<FixResultSet>();
            using (var reader = cmd.ExecuteReader())
            {
                do
                {
                    if (reader.FieldCount == 0)
                    {
                        continue;
                    }

                    var columns = new string[reader.FieldCount];
                    var isText = new bool[reader.FieldCount];
                    for (var i = 0; i < reader.FieldCount; i++)
                    {
                        columns[i] = reader.GetName(i);
                        // A column with no reported type is masked, like sql_variant.
                        isText[i] = IsText(reader.GetFieldType(i) ?? typeof(object));
                    }

                    var rows = new List<object?[]>();
                    while (reader.Read())
                    {
                        var row = new object?[reader.FieldCount];
                        for (var i = 0; i < reader.FieldCount; i++)
                        {
                            row[i] = AnalysisDatabase.ValueOf(reader, i);
                        }
                        rows.Add(row);
                    }
                    resultSets.Add(new FixResultSet(columns, isText, rows));
                }
                while (reader.NextResult());
            }

            return new FixSectionResult(resultSets, counts);
        }

        /// <summary>
        /// Whether output masks a column of this type. A sql_variant column reads as object and may hold
        /// text, so it is masked too. No table in the exported legacy schemas has one, but a fix's query can
        /// return one, from SQL_VARIANT_PROPERTY for example.
        /// </summary>
        public static bool IsText(Type type) =>
            type == typeof(string) || type == typeof(char[]) || type == typeof(byte[]) || type == typeof(object);

        public void Dispose()
        {
            _transaction?.Dispose();
            _conn.Dispose();
        }
    }
}
