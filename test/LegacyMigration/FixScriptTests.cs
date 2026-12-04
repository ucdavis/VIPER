using Viper.Scripts.LegacyMigration.Fixes;

namespace Viper.test.LegacyMigration;

/// <summary>
/// Tests splitting a fix file into its sections and refusing files the runner can't run safely: those
/// with SQL outside a section, transaction statements, SET NOCOUNT ON, more than one batch, or a syntax
/// error. It also checks every fix file under Areas, and which fix names are accepted.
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
    [InlineData("-- @apply\nDELETE FROM dbo.T;\nGO\nDELETE FROM dbo.U;\n", "more than one batch")]
    [InlineData("-- @apply\nDELETE FROM WHERE;\n", "syntax error")]
    public void Parse_UnsafeOrBrokenFile_IsRefusedSayingWhy(string text, string expected)
    {
        var ex = Assert.Throws<ArgumentException>(() => FixScript.Parse(text, "fix.sql"));

        Assert.StartsWith("fix.sql cannot be run:", ex.Message);
        Assert.Contains(expected, ex.Message);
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
