using System.Text.Json;
using Viper.Areas.ReportBuilder.Services;

namespace Viper.test.ReportBuilder;

/// <summary>
/// A decimal/numeric value past decimal's own range is kept as exact text (ReportQueryExecutor),
/// but still needs to sort and serialize as the number it is, not as ordinary text.
/// </summary>
public sealed class ReportWideDecimalTests
{
    [Theory]
    [InlineData("99999999999999999999999999999", "100000000000000000000000000000", -1)]
    [InlineData("100000000000000000000000000000", "99999999999999999999999999999", 1)]
    [InlineData("123456789012345678901234567890", "123456789012345678901234567890", 0)]
    [InlineData("-5", "3", -1)]
    [InlineData("3", "-5", 1)]
    [InlineData("-100000000000000000000000000000", "-99999999999999999999999999999", -1)]
    [InlineData("0", "-0.00", 0)]
    [InlineData("0", "5", -1)]
    [InlineData("-5", "0", -1)]
    [InlineData("1.5", "1.50", 0)]
    [InlineData("1.5", "1.6", -1)]
    [InlineData("01.50", "1.5", 0)]
    public void Compare_OrdersByMagnitudeAndSign_NotAsText(string left, string right, int expectedSign)
    {
        int result = ReportWideDecimal.Compare(left, right);
        Assert.Equal(expectedSign, Math.Sign(result));
    }

    [Fact]
    public void CompareTo_AgainstAnotherWideDecimal_UsesNumericCompare()
    {
        var smaller = new ReportWideDecimal("99999999999999999999999999999");
        var larger = new ReportWideDecimal("100000000000000000000000000000");

        Assert.True(smaller.CompareTo(larger) < 0);
        Assert.True(larger.CompareTo(smaller) > 0);
    }

    [Fact]
    public void ToString_ReturnsTheExactOriginalText()
    {
        var value = new ReportWideDecimal("100000000000000000000000000000.1234567890");

        Assert.Equal("100000000000000000000000000000.1234567890", value.ToString());
    }

    [Fact]
    public void JsonSerialize_WritesARawNumber_NotAQuotedString()
    {
        var value = new ReportWideDecimal("123456789012345678901234567890");

        string json = JsonSerializer.Serialize(value);

        Assert.Equal("123456789012345678901234567890", json);
    }
}
