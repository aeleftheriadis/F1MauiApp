using System.Collections.Immutable;

namespace F1App.Domain;

/// <summary>One constructor identity and every name it has raced under.</summary>
/// <param name="CanonicalId">Jolpica's id for the current name; the key a page opens with.</param>
/// <param name="DisplayName">Name to show, as published today.</param>
/// <param name="Established">First season of the unbroken lineage, which is a Jordan or a Benetton or a Sauber rather
/// than the current name.</param>
/// <param name="Members">Every name in the lineage, oldest first, including the canonical one.</param>
/// <param name="Source">Where the renames are documented. Facts only: no text is copied from it.</param>
public sealed record TeamLineageEntry(
    string CanonicalId,
    string DisplayName,
    int Established,
    ImmutableArray<TeamName> Members,
    string Source);

/// <summary>One name a team has raced under.</summary>
/// <param name="Id">Jolpica's constructor id for that name.</param>
/// <param name="Name">The name as published, which is what the champions list also carries.</param>
public sealed record TeamName(string Id, string Name);

/// <summary>
/// Constructor lineages, because Jolpica has none.
/// </summary>
/// <remarks>
/// <para>
/// The API keeps a separate id per name, so summing titles or wins by name splits one team across several: Tyrrell,
/// BAR, Honda, Brawn and Mercedes are the same entry, as are Jordan through Aston Martin, and Minardi through RB. This
/// table is the missing join, and it is **data to maintain**, not code — renames are rare but they do happen, and a
/// wrong chain would silently attribute another team's record.
/// </para>
/// <para>
/// A chain is a set, not a path: Renault appears twice in its own lineage (2002–2011, then 2016–2020) with the same id,
/// which is why members are listed once and ordered by their first season, and why the check tests **coverage** — the
/// union of member seasons must be one unbroken stretch — rather than a tidy sequence.
/// </para>
/// <para>
/// Two measured quirks are deliberate. Ids span eras: <c>honda</c> covers 1964–68 and 2006–08, <c>mercedes</c> 1954–55
/// and 2010–, so a sum over a lineage counts the marque, which is Formula 1's own convention. And Jolpica lists the
/// 2006 team twice (<c>mf1</c> and <c>spyker_mf1</c>, both that one season); only <c>mf1</c> is used, or 2006 would be
/// counted twice. Every id was checked against the provider's season ranges by <c>tools/lineage-check.cs</c>.
/// </para>
/// <para>
/// Three ids reach back past the lineage into an unrelated effort of the same marque: <c>aston_martin</c> raced in 1959,
/// <c>alfa</c> in 1950–51 and <c>renault</c> in 1977–85, none of them the organisation that became today's team. So
/// <c>Established</c> is the start of the unbroken chain, and a lineage total follows the marque ids the provider gives
/// us — the screen lists the names, so the figure can be checked against them.
/// </para>
/// </remarks>
public static class TeamLineages
{
    private const string TyrrellSource = "https://en.wikipedia.org/wiki/Mercedes-Benz_in_Formula_One";
    private const string JordanSource = "https://en.wikipedia.org/wiki/Aston_Martin_in_Formula_One";
    private const string MinardiSource = "https://en.wikipedia.org/wiki/Racing_Bulls";
    private const string StewartSource = "https://en.wikipedia.org/wiki/Red_Bull_Racing";
    private const string RenaultSource = "https://en.wikipedia.org/wiki/Alpine_F1_Team";
    private const string SauberSource = "https://en.wikipedia.org/wiki/Sauber_Motorsport";
    private const string ManorSource = "https://en.wikipedia.org/wiki/Marussia_F1";
    private const string CaterhamSource = "https://en.wikipedia.org/wiki/Caterham_F1";

    private static readonly ImmutableArray<TeamLineageEntry> Table =
    [
        new("mercedes", "Mercedes", 1970,
            [new("tyrrell", "Tyrrell"), new("bar", "BAR"), new("honda", "Honda"), new("brawn", "Brawn"), new("mercedes", "Mercedes")],
            TyrrellSource),
        new("aston_martin", "Aston Martin", 1991,
            [new("jordan", "Jordan"), new("mf1", "MF1"), new("spyker", "Spyker"), new("force_india", "Force India"),
             new("racing_point", "Racing Point"), new("aston_martin", "Aston Martin")], JordanSource),
        new("rb", "RB F1 Team", 1985,
            [new("minardi", "Minardi"), new("toro_rosso", "Toro Rosso"), new("alphatauri", "AlphaTauri"), new("rb", "RB F1 Team")],
            MinardiSource),
        new("red_bull", "Red Bull", 1997,
            [new("stewart", "Stewart"), new("jaguar", "Jaguar"), new("red_bull", "Red Bull")], StewartSource),
        new("alpine", "Alpine F1 Team", 1986,
            [new("benetton", "Benetton"), new("renault", "Renault"), new("lotus_f1", "Lotus F1"),
             new("alpine", "Alpine F1 Team")], RenaultSource),
        new("alfa", "Alfa Romeo", 1993,
            [new("sauber", "Sauber"), new("bmw_sauber", "BMW Sauber"), new("alfa", "Alfa Romeo")], SauberSource),
        new("manor", "Manor Marussia", 2010,
            [new("virgin", "Virgin"), new("marussia", "Marussia"), new("manor", "Manor Marussia")], ManorSource),
        new("caterham", "Caterham", 2010,
            [new("lotus_racing", "Lotus"), new("caterham", "Caterham")], CaterhamSource),
    ];

    private static readonly Dictionary<string, TeamLineageEntry> ByMember = Build();

    /// <summary>Every lineage, by canonical id.</summary>
    public static ImmutableArray<TeamLineageEntry> All => Table;

    /// <summary>The lineage containing <paramref name="constructorId"/>, or null for a name that never changed.</summary>
    public static TeamLineageEntry? For(string constructorId) =>
        ByMember.TryGetValue(constructorId, out var entry) ? entry : null;

    /// <summary>The lineage for a name, or a lineage of one when the name never changed.</summary>
    public static TeamLineageEntry ForCanonical(string constructorId, string displayName) =>
        For(constructorId) ?? new TeamLineageEntry(constructorId, displayName, 0, [new(constructorId, displayName)], string.Empty);

    private static Dictionary<string, TeamLineageEntry> Build()
    {
        var map = new Dictionary<string, TeamLineageEntry>(StringComparer.Ordinal);

        foreach (var entry in Table)
        {
            foreach (var member in entry.Members)
            {
                // Two lineages claiming one id would attribute a record twice; the table is validated by a test.
                map[member.Id] = entry;
            }
        }

        return map;
    }
}

/// <summary>A team's record, aggregated over every name in its lineage.</summary>
/// <param name="Lineage">The names involved, which the screen shows so a total can be checked.</param>
/// <param name="Name">Current name, as published.</param>
/// <param name="Nationality">Current nationality, as published.</param>
/// <param name="Wins">Grands prix won under any of the lineage's names.</param>
/// <param name="TitleSeasons">Seasons ending with this team as champion constructors; filled by the caller.</param>
public sealed record TeamCareer(
    TeamLineageEntry Lineage,
    string Name,
    string Nationality,
    int Wins,
    ImmutableArray<int> TitleSeasons = default);
