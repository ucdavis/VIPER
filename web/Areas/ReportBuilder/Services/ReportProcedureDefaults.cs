using System.Text;

namespace Viper.Areas.ReportBuilder.Services;

/// <summary>
/// SQL Server's catalog views don't record whether a T-SQL procedure's parameter has a default:
/// <c>sys.parameters.has_default_value</c> is maintained only for CLR objects and reads false for
/// every T-SQL parameter regardless of whether it has one. The only place the default is recorded
/// is the procedure's own CREATE text, so that's what this reads it back out of.
/// </summary>
public static class ReportProcedureDefaults
{
    /// <summary>
    /// The names (with their leading @, matching <c>sys.parameters.name</c>) of the parameters
    /// this procedure's own text declares a default for; empty if the text is unavailable (the
    /// caller lacks VIEW DEFINITION) or this isn't a recognized CREATE PROCEDURE statement.
    /// Parsed rather than looked up, so it's necessarily best-effort: an unusual parameter list
    /// (a default expression with its own nested procedure-option-like "AS", say) could be read
    /// wrong, but an ordinary one, however formatted, reads correctly.
    /// </summary>
    public static IReadOnlySet<string> ParameterNamesWithDefaults(string? definition)
    {
        var result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(definition))
        {
            return result;
        }

        // Comments are blanked out (same length, so later string-literal spans still line up)
        // once, up front, rather than in each of the three passes below.
        string text = StripComments(definition);
        string? header = ParameterListHeader(text);
        if (header is null)
        {
            return result;
        }

        header = UnwrapParameterList(header);

        foreach (string segment in TopLevelSegments(header, ','))
        {
            string? name = FirstParameterName(segment);
            if (name is not null && HasTopLevelEquals(segment))
            {
                result.Add(name);
            }
        }

        return result;
    }

    /// <summary>
    /// The first <c>@name</c> token in <paramref name="segment"/> that isn't inside a quoted
    /// string or a bracketed/quoted identifier (the first segment also carries the "CREATE [OR
    /// ALTER] PROC[EDURE] name" text ahead of its parameter, which can itself contain an '@', as
    /// in <c>[mail@archive]</c>); null if there's none. Matches whatever SQL Server would accept
    /// as an identifier, not just ASCII, so "@Année" is captured whole.
    /// </summary>
    private static string? FirstParameterName(string segment)
    {
        int i = 0;
        int n = segment.Length;
        while (i < n)
        {
            int skipped = SkipQuotedOrBracketed(segment, i);
            if (skipped != i)
            {
                i = skipped;
                continue;
            }

            if (segment[i] == '@' && i + 1 < n && IsIdentifierStartChar(segment[i + 1]))
            {
                int start = i;
                int j = i + 2;
                while (j < n && IsIdentifierChar(segment[j]))
                {
                    j++;
                }

                return segment[start..j];
            }

            i++;
        }

        return null;
    }

    /// <summary>Line and block comments replaced with spaces; a string or bracketed name is left untouched, even one that looks like a comment inside.</summary>
    private static string StripComments(string text)
    {
        var result = new StringBuilder(text.Length);
        int i = 0;
        int n = text.Length;
        while (i < n)
        {
            char c = text[i];
            if (c == '-' && i + 1 < n && text[i + 1] == '-')
            {
                int stop = text.IndexOf('\n', i) is var end && end < 0 ? n : end;
                result.Append(' ', stop - i);
                i = stop;
                continue;
            }

            if (c == '/' && i + 1 < n && text[i + 1] == '*')
            {
                // SQL Server allows block comments to nest, unlike the ANSI standard, so a
                // "/*" inside one opens another level rather than being ignored.
                int depth = 1;
                int stop = i + 2;
                while (stop < n && depth > 0)
                {
                    if (stop + 1 < n && text[stop] == '/' && text[stop + 1] == '*')
                    {
                        depth++;
                        stop += 2;
                    }
                    else if (stop + 1 < n && text[stop] == '*' && text[stop + 1] == '/')
                    {
                        depth--;
                        stop += 2;
                    }
                    else
                    {
                        stop++;
                    }
                }

                result.Append(' ', stop - i);
                i = stop;
                continue;
            }

            if (c == '\'')
            {
                int end = SkipDelimited(text, i + 1, '\'');
                result.Append(text, i, end - i + 1);
                i = end + 1;
                continue;
            }

            if (c == '[')
            {
                int end = SkipDelimited(text, i + 1, ']');
                result.Append(text, i, end - i + 1);
                i = end + 1;
                continue;
            }

            if (c == '"')
            {
                int end = SkipDelimited(text, i + 1, '"');
                result.Append(text, i, end - i + 1);
                i = end + 1;
                continue;
            }

            result.Append(c);
            i++;
        }

        return result.ToString();
    }

    /// <summary>
    /// Everything from the start of the CREATE statement up to (not including) the "AS" that ends
    /// the parameter list: the first one at top-level nesting that isn't itself part of a
    /// parameter's own optional "<c>@name AS type</c>" syntax. Null if there's no such "AS" (the
    /// text isn't a procedure definition SQL Server would accept).
    /// </summary>
    private static string? ParameterListHeader(string text)
    {
        int depth = 0;
        int i = 0;
        int n = text.Length;
        while (i < n)
        {
            int skipped = SkipQuotedOrBracketed(text, i);
            if (skipped != i)
            {
                i = skipped;
                continue;
            }

            char c = text[i];
            if (c == '(')
            {
                depth++;
                i++;
                continue;
            }

            if (c == ')')
            {
                depth--;
                i++;
                continue;
            }

            if (depth == 0 && IsWordAt(text, i, "AS") && !ImmediatelyAfterParameterName(text, i))
            {
                return text[..i];
            }

            i++;
        }

        return null;
    }

    /// <summary>
    /// If <paramref name="text"/> starts a single-quoted string, a double-quoted identifier (valid
    /// under the default <c>QUOTED_IDENTIFIER ON</c>), or a bracketed identifier at <paramref
    /// name="i"/>, the index just past its closing delimiter; otherwise <paramref name="i"/>
    /// unchanged, leaving the caller to handle an ordinary character.
    /// </summary>
    private static int SkipQuotedOrBracketed(string text, int i)
    {
        char c = text[i];
        if (c == '\'')
        {
            return SkipDelimited(text, i + 1, '\'') + 1;
        }

        if (c == '"')
        {
            return SkipDelimited(text, i + 1, '"') + 1;
        }

        if (c == '[')
        {
            return SkipDelimited(text, i + 1, ']') + 1;
        }

        return i;
    }

    /// <summary>
    /// Blanks out one pair of parentheses that wraps the whole parameter list (same length, so
    /// later spans still line up): <c>CREATE PROC x (@a int = 1, @b int = 2) AS</c> is valid
    /// T-SQL, though unusual, and the depth they add would put every parameter's top-level ','
    /// and '=' one level deep, so <see cref="TopLevelSegments"/> would never split it and
    /// <see cref="HasTopLevelEquals"/> would never find a default. Detected as the first
    /// top-level '(' whose match is the header's last non-space character - the only shape a
    /// parameter list can have where that's true, since a default expression's own parens can't
    /// span past a later parameter's declaration.
    /// </summary>
    private static string UnwrapParameterList(string header)
    {
        int end = header.Length - 1;
        while (end >= 0 && char.IsWhiteSpace(header[end]))
        {
            end--;
        }

        if (end < 0 || header[end] != ')')
        {
            return header;
        }

        int i = 0;
        int n = header.Length;
        while (i < n)
        {
            int skipped = SkipQuotedOrBracketed(header, i);
            if (skipped != i)
            {
                i = skipped;
                continue;
            }

            if (header[i] == '(')
            {
                if (MatchingParen(header, i) != end)
                {
                    return header; // An ordinary type or default's own parens, not a wrap.
                }

                char[] chars = header.ToCharArray();
                chars[i] = ' ';
                chars[end] = ' ';
                return new string(chars);
            }

            i++;
        }

        return header;
    }

    /// <summary>The index of the ')' matching the '(' at <paramref name="open"/>, skipping quoted/bracketed spans; the text's end if it's never closed.</summary>
    private static int MatchingParen(string text, int open)
    {
        int depth = 0;
        int i = open;
        int n = text.Length;
        while (i < n)
        {
            int skipped = SkipQuotedOrBracketed(text, i);
            if (skipped != i)
            {
                i = skipped;
                continue;
            }

            if (text[i] == '(')
            {
                depth++;
            }
            else if (text[i] == ')')
            {
                depth--;
                if (depth == 0)
                {
                    return i;
                }
            }

            i++;
        }

        return n - 1;
    }

    /// <summary>The segments of <paramref name="text"/> split on <paramref name="separator"/> where it occurs at paren depth 0, outside any string or bracketed name.</summary>
    private static List<string> TopLevelSegments(string text, char separator)
    {
        var segments = new List<string>();
        int depth = 0;
        int start = 0;
        int i = 0;
        int n = text.Length;
        while (i < n)
        {
            int skipped = SkipQuotedOrBracketed(text, i);
            if (skipped != i)
            {
                i = skipped;
                continue;
            }

            char c = text[i];
            if (c == '(')
            {
                depth++;
            }
            else if (c == ')')
            {
                depth--;
            }
            else if (c == separator && depth == 0)
            {
                segments.Add(text[start..i]);
                start = i + 1;
            }

            i++;
        }

        segments.Add(text[start..]);
        return segments;
    }

    /// <summary>Whether this parameter segment has a default: a bare = outside its type's own parens, string or bracketed name.</summary>
    private static bool HasTopLevelEquals(string segment)
    {
        int depth = 0;
        int i = 0;
        int n = segment.Length;
        while (i < n)
        {
            int skipped = SkipQuotedOrBracketed(segment, i);
            if (skipped != i)
            {
                i = skipped;
                continue;
            }

            char c = segment[i];
            if (c == '(')
            {
                depth++;
            }
            else if (c == ')')
            {
                depth--;
            }
            else if (c == '=' && depth == 0)
            {
                return true;
            }

            i++;
        }

        return false;
    }

    /// <summary>The index just after the delimiter closing a '...' or [...] span that started at <paramref name="start"/>, doubled to escape (e.g. '' or ]]); the text's end if it's never closed.</summary>
    private static int SkipDelimited(string text, int start, char closing)
    {
        int i = start;
        while (i < text.Length)
        {
            if (text[i] == closing)
            {
                if (i + 1 < text.Length && text[i + 1] == closing)
                {
                    i += 2;
                    continue;
                }

                return i;
            }

            i++;
        }

        return text.Length - 1;
    }

    private static bool IsWordAt(string text, int index, string word)
    {
        if (index + word.Length > text.Length
            || string.Compare(text, index, word, 0, word.Length, StringComparison.OrdinalIgnoreCase) != 0)
        {
            return false;
        }

        bool leftOk = index == 0 || !IsIdentifierChar(text[index - 1]);
        bool rightOk = index + word.Length == text.Length || !IsIdentifierChar(text[index + word.Length]);
        return leftOk && rightOk;
    }

    /// <summary>Whether the token right before a word (skipping whitespace) is a parameter name: the optional "<c>@name AS type</c>" form, not the parameter list's closing "AS".</summary>
    private static bool ImmediatelyAfterParameterName(string text, int beforeIndex)
    {
        int j = beforeIndex - 1;
        while (j >= 0 && char.IsWhiteSpace(text[j]))
        {
            j--;
        }

        if (j < 0 || !IsIdentifierChar(text[j]))
        {
            return false;
        }

        while (j >= 0 && IsIdentifierChar(text[j]))
        {
            j--;
        }

        return j >= 0 && text[j] == '@';
    }

    private static bool IsIdentifierChar(char c)
    {
        return char.IsLetterOrDigit(c) || c is '_' or '#' or '$';
    }

    private static bool IsIdentifierStartChar(char c)
    {
        return char.IsLetter(c) || c == '_';
    }
}
