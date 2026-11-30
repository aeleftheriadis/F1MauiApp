using System.Net;
using F1App.Telemetry.Regulations;

namespace F1App.Telemetry.Tests;

/// <summary>
/// The FIA regulations reader, against a shipped excerpt of the library page and against a page that changed shape.
/// </summary>
/// <remarks>
/// The fixture keeps the page's real markup, including the parts that must not parse: the navigation list, a row
/// without a date, and a row whose anchor is not a PDF. A parser that accepts all of those would render rows the FIA
/// never published.
/// </remarks>
public sealed class FiaRegulationsReaderTests
{
    private static readonly string Fixture = File.ReadAllText(
        Path.Combine(AppContext.BaseDirectory, "Fixtures", "fia-regulations.html"));

    private static FiaRegulationsClient Client(StubHttpHandler handler) => new(
        new HttpClient(handler),
        new RequestGate(TimeSpan.FromMilliseconds(1), TimeProvider.System),
        TimeProvider.System);

    [Fact]
    public void Read_ParsesTheLibraryPageIntoTitleSectionIssueDateAndLink()
    {
        var rows = FiaRegulationsReader.Read(Fixture);

        // Ten document-like list items, one of them a repeat of a PDF already listed and one a non-PDF link.
        Assert.Equal(8, rows.Length);
        Assert.Equal(rows.Length, rows.Select(static row => row.Link).Distinct().Count());

        // The latest-issue view groups by season only, so the section and the issue come out of the title.
        var newest = rows[0];
        Assert.Equal(2027, newest.Season);
        Assert.Equal("Section B", newest.Section);
        Assert.Equal("01", newest.Issue);
        Assert.Equal("FIA 2027 F1 Regulations - Section B [Sporting] - Iss 01 - 2026-10-19", newest.Title);
        Assert.Equal(new DateOnly(2026, 10, 19), newest.Published);
        Assert.Equal(
            "https://www.fia.com/system/files/documents/fia_2027_f1_regulations_-_section_b_sporting_-_iss_01_-_2026-10-19.pdf",
            newest.Link.ToString());

        // The published title carries a double space; the row does not.
        Assert.Equal("FIA 2027 F1 Regulations - Section C [Technical] - Iss 04 - 2026-10-19", rows[1].Title);

        // The archived view groups by year, then by section, and that section is the one stored.
        Assert.Equal(2027, rows[3].Season);
        Assert.Equal("Section C", rows[3].Section);
        Assert.Equal("03", rows[3].Issue);
        Assert.Equal(new DateOnly(2026, 10, 1), rows[3].Published);

        // An older document: the title has no issue number, and the header supplies the section.
        var oldest = rows[^2];
        Assert.Equal(2018, oldest.Season);
        Assert.Equal("Sporting", oldest.Section);
        Assert.Equal(string.Empty, oldest.Issue);
        Assert.Equal(new DateOnly(2018, 6, 7), oldest.Published);

        // A row published without a date is kept, marked undated rather than dropped, and its entity is decoded.
        Assert.Null(rows[^1].Published);
        Assert.Equal("Formula One - Sporting Regulations & Notes - 2018", rows[^1].Title);
    }

    [Fact]
    public async Task GetAsync_ReportsAChangedPageInsteadOfAnEmptyList()
    {
        var handler = new StubHttpHandler().Enqueue(
            HttpStatusCode.OK,
            """<html><body><div class="regulations"><ul><li><a href="https://www.fia.com/a.pdf">FIA 2026 F1 Regulations</a></li></ul></div></body></html>""");

        var failure = UnionAssert.Failure(await Client(handler).GetAsync(refresh: true, CancellationToken.None));

        Assert.Empty(FiaRegulationsReader.Read("""<html><body><div class="regulations">nothing</div></body></html>"""));
        Assert.Equal(204, failure.StatusCode);
        Assert.Contains("changed shape", failure.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetAsync_ReadsTheLibraryOnceAndReusesItForADay()
    {
        var handler = new StubHttpHandler().Enqueue(HttpStatusCode.OK, Fixture);
        var client = Client(handler);

        var first = UnionAssert.Success(await client.GetAsync(refresh: false, CancellationToken.None));
        var second = UnionAssert.Success(await client.GetAsync(refresh: false, CancellationToken.None));

        Assert.Equal(FiaRegulationsClient.LibraryUrl, Assert.Single(handler.Requests).ToString());
        Assert.Equal(8, first.Length);
        Assert.Equal(first[0].Link, second[0].Link);
        Assert.Single(handler.Requests);
    }

    [Fact]
    public async Task GetAsync_MapsARejectedPageToHttpFailure()
    {
        var handler = new StubHttpHandler().Enqueue(HttpStatusCode.ServiceUnavailable, "down");

        var failure = UnionAssert.Failure(await Client(handler).GetAsync(refresh: true, CancellationToken.None));

        Assert.Equal(503, failure.StatusCode);
    }

    [Fact]
    public async Task GetAsync_MapsAThrottleToRateLimited()
    {
        var handler = new StubHttpHandler().Enqueue(HttpStatusCode.TooManyRequests, string.Empty, TimeSpan.FromSeconds(30));

        var limited = UnionAssert.Limited(await Client(handler).GetAsync(refresh: true, CancellationToken.None));

        Assert.Equal(30, limited.RetryAfterSeconds);
    }
}
