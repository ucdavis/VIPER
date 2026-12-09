using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using HtmlAgilityPack;

namespace Viper.Areas.Personnel.Models.Eis;

/// <summary>
/// Turns the HTML that MyInfoVault stores into plain text, so the page never renders HTML it
/// didn't write. The legacy page stripped tags from memberships but output boards, honors and
/// the focus areas as raw HTML.
/// </summary>
public static partial class EisHtmlText
{
    private static readonly string[] ItemTags = ["p", "li"];

    /// <summary>
    /// Block-level and line-break tags: HtmlAgilityPack's InnerText runs their text together with
    /// no separator (<c>&lt;p&gt;Board&lt;/p&gt;&lt;p&gt;License&lt;/p&gt;</c> and
    /// <c>Board&lt;br&gt;License</c> both become "BoardLicense"), unlike inline tags such as
    /// <c>b</c>, which should stay joined (<c>Vet&lt;b&gt;erinary&lt;/b&gt;</c> is "Veterinary").
    /// </summary>
    private static readonly HashSet<string> BlockTags = new(StringComparer.OrdinalIgnoreCase)
    {
        "p", "li", "div", "ul", "ol", "br", "h1", "h2", "h3", "h4", "h5", "h6", "tr", "table", "blockquote", "hr",
    };

    /// <summary>The text of <paramref name="html"/>, entities decoded and whitespace collapsed; null when blank.</summary>
    public static string? ToText(string? html)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            return null;
        }

        var document = new HtmlDocument();
        document.LoadHtml(html);
        return Clean(ExtractText(document.DocumentNode));
    }

    /// <summary>
    /// The paragraphs or list items of <paramref name="html"/> as separate texts, with any text
    /// outside them kept as its own item in document order; or the whole text as one item when it
    /// has none of either. The legacy page turned each paragraph into a bullet.
    /// </summary>
    public static IReadOnlyList<string> ToItems(string? html)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            return [];
        }

        var document = new HtmlDocument();
        document.LoadHtml(html);

        List<string> items = [];
        StringBuilder outsideText = new();

        void FlushOutsideText()
        {
            if (Clean(outsideText.ToString()) is { } text)
            {
                items.Add(text);
            }
            outsideText.Clear();
        }

        // A node nested inside another item (a <p> inside a <li>, say) is already part of that
        // ancestor's own extracted text, so it must not also be walked as a second, separate item.
        void Walk(HtmlNode node)
        {
            foreach (HtmlNode child in node.ChildNodes)
            {
                if (child.NodeType == HtmlNodeType.Element && ItemTags.Contains(child.Name, StringComparer.OrdinalIgnoreCase))
                {
                    FlushOutsideText();
                    if (Clean(ExtractText(child)) is { } text)
                    {
                        items.Add(text);
                    }
                }
                else if (child.NodeType == HtmlNodeType.Text)
                {
                    outsideText.Append(child.InnerText);
                }
                else if (child.NodeType == HtmlNodeType.Element)
                {
                    if (BlockTags.Contains(child.Name))
                    {
                        outsideText.Append(' ');
                    }
                    Walk(child);
                }
            }
        }

        Walk(document.DocumentNode);
        FlushOutsideText();
        return items;
    }

    /// <summary>
    /// <paramref name="node"/>'s text, with a separator inserted at each child's block or
    /// line-break boundary so adjacent block content can't run together; inline elements stay
    /// joined to the text around them.
    /// </summary>
    private static string ExtractText(HtmlNode node)
    {
        StringBuilder builder = new();
        AppendText(node, builder);
        return builder.ToString();
    }

    private static void AppendText(HtmlNode node, StringBuilder builder)
    {
        foreach (HtmlNode child in node.ChildNodes)
        {
            if (child.NodeType == HtmlNodeType.Text)
            {
                builder.Append(child.InnerText);
            }
            else if (child.NodeType == HtmlNodeType.Element)
            {
                bool isBlock = BlockTags.Contains(child.Name);
                if (isBlock)
                {
                    builder.Append(' ');
                }
                AppendText(child, builder);
                if (isBlock)
                {
                    builder.Append(' ');
                }
            }
        }
    }

    private static string? Clean(string text)
    {
        string cleaned = Whitespace().Replace(WebUtility.HtmlDecode(text), " ").Trim();
        return cleaned.Length > 0 ? cleaned : null;
    }

    [GeneratedRegex(@"\s+", RegexOptions.None, matchTimeoutMilliseconds: 1000)]
    private static partial Regex Whitespace();
}
