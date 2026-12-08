using System.Text.Json;
using System.Text.Json.Serialization;

namespace Viper.Areas.ReportBuilder.Services;

/// <summary>
/// A <c>decimal</c>/<c>numeric</c> value past <see cref="decimal"/>'s own range
/// (<see cref="ReportQueryExecutor"/> reads it as the exact text <see cref="System.Data.SqlTypes.SqlDecimal"/>
/// prints, rather than letting the read overflow). Compares and serializes as the number it is,
/// not as the ordinary text it happens to be stored as, so in-memory sorting and paging still put
/// it in its numeric place and the API still returns it as a number.
/// </summary>
[JsonConverter(typeof(ReportWideDecimalJsonConverter))]
public sealed class ReportWideDecimal : IComparable
{
    public string Text { get; }

    public ReportWideDecimal(string text)
    {
        Text = text;
    }

    public override string ToString()
    {
        return Text;
    }

    public int CompareTo(object? obj)
    {
        return obj is ReportWideDecimal other ? Compare(Text, other.Text) : 1;
    }

    public override bool Equals(object? obj)
    {
        return obj is ReportWideDecimal other && Compare(Text, other.Text) == 0;
    }

    /// <summary>
    /// Hashes the parsed, sign/zero-normalized magnitude rather than the raw text, so two
    /// differently-formatted but numerically equal values (<c>"1"</c> and <c>"1.0"</c>), which
    /// <see cref="Compare"/> treats as equal, also hash equal.
    /// </summary>
    public override int GetHashCode()
    {
        Parsed parsed = Parse(Text);
        bool negative = parsed.Negative && !parsed.IsZero;
        string fraction = parsed.IsZero ? string.Empty : parsed.Fraction.TrimEnd('0');
        string whole = parsed.IsZero ? "0" : parsed.Whole;
        return HashCode.Combine(negative, whole, fraction);
    }

    public static bool operator ==(ReportWideDecimal? left, ReportWideDecimal? right)
    {
        return left is null ? right is null : left.Equals(right);
    }

    public static bool operator !=(ReportWideDecimal? left, ReportWideDecimal? right)
    {
        return !(left == right);
    }

    public static bool operator <(ReportWideDecimal left, ReportWideDecimal right)
    {
        return left.CompareTo(right) < 0;
    }

    public static bool operator <=(ReportWideDecimal left, ReportWideDecimal right)
    {
        return left.CompareTo(right) <= 0;
    }

    public static bool operator >(ReportWideDecimal left, ReportWideDecimal right)
    {
        return left.CompareTo(right) > 0;
    }

    public static bool operator >=(ReportWideDecimal left, ReportWideDecimal right)
    {
        return left.CompareTo(right) >= 0;
    }

    /// <summary>
    /// Compares two SQL Server decimal literals (an optional leading '-', digits, an optional '.'
    /// and more digits) by magnitude and sign, not as text: "100" needs to sort after "99", which
    /// ordinary string comparison gets backwards once the values run past a handful of digits.
    /// </summary>
    internal static int Compare(string left, string right)
    {
        Parsed l = Parse(left);
        Parsed r = Parse(right);
        bool leftNegative = l.Negative && !l.IsZero;
        bool rightNegative = r.Negative && !r.IsZero;
        if (leftNegative != rightNegative)
        {
            return leftNegative ? -1 : 1;
        }

        int magnitude = CompareMagnitude(l, r);
        return leftNegative ? -magnitude : magnitude;
    }

    private readonly record struct Parsed(bool Negative, string Whole, string Fraction, bool IsZero);

    private static Parsed Parse(string text)
    {
        bool negative = text.StartsWith('-');
        ReadOnlySpan<char> body = negative ? text.AsSpan(1) : text.AsSpan();
        int dot = body.IndexOf('.');
        string whole = (dot < 0 ? body : body[..dot]).ToString().TrimStart('0');
        string fraction = dot < 0 ? string.Empty : body[(dot + 1)..].ToString();
        if (whole.Length == 0)
        {
            whole = "0";
        }

        bool isZero = whole == "0" && fraction.AsSpan().TrimEnd('0').Length == 0;
        return new Parsed(negative, whole, fraction, isZero);
    }

    private static int CompareMagnitude(Parsed left, Parsed right)
    {
        if (left.Whole.Length != right.Whole.Length)
        {
            return left.Whole.Length.CompareTo(right.Whole.Length);
        }

        int wholeCompare = string.CompareOrdinal(left.Whole, right.Whole);
        if (wholeCompare != 0)
        {
            return wholeCompare;
        }

        int fractionLength = Math.Max(left.Fraction.Length, right.Fraction.Length);
        return string.CompareOrdinal(left.Fraction.PadRight(fractionLength, '0'), right.Fraction.PadRight(fractionLength, '0'));
    }
}

/// <summary>Writes the exact decimal text as a JSON number, the same as an in-range decimal serializes.</summary>
internal sealed class ReportWideDecimalJsonConverter : JsonConverter<ReportWideDecimal>
{
    public override ReportWideDecimal Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        throw new NotSupportedException("A wide decimal is only ever produced by reading a report's SQL results, never by parsing a request.");
    }

    public override void Write(Utf8JsonWriter writer, ReportWideDecimal value, JsonSerializerOptions options)
    {
        writer.WriteRawValue(value.Text, skipInputValidation: true);
    }
}
