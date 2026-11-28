using F1App.Domain;

namespace F1App.Telemetry.Tests;

public sealed class TeamLineageTests
{
    [Fact]
    public void For_ResolvesAnyNameInALineageToTheSameTeam()
    {
        // Jolpica keeps one id per name; every one of them has to open the same record.
        var mercedes = TeamLineages.For("tyrrell");

        Assert.NotNull(mercedes);
        Assert.Equal("mercedes", mercedes.CanonicalId);
        Assert.Same(mercedes, TeamLineages.For("brawn"));
        Assert.Same(mercedes, TeamLineages.For("mercedes"));
    }

    [Fact]
    public void For_ReturnsNullForANameThatNeverChanged()
    {
        Assert.Null(TeamLineages.For("williams"));
        Assert.Null(TeamLineages.For("ferrari"));
    }

    [Fact]
    public void ForCanonical_GivesASingleNameLineageForAnUnchangedTeam()
    {
        var williams = TeamLineages.ForCanonical("williams", "Williams");

        Assert.Equal("williams", williams.CanonicalId);
        Assert.Equal("Williams", Assert.Single(williams.Members).Name);
    }

    [Fact]
    public void EveryNameBelongsToAtMostOneLineage_OrARecordWouldBeCountedTwice()
    {
        var seen = new Dictionary<string, string>(StringComparer.Ordinal);

        foreach (var lineage in TeamLineages.All)
        {
            foreach (var member in lineage.Members)
            {
                Assert.False(
                    seen.TryGetValue(member.Id, out var other),
                    $"{member.Id} is claimed by {other} and {lineage.CanonicalId}");

                seen[member.Id] = lineage.CanonicalId;
            }
        }
    }

    [Fact]
    public void EveryLineageEndsWithItsOwnCanonicalName()
    {
        // The page opens with the current name; if that name is missing from the chain, its wins are not counted.
        foreach (var lineage in TeamLineages.All)
        {
            Assert.Contains(lineage.Members, member => member.Id == lineage.CanonicalId);
        }
    }

    [Fact]
    public void TheTwoMeasuredQuirksAreDocumentedInTheTable()
    {
        // Jolpica lists the 2006 team twice; only one may be in the chain or that season counts twice.
        var astonMartin = TeamLineages.For("aston_martin")!;
        var jordan = TeamLineages.For("jordan")!;

        Assert.Same(astonMartin, jordan);
        Assert.DoesNotContain(astonMartin.Members, member => member.Id == "spyker_mf1");
        Assert.Contains(astonMartin.Members, member => member.Id == "mf1");
    }
}
