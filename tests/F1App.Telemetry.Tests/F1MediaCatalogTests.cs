using F1App.Telemetry.Media;

namespace F1App.Telemetry.Tests;

/// <summary>
/// Pins the media catalogue to the URLs that were verified by request on 2026-11-22.
/// </summary>
/// <remarks>
/// The catalogue exists because F1's ids cannot be derived (georus01, lewham01, chalec01 follow no rule),
/// so every URL it hands out must be one somebody asked the CDN for. A test that pins the exact string is
/// what stops a "tidy-up" from inventing a prettier path.
/// </remarks>
public sealed class F1MediaCatalogTests
{
    [Fact]
    public void DriverCutout_ReturnsTheVerifiedUrlForAKnownDriver()
    {
        var url = F1MediaCatalog.DriverCutout("ANT");

        Assert.Equal(
            "https://media.formula1.com/image/upload/c_lfill,w_720/q_auto/v1740000001" +
            "/common/f1/2026/mercedes/andant01/2026mercedesandant01right.webp",
            url?.ToString());
    }

    [Fact]
    public void DriverCutout_ReturnsNullForAnUnknownDriver()
    {
        Assert.Null(F1MediaCatalog.DriverCutout("ZZZ"));
        Assert.Null(F1MediaCatalog.DriverCutout(null));
        Assert.Null(F1MediaCatalog.DriverCutout(string.Empty));
    }

    [Fact]
    public void TeamCar_And_TeamLogo_ExistForEveryKnownTeam()
    {
        string[] teams =
        [
            "Mercedes", "Red Bull Racing", "Ferrari", "McLaren", "Racing Bulls", "Alpine",
            "Haas F1 Team", "Audi", "Williams", "Aston Martin", "Cadillac",
        ];

        foreach (var team in teams)
        {
            Assert.NotNull(F1MediaCatalog.TeamCar(team));
            Assert.NotNull(F1MediaCatalog.TeamLogo(team));
        }
    }

    [Fact]
    public void TeamCar_UnknownTeam_ReturnsNull()
    {
        Assert.Null(F1MediaCatalog.TeamCar("Team Rocket"));
        Assert.Null(F1MediaCatalog.TeamCar(null));
    }

    [Fact]
    public void CircuitCard_KnownSlug_ReturnsTheCard()
    {
        var url = F1MediaCatalog.CircuitCard("qatar");

        Assert.NotNull(url);
        Assert.EndsWith("/fom-website/static-assets/2026/races/card/qatar.webp", url.ToString());
    }

    [Fact]
    public void CircuitCardForMeeting_UsesTheVerifiedSlug()
    {
        Assert.EndsWith("/card/las-vegas.webp", F1MediaCatalog.CircuitCardForMeeting("Las Vegas Grand Prix")?.ToString());

        // Corrected 2026-11-30. This asserted that Abu Dhabi had no card, on the strength of a comment that said the
        // 2026 card "returns 404 at the slug pattern the other 22 races use". Measured twice today with curl:
        // /card/abu-dhabi.webp answers 200, 57 424 bytes, and /card/barcelona-catalunya.webp answers 200, 90 874 bytes.
        // The stale entry was not cosmetic: the next race is Abu Dhabi, so the Season hub drew no hero at all and a
        // reader reported "no race image" while every URL the app could build was healthy.
        Assert.EndsWith("/card/abu-dhabi.webp", F1MediaCatalog.CircuitCardForMeeting("Abu Dhabi Grand Prix")?.ToString());
        Assert.EndsWith("/card/barcelona-catalunya.webp", F1MediaCatalog.CircuitCardForMeeting("Barcelona Grand Prix")?.ToString());
        Assert.Null(F1MediaCatalog.CircuitCardForMeeting(null));
    }

    [Fact]
    public void CircuitCardForMeeting_AcceptsBothPublishersNamesForTheSameRace()
    {
        // Jolpica says "Brazilian Grand Prix", OpenF1 says "São Paulo Grand Prix". Both are real names of the
        // same round, so both must resolve - and both must land on the same, verified card.
        var jolpica = F1MediaCatalog.CircuitCardForMeeting("Brazilian Grand Prix");
        var openF1 = F1MediaCatalog.CircuitCardForMeeting("São Paulo Grand Prix");

        Assert.NotNull(jolpica);
        Assert.Equal(jolpica, openF1);
        Assert.EndsWith("/card/brazil.webp", jolpica!.ToString());
    }

    [Fact]
    public void CircuitCard_UnknownSlug_ReturnsNull()
    {
        Assert.Null(F1MediaCatalog.CircuitCard("never-heard-of-it"));
    }
}
