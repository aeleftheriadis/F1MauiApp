using System.Collections.Immutable;
using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;

namespace F1App.Telemetry.Regulations;

/// <summary>One document in the FIA regulations library: the title it publishes, and where to read it.</summary>
/// <param name="Season">Season the library files it under, or 0 when the page does not say.</param>
/// <param name="Section">Section the library files it under ("Section C", "Sporting"), or empty when unknown.</param>
/// <param name="Issue">Issue number as the title prints it ("01"), or empty when the title has none.</param>
/// <param name="Title">The document's title, as published.</param>
/// <param name="Published">Publication date, or null when the row carries none.</param>
/// <param name="Link">The PDF at fia.com. The app opens it in the browser and never copies it.</param>
public sealed record FiaRegulation(
    int Season,
    string Section,
    string Issue,
    string Title,
    DateOnly? Published,
    Uri Link);

/// <summary>Reads the FIA regulations library page into rows of titles, sections, issues, dates and PDF links.</summary>
/// <remarks>
/// <para>
/// This scrapes one page that the FIA can restyle without telling anyone, so it fails softly: a page whose markup no
/// longer matches yields no rows, and <see cref="FiaRegulationsClient"/> turns that into "the regulations page changed
/// shape" rather than an exception or a silently empty list.
/// </para>
/// <para>
/// The tolerated shape is the one measured on 2026-11-29 (<c>docs/research/2026-11-29-dossier-fields.md</c> §2): a
/// server-rendered page whose documents are <c>&lt;li&gt;</c> rows holding one anchor to a PDF, a
/// <c>div class="title"</c> and, usually, a <c>span class="date-display-single"</c>; grouped by
/// <c>div class="view-grouping-header"</c> whose text is either a season ("2027", "2027 Regulations") or a section
/// ("Section C", "Sporting"). Attribute order, quote style and extra classes are tolerated, entities are decoded and a
/// row without a date is kept rather than dropped. Anything else - a different element, a non-PDF anchor, a title in
/// another class - contributes no row, so a restyle reports itself instead of half-rendering.
/// </para>
/// </remarks>
public static partial class FiaRegulationsReader
{
    /// <summary>Every regulation document the page lists, in page order, one row per PDF.</summary>
    /// <param name="html">The library page's markup.</param>
    public static ImmutableArray<FiaRegulation> Read(string html)
    {
        ArgumentNullException.ThrowIfNull(html);

        var rows = ImmutableArray.CreateBuilder<FiaRegulation>();
        var season = 0;
        var section = string.Empty;

        foreach (Match block in Block().Matches(html))
        {
            if (block.Groups["header"].Success)
            {
                var header = Text(block.Groups["header"].Value);
                var filed = Year(header);

                if (filed != 0)
                {
                    season = filed;
                    section = string.Empty;
                }
                else if (header.Length > 0)
                {
                    section = header;
                }

                continue;
            }

            if (Row(block.Groups["item"].Value, season, section) is { } row)
            {
                rows.Add(row);
            }
        }

        // The page shows the current season twice - the latest issue per section, then the full history - so the
        // same PDF can be listed in both views.
        return rows.DistinctBy(static row => row.Link).ToImmutableArray();
    }

    private static FiaRegulation? Row(string item, int season, string section)
    {
        var anchor = Anchor().Match(item);
        var titleMatch = Title().Match(item);

        if (!anchor.Success
            || !titleMatch.Success
            || !anchor.Groups["url"].Value.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)
            || !Uri.TryCreate(anchor.Groups["url"].Value, UriKind.Absolute, out var link)
            || link.Scheme is not ("http" or "https"))
        {
            return null;
        }

        var title = Text(titleMatch.Groups["title"].Value);

        if (title.Length == 0)
        {
            return null;
        }

        return new FiaRegulation(
            season != 0 ? season : Year(title),
            section.Length > 0 ? section : TitleSection(title),
            TitleIssue(title),
            title,
            Published(item),
            link);
    }

    private static DateOnly? Published(string item)
    {
        var match = PublishedDate().Match(item);

        return match.Success
               && DateOnly.TryParseExact(
                   Text(match.Groups["date"].Value),
                   ["dd.MM.yy", "dd.MM.yyyy"],
                   CultureInfo.InvariantCulture,
                   DateTimeStyles.None,
                   out var published)
            ? published
            : null;
    }

    // The section is in the grouping header when the page has one; the latest-issue view groups by season only, and
    // those titles carry "[Sporting]" next to "Section B".
    private static string TitleSection(string title) =>
        TitleSectionLetter().Match(title) is { Success: true } match ? match.Value : string.Empty;

    private static string TitleIssue(string title) =>
        TitleIssueNumber().Match(title) is { Success: true } match ? match.Groups["issue"].Value : string.Empty;

    private static int Year(string text) =>
        FourDigitYear().Match(text) is { Success: true } match
        && int.TryParse(match.Value, CultureInfo.InvariantCulture, out var year)
            ? year
            : 0;

    // Markup to plain text: decode entities first (an escaped ampersand in a title), then drop tags and collapse
    // whitespace so a double space in a published title does not reach the screen.
    private static string Text(string value) =>
        Whitespace().Replace(HtmlTag().Replace(WebUtility.HtmlDecode(value), " "), " ").Trim();

    [GeneratedRegex(
        """<div[^>]*\bclass\s*=\s*["'][^"']*\bview-grouping-header\b[^"']*["'][^>]*>(?<header>.*?)</div>|<li\b[^>]*>(?<item>.*?)</li>""",
        RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex Block();

    [GeneratedRegex("""<a\b[^>]*\bhref\s*=\s*["'](?<url>[^"']+)["']""", RegexOptions.IgnoreCase)]
    private static partial Regex Anchor();

    [GeneratedRegex(
        """<div[^>]*\bclass\s*=\s*["'][^"']*\btitle\b[^"']*["'][^>]*>(?<title>.*?)</div>""",
        RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex Title();

    [GeneratedRegex(
        """<span[^>]*\bclass\s*=\s*["'][^"']*\bdate-display-single\b[^"']*["'][^>]*>(?<date>[^<]*)<""",
        RegexOptions.IgnoreCase)]
    private static partial Regex PublishedDate();

    [GeneratedRegex(@"\bSection\s+[A-Z]\b", RegexOptions.IgnoreCase)]
    private static partial Regex TitleSectionLetter();

    [GeneratedRegex(@"\biss(?:ue)?\.?\s*(?<issue>\d{1,2})\b", RegexOptions.IgnoreCase)]
    private static partial Regex TitleIssueNumber();

    [GeneratedRegex(@"\b20\d{2}\b")]
    private static partial Regex FourDigitYear();

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex HtmlTag();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
