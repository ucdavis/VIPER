using Viper.Scripts.LegacyMigration.Fixes;

namespace Viper.test.LegacyMigration;

/// <summary>
/// Tests labeling the statements behind a section's row counts and result sets. A change to a table is
/// labeled by its verb and table, following an alias to its table. A SELECT or a change to a table
/// variable is labeled by the first sentence of the comment above it. A counted statement inside IF or
/// BEGIN ... END leaves the section with no labels, since its counts can't be matched by order. So does a
/// statement that can change the database without a row count, such as TRUNCATE TABLE.
/// </summary>
[InvariantCulture]
public class FixStatementsTests
{
    private static IReadOnlyList<FixStatement>? Apply(string sql) => FixScript.Parse("-- @apply\n" + sql, "fix.sql").ApplyStatements;

    [Fact]
    public void DataChanges_AreLabeledByVerbAndTarget_FollowingAliases()
    {
        var statements = Apply("""
            DECLARE @Groups TABLE (Id int);
            DECLARE @At datetime = GETDATE();
            INSERT INTO @Groups (Id) SELECT 1;
            UPDATE i SET i.role = 'x' FROM ClinicalScheduler.dbo.InstructorSchedule AS i;
            DELETE sc OUTPUT deleted.id FROM ClinicalScheduler.dbo.ServiceChief AS sc;
            INSERT INTO ClinicalScheduler.dbo.ScheduleAudit (action) OUTPUT inserted.action VALUES ('a');
            DELETE FROM dbo.T WHERE Id = 0;
            """);

        Assert.Equal(
            [
                new FixStatement("INSERT INTO @Groups", ReturnsRows: false, ChangesData: false),
                new FixStatement("UPDATE ClinicalScheduler.dbo.InstructorSchedule", ReturnsRows: false, ChangesData: true),
                new FixStatement("DELETE FROM ClinicalScheduler.dbo.ServiceChief", ReturnsRows: true, ChangesData: true),
                new FixStatement("INSERT INTO ClinicalScheduler.dbo.ScheduleAudit", ReturnsRows: true, ChangesData: true),
                new FixStatement("DELETE FROM dbo.T", ReturnsRows: false, ChangesData: true),
            ],
            statements);
    }

    [Fact]
    public void DataChange_AliasReusedInsideASubquery_ResolvesToTheOuterTable()
    {
        var statements = Apply("""
            DECLARE @Scratch TABLE (Id int, A int);
            UPDATE t SET t.A = s.A
            FROM (SELECT t.Id, t.A FROM @Scratch AS t) AS s
            JOIN dbo.Target AS t ON t.Id = s.Id;
            """);

        Assert.Equal([new FixStatement("UPDATE dbo.Target", ReturnsRows: false, ChangesData: true)], statements);
    }

    [Fact]
    public void TableVariableChanges_AreLabeledByTheirComment_AndChangeNoData()
    {
        var statements = Apply("""
            DECLARE @Groups TABLE (Id int);
            -- Duplicate groups found, with the id to keep. Locking detail follows.
            INSERT INTO @Groups (Id) SELECT 1;
            UPDATE g SET g.Id = 2 FROM @Groups AS g;
            """);

        Assert.Equal(
            [
                new FixStatement("Duplicate groups found, with the id to keep", ReturnsRows: false, ChangesData: false),
                new FixStatement("UPDATE @Groups", ReturnsRows: false, ChangesData: false),
            ],
            statements);
    }

    [Fact]
    public void TableVariableChange_WithOutputIntoATable_ChangesData()
    {
        var statements = Apply("""
            DECLARE @Groups TABLE (Id int);
            DECLARE @Kept TABLE (Id int);
            DELETE FROM @Groups OUTPUT deleted.Id INTO dbo.Archive (Id);
            DELETE FROM @Groups OUTPUT deleted.Id INTO @Kept (Id);
            """);

        Assert.Equal(
            [
                new FixStatement("DELETE FROM @Groups", ReturnsRows: false, ChangesData: true),
                new FixStatement("DELETE FROM @Groups", ReturnsRows: false, ChangesData: false),
            ],
            statements);
    }

    [Fact]
    public void TableChanges_KeepTheirVerbAndTable_EvenUnderAComment()
    {
        var statements = Apply("-- Remove the zeros.\nDELETE FROM dbo.T WHERE Id = 0;\n");

        Assert.Equal([new FixStatement("DELETE FROM dbo.T", ReturnsRows: false, ChangesData: true)], statements);
    }

    [Fact]
    public void Selects_AreLabeledByTheFirstSentenceOfTheCommentAbove()
    {
        var statements = Apply("""
            -- Groups left: should be 0. More detail
            -- on a second line.
            SELECT COUNT(*) AS GroupsLeft FROM dbo.T;

            -- A comment separated by a blank line belongs to nothing.

            SELECT 1 AS Plain;
            WITH cte AS (SELECT 1 AS x)
            SELECT x FROM cte;
            """);

        Assert.Equal(
            [
                new FixStatement("Groups left: should be 0", ReturnsRows: true, ChangesData: false),
                new FixStatement("SELECT", ReturnsRows: true, ChangesData: false),
                new FixStatement("SELECT", ReturnsRows: true, ChangesData: false),
            ],
            statements);
    }

    [Fact]
    public void SelectThatAssignsVariables_ReturnsNoRows()
    {
        var statements = Apply("DECLARE @n int;\nSELECT @n = COUNT(*) FROM dbo.T;\nDELETE FROM dbo.T;\n");

        Assert.False(statements![0].ReturnsRows);
    }

    [Fact]
    public void IfWithoutCountedStatements_KeepsTheLabels()
    {
        var statements = Apply("""
            IF EXISTS (SELECT 1 FROM dbo.D WHERE Id = 0)
                THROW 50002, 'stop', 1;
            DELETE FROM dbo.T;
            """);

        Assert.Equal([new FixStatement("DELETE FROM dbo.T", ReturnsRows: false, ChangesData: true)], statements);
    }

    [Theory]
    [InlineData("IF 1 = 1\n    DELETE FROM dbo.T;\n")]
    [InlineData("BEGIN\n    DELETE FROM dbo.T;\nEND\n")]
    [InlineData("WHILE 1 = 0\n    SELECT 1;\n")]
    public void CountedStatementInsideControlFlow_GivesNoLabels(string sql)
    {
        Assert.Null(Apply(sql));
    }

    [Theory]
    [InlineData("EXEC dbo.Cleanup;\nDELETE FROM dbo.T;\n")]
    [InlineData("EXEC sp_executesql N'DELETE FROM dbo.T';\n")]
    [InlineData("INSERT INTO dbo.T (Id) EXEC dbo.Ids;\n")]
    [InlineData("IF 1 = 0\n    EXEC dbo.Cleanup;\nDELETE FROM dbo.T;\n")]
    public void SectionRunningExec_GivesNoLabels(string sql)
    {
        Assert.Null(Apply(sql));
    }

    [Theory]
    [InlineData("TRUNCATE TABLE dbo.Log;\nDELETE FROM dbo.T;\n")]
    [InlineData("DELETE FROM dbo.T;\nALTER TABLE dbo.T ADD CONSTRAINT UQ_T_Code UNIQUE (Code);\n")]
    [InlineData("SELECT Id INTO dbo.T_Backup FROM dbo.T;\nDELETE FROM dbo.T;\n")]
    [InlineData("CREATE TABLE #Keep (Id int);\nDELETE FROM dbo.T;\n")]
    [InlineData("IF 1 = 0\n    TRUNCATE TABLE dbo.Log;\nDELETE FROM dbo.T;\n")]
    public void StatementOutsideTheCountedOnes_GivesNoLabels(string sql)
    {
        Assert.Null(Apply(sql));
    }

    [Fact]
    public void SelectIntoATempTable_KeepsTheLabels()
    {
        var statements = Apply("SELECT Id INTO #Keep FROM dbo.T;\nDELETE FROM dbo.T;\n");

        Assert.Equal(
            [
                new FixStatement("SELECT", ReturnsRows: false, ChangesData: false),
                new FixStatement("DELETE FROM dbo.T", ReturnsRows: false, ChangesData: true),
            ],
            statements);
    }

    [Fact]
    public void AbsentSection_HasNoStatements()
    {
        var script = FixScript.Parse("-- @apply\nDELETE FROM dbo.T;\n", "fix.sql");

        Assert.Empty(script.PreviewStatements!);
        Assert.Empty(script.VerifyStatements!);
    }
}
