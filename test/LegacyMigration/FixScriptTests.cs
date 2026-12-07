using Viper.Scripts.LegacyMigration.Fixes;

namespace Viper.test.LegacyMigration;

/// <summary>
/// Tests splitting a fix file into its sections and refusing files the runner can't run safely: those
/// with SQL outside a section, transaction statements, SET NOCOUNT ON, GO, a syntax
/// error, or a write in @preview or @verify. It also checks every fix file under Areas, and which fix names are
/// accepted.
/// </summary>
[InvariantCulture]
public class FixScriptTests
{
    private const string Valid = """
        /*
        Header comments are allowed.
        */
        -- @safeText: role, Action
        -- @preview
        SELECT 1 AS Id;
        -- @apply
        DELETE FROM dbo.T WHERE Id = 0;
        -- @verify
        SELECT COUNT(*) AS LeftOver FROM dbo.T WHERE Id = 0;
        """;

    [Fact]
    public void Parse_ValidFile_SplitsSectionsAndReadsSafeText()
    {
        var script = FixScript.Parse(Valid, "fix.sql");

        Assert.Contains("SELECT 1 AS Id", script.Preview);
        Assert.Contains("DELETE FROM dbo.T", script.Apply);
        Assert.DoesNotContain("SELECT 1 AS Id", script.Apply);
        Assert.Contains("LeftOver", script.Verify);
        Assert.True(script.SafeText.Contains("ROLE"));
        Assert.True(script.SafeText.Contains("action"));
        Assert.Equal(2, script.SafeText.Count);
    }

    [Fact]
    public void Parse_OnlyApply_LeavesOtherSectionsEmpty()
    {
        var script = FixScript.Parse("-- @apply\r\nUPDATE dbo.T SET A = 1;\r\n", "fix.sql");

        Assert.Equal("", script.Preview);
        Assert.Equal("", script.Verify);
        Assert.Empty(script.SafeText);
    }

    [Theory]
    [InlineData("-- @preview\nSELECT 1;\n", "the @apply section is missing or empty")]
    [InlineData("-- @apply\n\n-- @verify\nSELECT 1;\n", "the @apply section is missing or empty")]
    [InlineData("SELECT 1;\n-- @apply\nDELETE FROM dbo.T;\n", "the text before the first section holds SQL")]
    [InlineData("-- @apply\nDELETE FROM dbo.T;\n-- @apply\nDELETE FROM dbo.U;\n", "the @apply section appears more than once")]
    [InlineData("-- @apply\nBEGIN TRANSACTION;\nDELETE FROM dbo.T;\n", "begins a transaction")]
    [InlineData("-- @apply\nDELETE FROM dbo.T;\nCOMMIT;\n", "commits")]
    [InlineData("-- @apply\nDELETE FROM dbo.T;\nROLLBACK TRANSACTION;\n", "rolls back")]
    [InlineData("-- @apply\nSAVE TRANSACTION here;\nDELETE FROM dbo.T;\n", "saves a transaction point")]
    [InlineData("-- @apply\nSET NOCOUNT ON;\nDELETE FROM dbo.T;\n", "SET NOCOUNT")]
    [InlineData("-- @apply\nDELETE FROM dbo.T;\nGO\nDELETE FROM dbo.U;\n", "uses GO")]
    [InlineData("-- @apply\nDELETE FROM dbo.T;\nGO\n", "uses GO")]
    [InlineData("-- @apply\nDELETE FROM WHERE;\n", "syntax error")]
    [InlineData("-- @apply\n-- TODO\n", "the @apply section holds only comments")]
    [InlineData("-- @apply\nDELETE FROM dbo.T;\n-- @verify\nUPDATE dbo.T SET A = 1;\n", "@verify section uses UPDATE")]
    [InlineData("-- @apply\nDELETE FROM dbo.T;\n-- @verify\nINSERT INTO dbo.T (A) VALUES (1);\n", "@verify section uses INSERT")]
    [InlineData("-- @apply\nDELETE FROM dbo.T;\n-- @verify\nDELETE FROM dbo.T;\n", "@verify section uses DELETE")]
    [InlineData("-- @apply\nDELETE FROM dbo.T;\n-- @verify\nTRUNCATE TABLE dbo.T;\n", "@verify section uses TRUNCATE TABLE")]
    [InlineData("-- @apply\nDELETE FROM dbo.T;\n-- @verify\nSELECT A INTO dbo.Copy FROM dbo.T;\n", "@verify section uses SELECT ... INTO")]
    [InlineData("-- @apply\nDELETE FROM dbo.T;\n-- @verify\nEXEC dbo.Cleanup;\n", "@verify section uses EXEC")]
    [InlineData("-- @apply\nDELETE FROM dbo.T;\n-- @verify\nDROP TABLE dbo.T;\n", "@verify section uses DROP TABLE")]
    [InlineData("-- @apply\nDELETE FROM dbo.T;\n-- @verify\nALTER TABLE dbo.T DROP COLUMN A;\n", "@verify section uses ALTER TABLE")]
    [InlineData("-- @preview\nUPDATE dbo.T SET A = 1;\n-- @apply\nDELETE FROM dbo.T;\n", "@preview section uses UPDATE, which would change what @apply sees")]
    [InlineData("-- @preview\nEXEC dbo.Report;\n-- @apply\nDELETE FROM dbo.T;\n", "@preview section uses EXEC")]
    public void Parse_UnsafeOrBrokenFile_IsRefusedSayingWhy(string text, string expected)
    {
        var ex = Assert.Throws<ArgumentException>(() => FixScript.Parse(text, "fix.sql"));

        Assert.StartsWith("fix.sql cannot be run:", ex.Message);
        Assert.Contains(expected, ex.Message);
    }

    [Fact]
    public void Parse_WritesInApply_AreAllowed()
    {
        var script = FixScript.Parse(
            "-- @apply\nUPDATE dbo.T SET A = 1;\nINSERT INTO dbo.T (A) VALUES (1);\nTRUNCATE TABLE dbo.U;\nSELECT A INTO #copy FROM dbo.T;\nEXEC dbo.Cleanup;\n-- @verify\nSELECT COUNT(*) AS RowsLeft FROM dbo.T;\n",
            "fix.sql");

        Assert.Contains("TRUNCATE", script.Apply);
    }

    [Fact]
    public void Parse_ReadOnlyVerify_IsAllowed()
    {
        var script = FixScript.Parse(
            "-- @apply\nDELETE FROM dbo.T;\n-- @verify\nDECLARE @Left int;\nSET @Left = (SELECT COUNT(*) FROM dbo.T);\nIF @Left > 0\nBEGIN\n    PRINT 'Rows left';\nEND\nSELECT @Left AS RowsLeft;\n",
            "fix.sql");

        Assert.Contains("RowsLeft", script.Verify);
    }

    [Fact]
    public void Parse_SetNocountOff_IsAllowed()
    {
        var script = FixScript.Parse("-- @apply\nSET NOCOUNT OFF;\nDELETE FROM dbo.T;\n", "fix.sql");

        Assert.Contains("DELETE", script.Apply);
    }

    [Fact]
    public void Load_MissingFile_SaysWhere()
    {
        var path = Path.Join(Path.GetTempPath(), $"no-such-fix-{Guid.NewGuid():N}.sql");

        var ex = Assert.Throws<ArgumentException>(() => FixScript.Load(path));

        Assert.Contains(path, ex.Message);
    }

    [Fact]
    public void CommittedFixFiles_AllParse()
    {
        var areas = Path.Join(RepoRoot(), "web", "Scripts", "LegacyMigration", "Areas");
        var files = Directory.GetDirectories(areas, "fixes", SearchOption.AllDirectories)
            .SelectMany(dir => Directory.GetFiles(dir, "*.sql"))
            .ToList();

        Assert.NotEmpty(files);
        Assert.All(files, file =>
        {
            var script = FixScript.Load(file);
            Assert.NotEmpty(script.Apply.Trim());
            Assert.NotNull(script.ApplyStatements);
        });
    }

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Join(dir.FullName, "web", "Scripts", "LegacyMigration", "LegacyMigration.csproj")))
        {
            dir = dir.Parent;
        }
        return dir?.FullName ?? throw new InvalidOperationException("Could not find the repository root above the test output.");
    }

    [Theory]
    [InlineData("01-InstructorSchedule-merge")]
    [InlineData("fix_2")]
    public void ValidateFixName_PlainName_IsAccepted(string name)
    {
        Assert.Equal(name, FixRunner.ValidateFixName(name));
    }

    [Theory]
    [InlineData("")]
    [InlineData("..\\other")]
    [InlineData("fix.sql")]
    [InlineData("a b")]
    public void ValidateFixName_PathOrOddCharacters_AreRefused(string name)
    {
        Assert.Throws<ArgumentException>(() => FixRunner.ValidateFixName(name));
    }
}
