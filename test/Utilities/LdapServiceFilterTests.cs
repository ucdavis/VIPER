using System.Runtime.Versioning;
using Viper.Classes.Utilities;

namespace Test.Utilities;

[SupportedOSPlatform("windows")]
public class LdapServiceFilterTests
{
    [Theory]
    // Benign baseline
    [InlineData("smith", "smith")]
    // Injection payloads
    [InlineData("*)(objectClass=*", @"\2a\29\28objectClass=\2a")]
    [InlineData("admin)(|", @"admin\29\28|")]
    [InlineData(@"a\b", @"a\5cb")]
    // Real-world benign inputs that contain characters requiring escape
    [InlineData("Mary Ann", "Mary Ann")]                 // space — not escaped
    [InlineData("O'Brien", "O'Brien")]                   // apostrophe — not escaped
    [InlineData("Smith-Jones", "Smith-Jones")]           // hyphen — not escaped
    [InlineData("Smith (Jr)", @"Smith \28Jr\29")]        // parens in names — must be escaped
    public void BuildUsersContactFilter_EscapesValuePerRfc4515(string input, string expectedEscaped)
    {
        var filter = LdapService.BuildUsersContactFilter(input);

        var expected =
            $"(|(telephoneNumber=*{expectedEscaped})" +
            $"(sn={expectedEscaped}*)" +
            $"(givenName={expectedEscaped}*)" +
            $"(uid={expectedEscaped}*)" +
            $"(cn={expectedEscaped})" +
            $"(mail={expectedEscaped}*))";

        Assert.Equal(expected, filter);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void BuildUsersContactFilter_ReturnsNullForEmptyInput(string? input)
    {
        var filter = LdapService.BuildUsersContactFilter(input);

        Assert.Null(filter);
    }

    [Theory]
    [InlineData("1234567890", "1234567890")]
    [InlineData("*)(objectClass=*", @"\2a\29\28objectClass=\2a")]
    [InlineData("admin)(|", @"admin\29\28|")]
    [InlineData(@"a\b", @"a\5cb")]
    public void BuildUserByIDFilter_EscapesValuePerRfc4515(string input, string expectedEscaped)
    {
        var filter = LdapService.BuildUserByIDFilter(input);

        Assert.Equal($"(ucdpersoniamid = {expectedEscaped})", filter);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void BuildUserByIDFilter_ReturnsNullForEmptyInput(string? input)
    {
        var filter = LdapService.BuildUserByIDFilter(input);

        Assert.Null(filter);
    }
}
