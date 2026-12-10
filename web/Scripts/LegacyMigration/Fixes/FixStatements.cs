using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.SqlServer.TransactSql.ScriptDom;

namespace Viper.Scripts.LegacyMigration.Fixes
{
    /// <summary>
    /// A statement that reports a row count when it runs, with a label for the output. ReturnsRows marks
    /// the ones that also return a result set: a SELECT that doesn't assign variables, or a data change
    /// with an OUTPUT clause. ChangesData marks a statement that writes to a table, as opposed to a table
    /// variable, either as its target or through OUTPUT ... INTO, so the runner can tell when a fix has
    /// nothing to change.
    /// </summary>
    public sealed record FixStatement(string Label, bool ReturnsRows, bool ChangesData);

    /// <summary>
    /// Labels a section's statements so the output can say which statement each row count and result set
    /// came from. A data change to a table is labeled with its verb and table ("DELETE FROM
    /// ClinicalScheduler.dbo.ServiceChief"). A SELECT, and a data change to a table variable, are labeled
    /// with the first sentence of the comment just above them, falling back to "SELECT" or the verb and
    /// variable. Labels are matched to counts and result sets by order, which holds only when every such
    /// statement is at the top level, so a section with one inside IF, WHILE or BEGIN ... END gets no labels.
    /// Neither does a section that runs EXEC, or one with a statement other than SELECT, a data change,
    /// DECLARE, SET, IF, WHILE, BEGIN ... END, PRINT, THROW or RAISERROR. A SELECT ... INTO a permanent table
    /// counts as other. A section without labels is never taken to change nothing.
    /// </summary>
    public static class FixStatements
    {
        private const int MaxLabelLength = 120;

        /// <summary>
        /// The section's statements that report row counts, in order, or null when they can't be matched.
        /// </summary>
        public static IReadOnlyList<FixStatement>? Describe(TSqlScript script)
        {
            // A procedure or dynamic SQL reports counts for statements that can't be seen here, or none
            // under its own SET NOCOUNT ON, so a section that runs one can't be matched.
            var executes = new ExecuteVisitor();
            script.Accept(executes);
            if (executes.Found)
            {
                return null;
            }

            // A statement such as TRUNCATE TABLE, ALTER TABLE or SELECT ... INTO a permanent table changes the
            // database even when its row count is 0, so a section with one is never taken to change nothing.
            var unlisted = new UnlistedStatementVisitor();
            script.Accept(unlisted);
            if (unlisted.Found)
            {
                return null;
            }

            var statements = new List<FixStatement>();
            foreach (var statement in script.Batches.SelectMany(b => b.Statements))
            {
                switch (statement)
                {
                    case SelectStatement select:
                        statements.Add(new FixStatement(CommentLabel(select) ?? "SELECT",
                            ReturnsRows: select.Into == null && !AssignsVariables(select), ChangesData: false));
                        break;
                    case DataModificationStatement change when Specification(change) is { } spec:
                        var target = ResolveTarget(spec);
                        var toVariable = target is VariableTableReference;
                        var outputsToTable = spec.OutputIntoClause?.IntoTable is { } into && into is not VariableTableReference;
                        var label = $"{Verb(change)} {TargetName(target)}";
                        statements.Add(new FixStatement(toVariable ? CommentLabel(change) ?? label : label,
                            ReturnsRows: spec.OutputClause != null, ChangesData: !toVariable || outputsToTable));
                        break;
                    default:
                        if (HoldsCountedStatement(statement))
                        {
                            return null;
                        }
                        break;
                }
            }
            return statements;
        }

        private static DataModificationSpecification? Specification(DataModificationStatement change) => change switch
        {
            InsertStatement insert => insert.InsertSpecification,
            UpdateStatement update => update.UpdateSpecification,
            DeleteStatement delete => delete.DeleteSpecification,
            MergeStatement merge => merge.MergeSpecification,
            _ => null
        };

        private static string Verb(DataModificationStatement change) => change switch
        {
            InsertStatement => "INSERT INTO",
            UpdateStatement => "UPDATE",
            DeleteStatement => "DELETE FROM",
            _ => "MERGE INTO"
        };

        /// <summary>
        /// The table or table variable a data change writes to, following an alias ("DELETE sc ... FROM
        /// dbo.ServiceChief AS sc") to what it names.
        /// </summary>
        private static TableReference ResolveTarget(DataModificationSpecification spec)
        {
            var from = spec switch
            {
                UpdateSpecification update => update.FromClause,
                DeleteSpecification delete => delete.FromClause,
                _ => null
            };
            if (from == null || spec.Target is not NamedTableReference { SchemaObject.Identifiers.Count: 1 } named)
            {
                return spec.Target;
            }

            return from.TableReferences.SelectMany(OuterTables).FirstOrDefault(t =>
                string.Equals(t.Alias?.Value, named.SchemaObject.BaseIdentifier.Value, StringComparison.OrdinalIgnoreCase)) ?? spec.Target;
        }

        /// <summary>
        /// The tables and table variables named in a FROM clause's own scope, following joins but not
        /// entering subqueries, whose aliases can't be seen outside them.
        /// </summary>
        private static IEnumerable<TableReferenceWithAlias> OuterTables(TableReference reference) => reference switch
        {
            JoinTableReference join => OuterTables(join.FirstTableReference).Concat(OuterTables(join.SecondTableReference)),
            JoinParenthesisTableReference parenthesis => OuterTables(parenthesis.Join),
            NamedTableReference named => new TableReferenceWithAlias[] { named },
            VariableTableReference variable => new TableReferenceWithAlias[] { variable },
            _ => Enumerable.Empty<TableReferenceWithAlias>()
        };

        private static string TargetName(TableReference target) => target switch
        {
            VariableTableReference variable => variable.Variable.Name,
            NamedTableReference named => string.Join(".", named.SchemaObject.Identifiers.Select(i => i.Value)),
            _ => "a table"
        };

        private static bool AssignsVariables(SelectStatement select) =>
            select.QueryExpression is QuerySpecification query && query.SelectElements.OfType<SelectSetVariable>().Any();

        /// <summary>
        /// The first sentence of the comment lines directly above the statement, or null when there are none.
        /// </summary>
        private static string? CommentLabel(TSqlStatement statement)
        {
            var tokens = statement.ScriptTokenStream;
            var lines = new List<string>();
            var lineBreaks = 0;
            for (var i = statement.FirstTokenIndex - 1; i >= 0; i--)
            {
                var token = tokens[i];
                if (token.TokenType == TSqlTokenType.WhiteSpace)
                {
                    // A blank line ends the comment block, so a comment further up isn't taken as this one's.
                    // Whitespace can come as several tokens, so line breaks are counted across them.
                    lineBreaks += token.Text.Count(c => c == '\n');
                    if (lineBreaks > 1)
                    {
                        break;
                    }
                    continue;
                }
                if (token.TokenType != TSqlTokenType.SingleLineComment)
                {
                    break;
                }
                lines.Insert(0, token.Text.TrimStart('-').Trim());
                lineBreaks = token.Text.EndsWith('\n') ? 1 : 0;
            }

            var comment = string.Join(" ", lines.Where(l => l.Length > 0));
            if (comment.Length == 0)
            {
                return null;
            }

            var end = comment.IndexOf(". ", StringComparison.Ordinal);
            var sentence = (end >= 0 ? comment[..end] : comment).TrimEnd('.', ':', ' ');
            return sentence.Length > MaxLabelLength ? sentence[..MaxLabelLength] + "..." : sentence;
        }

        private static bool HoldsCountedStatement(TSqlStatement statement)
        {
            var visitor = new CountedStatementVisitor();
            statement.Accept(visitor);
            return visitor.Found;
        }

        private sealed class CountedStatementVisitor : TSqlFragmentVisitor
        {
            public bool Found { get; private set; }

            public override void Visit(SelectStatement node) => Found = true;

            public override void Visit(DataModificationStatement node) => Found = true;
        }

        /// <summary>
        /// Finds EXEC, both on its own and in INSERT ... EXEC.
        /// </summary>
        private sealed class ExecuteVisitor : TSqlFragmentVisitor
        {
            public bool Found { get; private set; }

            public override void Visit(ExecuteSpecification node) => Found = true;
        }

        /// <summary>
        /// Finds a statement outside the ones whose changes the row counts show, at any depth. A SELECT ...
        /// INTO counts as outside unless it creates a temp table.
        /// </summary>
        private sealed class UnlistedStatementVisitor : TSqlFragmentVisitor
        {
            public bool Found { get; private set; }

            public override void Visit(TSqlStatement node)
            {
                if (node is SelectStatement { Into: { } into } && !into.BaseIdentifier.Value.StartsWith('#'))
                {
                    Found = true;
                }
                else if (node is not (SelectStatement or DataModificationStatement or DeclareVariableStatement
                    or DeclareTableVariableStatement or SetVariableStatement or PredicateSetStatement or IfStatement
                    or WhileStatement or BeginEndBlockStatement or PrintStatement or ThrowStatement or RaiseErrorStatement))
                {
                    Found = true;
                }
            }
        }
    }
}
