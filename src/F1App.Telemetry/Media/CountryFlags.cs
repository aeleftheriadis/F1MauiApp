using System.Collections.Frozen;

namespace F1App.Telemetry.Media;

/// <summary>
/// Country flags from Formula 1's own media host, keyed by the country text the feeds publish.
/// </summary>
/// <remarks>
/// <para>
/// The URLs are deterministic — <c>Flags 16x9/{slug}-flag.png</c> — so this is a table of verified slugs rather than a
/// request per race: all 34 countries the archive can show were probed on 2026-11-28, and **31 answer 200**. The three
/// that do not are Korea, Argentina and Morocco, which are absent from the CDN; they get no flag rather than a
/// placeholder, and nothing here guesses a slug that was not measured.
/// </para>
/// <para>
/// Three of the 31 needed a different slug from their text, because Jolpica abbreviates: <c>UK</c> is
/// <c>great-britain</c>, <c>USA</c> is <c>united-states</c>, <c>UAE</c> is <c>united-arab-emirates</c>. Both feeds'
/// spellings are accepted, so the same helper serves the archive and OpenF1.
/// </para>
/// <para>
/// These are Formula 1's artwork, hotlinked and never stored — the same rule the app already applies to portraits and
/// track icons, which is why the screens carry a credit line.
/// </para>
/// </remarks>
public static class CountryFlags
{
    private const string Pattern =
        "https://media.formula1.com/content/dam/fom-website/2018-redesign-assets/Flags%2016x9/{0}-flag.png";

    private static readonly System.Text.CompositeFormat UriTemplate =
        System.Text.CompositeFormat.Parse(Pattern);

    /// <summary>Every country the archive can show that the media host actually serves, keyed as the feeds spell it.</summary>
    private static readonly FrozenDictionary<string, string> Slugs =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Abu Dhabi"] = "united-arab-emirates",
            ["Australia"] = "australia",
            ["Austria"] = "austria",
            ["Azerbaijan"] = "azerbaijan",
            ["Bahrain"] = "bahrain",
            ["Belgium"] = "belgium",
            ["Brazil"] = "brazil",
            ["Canada"] = "canada",
            ["China"] = "china",
            ["France"] = "france",
            ["Germany"] = "germany",
            ["Great Britain"] = "great-britain",
            ["Hungary"] = "hungary",
            ["India"] = "india",
            ["Italy"] = "italy",
            ["Japan"] = "japan",
            ["Malaysia"] = "malaysia",
            ["Mexico"] = "mexico",
            ["Monaco"] = "monaco",
            ["Netherlands"] = "netherlands",
            ["Portugal"] = "portugal",
            ["Qatar"] = "qatar",
            ["Russia"] = "russia",
            ["Saudi Arabia"] = "saudi-arabia",
            ["Singapore"] = "singapore",
            ["South Africa"] = "south-africa",
            ["Spain"] = "spain",
            ["Sweden"] = "sweden",
            ["Switzerland"] = "switzerland",
            ["Turkey"] = "turkey",
            ["UAE"] = "united-arab-emirates",
            ["UK"] = "great-britain",
            ["United Arab Emirates"] = "united-arab-emirates",
            ["United Kingdom"] = "great-britain",
            ["United States"] = "united-states",
            ["USA"] = "united-states",
        }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

    /// <summary>The flag image for a country, or <see langword="null"/> when the media host does not serve one.</summary>
    /// <param name="country">Country as the race calendar or the session feed spells it.</param>
    public static Uri? For(string? country) =>
        string.IsNullOrWhiteSpace(country) || !Slugs.TryGetValue(country.Trim(), out var slug)
            ? null
            : new Uri(string.Format(System.Globalization.CultureInfo.InvariantCulture, UriTemplate, slug));

    /// <summary>True when a flag is published for <paramref name="country"/>; used by tests and the audit.</summary>
    public static bool Has(string? country) =>
        !string.IsNullOrWhiteSpace(country) && Slugs.ContainsKey(country.Trim());
}
