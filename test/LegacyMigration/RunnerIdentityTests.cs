using Viper.Scripts.LegacyMigration.Fixes;

namespace Viper.test.LegacyMigration;

/// <summary>
/// Tests that the person running a fix is found by matching the Windows user name to exactly one
/// LoginId in VIPER, and that the run stops when no person or several people match.
/// </summary>
[InvariantCulture]
public class RunnerIdentityTests
{
    private const string Lookup = "FROM [users].[Person] AS p WHERE p.LoginId = @loginId";

    [Fact]
    public void FindMothraId_OnePerson_ReturnsTheirMothraIdTrimmed()
    {
        using var viper = new FakeDatabase().Answer(Lookup, ["12345678 "]);

        Assert.Equal("12345678", RunnerIdentity.FindMothraId(viper, "jdoe"));
        Assert.Equal("jdoe", viper.Queries.Single().Parameters.Single().Value);
    }

    [Fact]
    public void FindMothraId_NoPerson_SaysSo()
    {
        using var viper = new FakeDatabase().Answer(Lookup);

        var ex = Assert.Throws<InvalidOperationException>(() => RunnerIdentity.FindMothraId(viper, "svc-sql"));

        Assert.Contains("No person in VIPER has LoginId 'svc-sql'", ex.Message);
    }

    [Fact]
    public void FindMothraId_SeveralPeople_RefusesToGuess()
    {
        using var viper = new FakeDatabase().Answer(Lookup, ["12345678"], ["87654321"]);

        var ex = Assert.Throws<InvalidOperationException>(() => RunnerIdentity.FindMothraId(viper, "jdoe"));

        Assert.Contains("matches 2 MothraIds", ex.Message);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void FindMothraId_EmptyUserName_IsRefusedWithoutAQuery(string userName)
    {
        using var viper = new FakeDatabase();

        Assert.Throws<InvalidOperationException>(() => RunnerIdentity.FindMothraId(viper, userName));
        Assert.Empty(viper.Queries);
    }
}
