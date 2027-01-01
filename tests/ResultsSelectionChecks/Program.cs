using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Web;
using F1App.Domain;
using F1App.Features.Compare;
using F1App.Features.Facts;
using F1App.Features.PitWall;
using F1App.Features.Races;
using F1App.Features.Results;
using F1App.Features.Season;
using F1App.Features.TimingTower;
using F1App.Features.TrackMap;
using F1App.Services;
using F1App.Telemetry;
using F1App.Telemetry.Circuits;
using F1App.Telemetry.Facts;
using F1App.Telemetry.Media;
using F1App.Telemetry.Providers;
using F1App.Telemetry.Replay;
using F1App.Telemetry.Timing;
using F1App.Telemetry.Weekend;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Maui.Graphics;

SQLitePCL.Batteries_V2.Init();

var checks = new Func<Task>[]
{
    ResultsSelectionLoadDoesNotShowPreviousClassification,
    ResultsReplacementIgnoresLateCompletion,
    ResultsCancellationIgnoresLateCompletion,
    ResultsReloadKeepsSameClassificationAndReportsRefusal,
    FactsCachedRefreshKeepsFullRealizedRowsAndSource,
    ReplayReplacementOnlyShowsLoadingForTheCurrentGeneration,
    TimingTreatsScheduleResolutionAsLoading,
    EndedContextualReplayRetainsFinalFrameUntilReplaced,
    PitWallIdleDoesNotReportLoading,
    PitWallLateClassificationFailureKeepsTheReplacementLoading,
    TrackStopsLoadingWhenNeitherDriverHasAnOutline,
    ResultsFixedContextLoadsOnlyTheChosenClassification,
    ResultsKeylessContextDoesNotRequestClassificationOrReplay,
    ResultsRestrictedRaceFallsBackToJolpicaClassification,
    ResultsRestrictedPracticeDoesNotFallback,
    SeasonFutureRaceDetailsShowReasonAndDoNotOpen,
    CircuitMapViewModelSeasonChecks.TrackObsoleteCatalogueSuccessKeepsActiveAtlasSelection,
    CircuitMapViewModelSeasonChecks.TrackObsoleteCatalogueRefusalKeepsActiveAtlasLoading,
    CircuitMapViewModelSeasonChecks.TrackObsoleteCalendarAgreementKeepsActiveAtlasHeadline,
    CircuitMapViewModelSeasonChecks.TrackObsoleteNextSeasonReturnsNoDefault,
    CircuitMapViewModelSeasonChecks.TrackNewSeasonLoadSupersedesPendingSeasonBeforeSelection,
    CircuitMapViewModelSeasonChecks.TrackCurrentCatalogueRefusalSettles,
    CircuitMapViewModelSeasonChecks.TrackCatalogueRefusalKeepsTheLoadedCircuitAndNamesIt,
    CircuitMapViewModelSeasonChecks.TrackObsoleteOutlineFailureKeepsActiveSelectionLoading,
    ArchiveViewModelChecks.ArchiveDoesNotClaimNoMatchesBeforeFirstRead,
    ArchiveViewModelChecks.ArchiveLoadRejectsReentryFromStartupStatus,
    ArchiveViewModelChecks.ArchiveInitialReadDefersEmptyStateUntilFiltersHaveData,
    ArchiveViewModelChecks.ArchiveEmptyVaultOffersDownloadAfterReading,
    ArchiveViewModelChecks.ArchiveFailedInitialReadCanRecoverOnRetry,
    ArchiveViewModelChecks.ArchiveNormalisedToggleUsesCachedReadAndPreservesOfficialRecords,
    ArchiveViewModelChecks.ArchiveDownloadKeepsSeedRowsAndReportsProgressAndRefusal,
    PositionChartChecks.Pre2023ExplainsCoverageWithoutRequests,
    PositionChartChecks.RestrictedPositionsExplainLiveSession,
    PositionChartChecks.ThrottledPositionsShowRetryDelay,
    PositionChartChecks.EmptyPositionsExplainMissingSamples,
    PositionChartChecks.FailedPositionsReportProviderReason,
    PositionChartChecks.SwitchingRaceCancelsPositionsAndIgnoresLateResponse,
    CircuitVenueChecks.VenueExposesMapOnlyWithPublishedCoordinates,
    CircuitVenueChecks.MapViewModelReportsLoadingReadyFailureAndMissingStates,
    TeamCareerChecks.TeamWithoutEstablishedYearDoesNotDisplayZero,
    TeamCareerChecks.TeamWithEstablishedYearKeepsTheCuratedYear,
    ResultsPhoneDetailKeepsSectorTyrePitColumns,
};
var failures = 0;
foreach (var check in checks)
{
    try
    {
        await check().WaitAsync(TimeSpan.FromSeconds(10));
        Console.WriteLine($"PASS {check.Method.Name}");
    }
    catch (Exception exception)
    {
        Console.Error.WriteLine($"FAIL {check.Method.Name}: {exception}");
        failures++;
    }
}

return failures;

static Task ResultsPhoneDetailKeepsSectorTyrePitColumns()
{
    var row = new TimingDisplayRow(
        "10", "BEA", "1:28.953", "17.844", "36.361", "32.573",
        Colors.Red, Colors.Green, Colors.Blue, "+83.174", "SOFT 24", "2",
        Colors.Orange, "10 BEA", "1 pt · places +4");
    Check(row.PhoneDetail.Contains("S1 17.844", StringComparison.Ordinal)
        && row.PhoneDetail.Contains("S2 36.361", StringComparison.Ordinal)
        && row.PhoneDetail.Contains("S3 32.573", StringComparison.Ordinal)
        && row.PhoneDetail.Contains("SOFT 24", StringComparison.Ordinal)
        && row.PhoneDetail.Contains("PIT 2", StringComparison.Ordinal),
        $"Phone detail dropped hidden columns: '{row.PhoneDetail}'");
    return Task.CompletedTask;
}

static async Task ResultsSelectionLoadDoesNotShowPreviousClassification()
{
    await using var fixture = new Fixture();
    await fixture.LoadAAsync();
    var barrier = fixture.Transport.HoldLaps(2);
    var pending = fixture.ViewModel.SelectSessionAsync(1, default);
    await barrier.Entered.Task;
    Check(fixture.ViewModel.Rows.Count == 0 && fixture.ViewModel.IsBusy, "A was shown while B loaded");
    barrier.Response.SetResult(HttpStatusCode.OK);
    await pending;
    Check(fixture.ViewModel.Rows.Single().Code == "BBB", "B did not replace A");
}

static async Task ResultsReplacementIgnoresLateCompletion()
{
    await using var fixture = new Fixture();
    await fixture.LoadAAsync();
    var b = fixture.Transport.HoldLaps(2);
    var pendingB = fixture.ViewModel.SelectSessionAsync(1, default);
    await b.Entered.Task;
    var c = fixture.Transport.HoldLaps(3);
    var pendingC = fixture.ViewModel.SelectSessionAsync(2, default);
    await c.Entered.Task;
    var cStatus = fixture.ViewModel.Status;
    b.Response.SetResult(HttpStatusCode.Forbidden);
    await pendingB;
    Check(fixture.ViewModel.IsBusy && fixture.ViewModel.Status == cStatus && fixture.ViewModel.Rows.Count == 0,
        "late B replaced C's loading state");
    c.Response.SetResult(HttpStatusCode.OK);
    await pendingC;
    Check(!fixture.ViewModel.IsBusy && fixture.ViewModel.Rows.Single().Code == "CCC", "C did not settle");
}

static async Task ResultsCancellationIgnoresLateCompletion()
{
    await using var fixture = new Fixture();
    await fixture.LoadAAsync();
    using var cancellation = new CancellationTokenSource();
    var b = fixture.Transport.HoldLaps(2);
    var pending = fixture.ViewModel.SelectSessionAsync(1, cancellation.Token);
    await b.Entered.Task;
    cancellation.Cancel();
    b.Response.SetResult(HttpStatusCode.Forbidden);
    await pending;
    Check(!fixture.ViewModel.IsBusy && fixture.ViewModel.Rows.Count == 0
        && fixture.ViewModel.Status.Contains("cancel", StringComparison.OrdinalIgnoreCase),
        $"late B published '{fixture.ViewModel.Status}' after cancellation");

    using var back = new CancellationTokenSource();
    var held = fixture.Transport.HoldLaps(2);
    var abandoned = fixture.ViewModel.SelectSessionAsync(1, back.Token);
    await held.Entered.Task;
    back.Cancel();
    await abandoned.WaitAsync(TimeSpan.FromSeconds(2));
    Check(!fixture.ViewModel.IsBusy, "cancelled B stayed busy waiting for transport");
    await fixture.ViewModel.SelectSessionAsync(2, default);
    var current = fixture.ViewModel.Status;
    held.Response.SetResult(HttpStatusCode.Forbidden);
    Check(!fixture.ViewModel.IsBusy && fixture.ViewModel.Status == current && fixture.ViewModel.Rows.Single().Code == "CCC",
        "cancelled B replaced C");
}

static async Task ResultsReloadKeepsSameClassificationAndReportsRefusal()
{
    await using var fixture = new Fixture();
    await fixture.LoadAAsync();
    var row = fixture.ViewModel.Rows.Single();
    var status = fixture.ViewModel.Status;
    var index = await fixture.ViewModel.EnsureScheduleAsync(refresh: true, default);
    Check(index == 0, "Reload changed the default session");
    var a = fixture.Transport.HoldLaps(1);
    var pending = fixture.ViewModel.SelectSessionAsync(index, default);
    await a.Entered.Task;
    Check(fixture.ViewModel.IsBusy && fixture.ViewModel.Rows.SingleOrDefault() == row
        && fixture.ViewModel.Status.Contains(status, StringComparison.Ordinal), "A lost its classification or metadata while refreshing");
    a.Response.SetResult(HttpStatusCode.Forbidden);
    await pending;
    Check(!fixture.ViewModel.IsBusy && fixture.ViewModel.Rows.Single() == row
        && fixture.ViewModel.Status.Contains(status, StringComparison.Ordinal)
        && fixture.ViewModel.Status.Contains("403", StringComparison.Ordinal), "A did not keep its classification and metadata alongside the refusal");
}

static async Task FactsCachedRefreshKeepsFullRealizedRowsAndSource()
{
    var clock = new FactsFixtureClock();
    var transport = new FactsRefreshTransport();
    var client = new JolpicaFactsClient(
        new HttpClient(transport),
        RequestGate.ForRequestsPerMinute(6000, TimeProvider.System, burst: 20));
    using var service = new ChampionsService(client, null, clock, NullLogger<ChampionsService>.Instance);
    var viewModel = new FactsViewModel(service);

    await viewModel.LoadAsync(force: false, default);
    var rows = viewModel.Champions.ToArray();
    var source = viewModel.SnapshotSource;
    Check(rows.Length == 20 && rows.Take(3).Select(static row => row.Driver).Distinct().Count() == 3
        && rows.Take(3).All(static row => row.Team.Length > 0 && row.Numbers.Length > 0),
        "fixture did not realize three distinct champions with full values");
    Check(source.StartsWith("source Jolpica · cached ", StringComparison.Ordinal),
        $"successful snapshot has no source or age: '{source}'");

    // Cross the cache-age minute boundary so a changed snapshot timestamp would be observable.
    clock.Now = clock.Now.AddHours(1);
    var held = transport.HoldRefresh();
    var pending = viewModel.LoadAsync(force: true, default);
    await held.Entered.Task.WaitAsync(TimeSpan.FromSeconds(2));
    Check(viewModel.IsBusy && !viewModel.IsColdLoading && viewModel.Champions.SequenceEqual(rows)
        && viewModel.FooterStatus.Contains(source, StringComparison.Ordinal),
        "held refresh hid cached rows or changed their source/time");
    held.Response.SetResult(HttpStatusCode.Forbidden);
    await pending;
    transport.ClearHold();

    Check(!viewModel.IsBusy && viewModel.Champions.SequenceEqual(rows),
        "refused refresh changed the full cached rows");
    Check(viewModel.Status.Contains("showing cached champions · champions unavailable: provider blocked the request (HTTP 403)", StringComparison.Ordinal),
        $"refused refresh status is wrong: '{viewModel.Status}'");
    Check(viewModel.SnapshotSource == source && viewModel.FooterStatus.Contains(source, StringComparison.Ordinal),
        $"refused refresh dropped the original source/time: '{viewModel.FooterStatus}'");

    await viewModel.LoadAsync(force: true, default);
    Check(!viewModel.IsBusy && viewModel.Champions.SequenceEqual(rows),
        "transport was not reusable after the held refusal");
}

static async Task ResultsFixedContextLoadsOnlyTheChosenClassification()
{
    await using var fixture = new Fixture();
    await fixture.LoadAAsync();
    var selection = fixture.Selection.Current!;
    var schedule = selection.Schedule!;
    var slot = schedule.Sessions[1] with { Name = "Qualifying", Type = "Qualifying" };
    schedule = schedule with { Sessions = schedule.Sessions.SetItem(1, slot) };
    var standalone = fixture.ViewModel;
    var standaloneRow = standalone.Rows.Single();
    var standaloneSessions = standalone.SessionNames.ToArray();
    var standaloneStatus = standalone.Status;
    var generation = fixture.Runner.State.Generation;
    var requestOffset = fixture.Transport.Requests.Count;
    var context = fixture.CreateResultsViewModel();

    context.SetSessionContext(schedule, slot);
    await context.LoadContextAsync(schedule, slot, default);

    var requests = fixture.Transport.Requests.Skip(requestOffset).ToArray();
    // Laps starts each classification load; official results, grid and overtakes are separate enrichments.
    var laps = requests.Where(static request => request.Endpoint == "laps").ToArray();
    Check(laps.SequenceEqual([("laps", 2)]),
        $"expected one primary laps request for session 2; got [{string.Join(", ", laps)}]");
    Check(!requests.Any(static request => request.Endpoint is "sessions" or "meetings"), "context re-fetched a timetable");
    Check(!requests.Any(static request => request.Endpoint is "location" or "car_data"), "context requested replay telemetry");
    Check(fixture.Runner.State.Generation == generation && context.ReplayGeneration == 0
        && !context.HasReplayLinks && context.ReplayStatus.Length == 0, "opening Results changed replay state");
    Check(context.IsContextual && !context.IsBusy && context.SessionNames.Count == 0
        && context.Headline == $"{schedule.MeetingName} · {slot.Name}" && context.Rows.SingleOrDefault()?.Code == "BBB",
        "context did not settle on the fixed qualifying slot");
    Check(ReferenceEquals(fixture.Selection.Current, selection), "context changed the shared race selection");
    Check(!standalone.IsContextual && !standalone.IsBusy && ReferenceEquals(standalone.Rows.SingleOrDefault(), standaloneRow)
        && standalone.Status == standaloneStatus && standalone.SessionNames.SequenceEqual(standaloneSessions),
        "context changed the standalone Results selection");
}

static async Task ResultsRestrictedRaceFallsBackToJolpicaClassification()
{
    await using var fixture = new Fixture();
    var race = new RaceReference(
        2026,
        1,
        "Miami Grand Prix",
        "miami",
        "Miami",
        "USA",
        new DateOnly(2026, 5, 3),
        MeetingKey: 1);
    Check(await fixture.Selection.SelectAsync(race, default), "fixture race schedule did not resolve");
    await fixture.ViewModel.EnsureScheduleAsync(refresh: false, default);

    var held = fixture.Transport.HoldLaps(3);
    var pending = fixture.ViewModel.SelectSessionAsync(2, default);
    await held.Entered.Task.WaitAsync(TimeSpan.FromSeconds(2));
    held.Response.SetResult(HttpStatusCode.Unauthorized);
    await pending;

    Check(!fixture.ViewModel.IsBusy && fixture.ViewModel.Rows.Count == 2,
        $"restricted race did not settle on Jolpica rows: busy={fixture.ViewModel.IsBusy}, rows={fixture.ViewModel.Rows.Count}, status='{fixture.ViewModel.Status}'");
    var first = fixture.ViewModel.Rows[0];
    Check(first.Position == "1" && first.Code == "NOR" && first.BestLap == "—"
        && first.Sector1 == "—" && first.Gap == "—" && first.Tyre == "—"
        && first.Pits == "—" && first.Official.Contains("25 pts", StringComparison.Ordinal)
        && first.Official.Contains("Finished", StringComparison.Ordinal),
        $"Jolpica row contains invented or missing data: {first}");
    Check(fixture.ViewModel.Status.Contains("Jolpica classification", StringComparison.Ordinal)
        && fixture.ViewModel.Status.Contains("OpenF1 restricted", StringComparison.Ordinal),
        $"fallback source is not visible: '{fixture.ViewModel.Status}'");
    var requests = fixture.Transport.Requests;
    Check(requests.Count(static request => request.Endpoint == "results.json") == 1,
        "fallback did not fetch the Jolpica classification once");
    Check(!requests.Any(static request => request.Endpoint is "qualifying.json" or "pitstops.json"),
        "classification fallback fetched unrelated Jolpica sections");
}

static async Task ResultsRestrictedPracticeDoesNotFallback()
{
    await using var fixture = new Fixture();
    var race = new RaceReference(
        2026,
        1,
        "Miami Grand Prix",
        "miami",
        "Miami",
        "USA",
        new DateOnly(2026, 5, 3),
        MeetingKey: 1);
    Check(await fixture.Selection.SelectAsync(race, default), "fixture race schedule did not resolve");
    await fixture.ViewModel.EnsureScheduleAsync(refresh: false, default);

    var held = fixture.Transport.HoldLaps(1);
    var pending = fixture.ViewModel.SelectSessionAsync(0, default);
    await held.Entered.Task.WaitAsync(TimeSpan.FromSeconds(2));
    held.Response.SetResult(HttpStatusCode.Unauthorized);
    await pending;

    Check(!fixture.ViewModel.IsBusy && fixture.ViewModel.Rows.Count == 0
        && fixture.ViewModel.Status.Contains("OpenF1 restricts anonymous access", StringComparison.Ordinal),
        $"restricted practice did not keep the OpenF1-only signpost: '{fixture.ViewModel.Status}'");
    Check(!fixture.Transport.Requests.Any(static request => request.Endpoint == "results.json"),
        "practice unexpectedly requested a Jolpica race classification");
}

static async Task ResultsKeylessContextDoesNotRequestClassificationOrReplay()
{
    await using var fixture = new Fixture();
    await fixture.ViewModel.EnsureScheduleAsync(refresh: false, default);
    var schedule = fixture.Selection.Current!.Schedule!;
    var slot = schedule.Sessions[1] with { SessionKey = null, Source = "Blacktop" };
    schedule = schedule with { Sessions = [slot] };
    var requestCount = fixture.Transport.Requests.Count;
    var generation = fixture.Runner.State.Generation;
    var context = fixture.CreateResultsViewModel();

    context.SetSessionContext(schedule, slot);
    await context.LoadContextAsync(schedule, slot, default);
    Check(fixture.Transport.Requests.Count == requestCount && fixture.Runner.State.Generation == generation,
        "opening keyless Results attempted a request");
    Check(!context.IsBusy && context.Rows.Count == 0 && !context.CanReplay && context.ReplayStatus.Length == 0
        && context.Status.Contains(TimetableNotice.TimingsOnly, StringComparison.Ordinal),
        "keyless Results did not settle with a timings-only reason and no replay attempt");

    var status = context.Status;
    await context.ReplaySelectedAsync(default);
    Check(fixture.Transport.Requests.Count == requestCount && fixture.Runner.State.Generation == generation
        && context.ReplayGeneration == 0 && !context.HasReplayLinks, "the keyless replay guard attempted a request");
    Check(context.Status == status && context.ReplayStatus.Contains("publishes the timetable, not telemetry", StringComparison.Ordinal),
        "the keyless replay guard did not explain the missing telemetry separately");
}

static async Task SeasonFutureRaceDetailsShowReasonAndDoNotOpen()
{
    var now = new DateTimeOffset(2026, 12, 25, 12, 0, 0, TimeSpan.Zero);
    var circuit = new Circuit("future", "FUT", "Future Circuit", "Nowhere");
    var future = new RaceWeekend(99, 2027, 1, circuit, "Future Grand Prix", now.AddDays(7));
    var past = future with { MeetingKey = 1, Season = 2026, Round = 1, Name = "Past Grand Prix", RaceStart = now.AddDays(-7) };
    var opened = 0;
    RaceWeekend? openedRace = null;
    var status = string.Empty;

    var futureOpened = await SeasonHubViewModel.TryOpenRaceDetailsAsync(
        future,
        now,
        race => { opened++; openedRace = race; return Task.CompletedTask; },
        reason => status = reason);
    Check(!futureOpened && opened == 0 && openedRace is null
        && status == "Race details publish after the race starts.",
        $"A future race row opened details or did not explain the reason: opened={opened}, status='{status}'");

    status = string.Empty;
    var pastOpened = await SeasonHubViewModel.TryOpenRaceDetailsAsync(
        past,
        now,
        race => { opened++; openedRace = race; return Task.CompletedTask; },
        reason => status = reason);
    Check(pastOpened && opened == 1 && ReferenceEquals(openedRace, past) && status.Length == 0,
        "A started race row did not open its details");

    var missingOpened = await SeasonHubViewModel.TryOpenRaceDetailsAsync(
        null,
        now,
        _ => { opened++; return Task.CompletedTask; },
        reason => status = reason);
    Check(!missingOpened && opened == 1 && status == "Race details are unavailable for this round.",
        $"A missing race row did not report its reason: opened={opened}, status='{status}'");
}

static async Task ReplayReplacementOnlyShowsLoadingForTheCurrentGeneration()
{
    await using var fixture = new Fixture();
    await fixture.LoadAAsync();
    var compare = fixture.Compare;
    compare.RefreshDriverList();
    Check(!compare.IsLoading && compare.ShowChart && compare.Status.Contains("No replay", StringComparison.OrdinalIgnoreCase),
        "Idle Compare announced loading");

    var from = new DateTimeOffset(2026, 5, 3, 10, 0, 0, TimeSpan.Zero);
    var a = fixture.Transport.HoldOutline(1);
    var generationA = await fixture.Runner.RequestReplayAsync(new SessionRequest(1, "Practice", from, "miami"), default);
    await a.Entered.Task;
    compare.RefreshDriverList();
    Check(compare.IsLoading && !compare.ShowChart && compare.Status.Contains("loading", StringComparison.OrdinalIgnoreCase),
        $"A is loading, but Compare says '{compare.Status}'");
    fixture.Timing.SetReplayContext(generationA);

    var b = fixture.Transport.HoldOutline(2);
    var readyB = fixture.Runner.SwitchToAsync(new SessionRequest(2, "Qualifying", from, "miami"), default);
    await b.Entered.Task;
    var generationB = fixture.Runner.State.Generation;
    Check(generationB > generationA, "B did not replace A");
    a.Response.SetResult(HttpStatusCode.Forbidden);
    compare.RefreshDriverList();
    Check(compare.IsLoading && !compare.ShowChart && compare.Status.Contains("loading", StringComparison.OrdinalIgnoreCase)
        && compare.Drivers.Count == 0 && compare.Left is null && compare.Right is null, "Compare did not follow loading B");
    fixture.Timing.Render();
    Check(!fixture.Timing.IsLoading && fixture.Timing.SessionLabel == "Replay replaced" && fixture.Timing.Rows.Count == 0,
        "The contextual Timing visit showed the replacement's loading state");

    b.Response.SetResult(HttpStatusCode.Forbidden);
    await readyB;
    compare.RefreshDriverList();
    Check(!compare.IsLoading && compare.ShowChart && compare.Status.Contains("403", StringComparison.Ordinal) && compare.Drivers.Count == 0,
        $"Compare did not give B's terminal reason: '{compare.Status}'");
}

static async Task TimingTreatsScheduleResolutionAsLoading()
{
    await using var fixture = new Fixture();
    await fixture.LoadAAsync();
    var barrier = fixture.Transport.HoldSchedule();
    var race = new RaceReference(2026, 12, "Other Grand Prix", "other", "Other", "", new DateOnly(2026, 9, 20), 99);
    var pending = fixture.Selection.SelectAsync(race, default);
    await barrier.Entered.Task;
    try
    {
        fixture.Timing.Render();
        Check(fixture.Timing.StatusLine.Contains("loading", StringComparison.OrdinalIgnoreCase) && fixture.Timing.Rows.Count == 0,
            $"Timing treated schedule resolution as settled: '{fixture.Timing.StatusLine}'");
    }
    finally
    {
        barrier.Response.SetResult(HttpStatusCode.Forbidden);
        await pending;
    }

    fixture.Timing.Render();
    Check(!fixture.Timing.StatusLine.Contains("loading", StringComparison.OrdinalIgnoreCase), "Timing kept loading after timetable refusal");
}

static async Task EndedContextualReplayRetainsFinalFrameUntilReplaced()
{
    await using var fixture = new Fixture();
    await fixture.LoadAAsync();
    var from = new DateTimeOffset(2026, 5, 3, 10, 0, 0, TimeSpan.Zero);
    var request = new SessionRequest(3, "Race", from, "miami");
    fixture.Transport.PublishReplaySamples = true;
    using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
    var error = await fixture.Runner.SwitchToAsync(request, timeout.Token);
    Check(error is null, $"The recording did not load: '{error}'");
    while (fixture.Runner.State.Phase == ReplayPhase.Ready)
    {
        await Task.Delay(TimeSpan.FromMilliseconds(20), timeout.Token);
    }

    var ended = fixture.Runner.State;
    fixture.Timing.SetReplayContext(ended.Generation);
    fixture.Timing.Render();
    Check(ended.Phase == ReplayPhase.Ended && fixture.Timing.ShowTiming
        && fixture.Timing.Rows.Single().Speed == "302", "Timing hid or lost the final recorded sample");

    var outline = fixture.Transport.HoldOutline(2);
    try
    {
        var replacement = await fixture.Runner.RequestReplayAsync(new SessionRequest(2, "Qualifying", from, "miami"), timeout.Token);
        await outline.Entered.Task.WaitAsync(timeout.Token);
        Check(replacement > ended.Generation, "The replacement did not supersede the ended replay");
        fixture.Timing.Render();
        Check(fixture.Timing.SessionLabel == "Replay replaced" && fixture.Timing.Rows.Count == 0 && !fixture.Timing.IsLoading,
            "Contextual Timing retained the final frame or followed the replacement's loading state");
    }
    finally
    {
        outline.Response.TrySetResult(HttpStatusCode.Forbidden);
    }
}

static async Task PitWallIdleDoesNotReportLoading()
{
    await using var fixture = new Fixture();
    await fixture.LoadAAsync();
    fixture.PitWall.RefreshReplayState();
    Check(fixture.PitWall.SessionState.Contains("no replay", StringComparison.OrdinalIgnoreCase),
        $"Idle Pit Wall displays '{fixture.PitWall.SessionState}'");
}

static async Task PitWallLateClassificationFailureKeepsTheReplacementLoading()
{
    await using var fixture = new Fixture();
    await fixture.LoadAAsync();
    var from = new DateTimeOffset(2026, 5, 3, 10, 0, 0, TimeSpan.Zero);
    await fixture.Runner.SwitchToAsync(new SessionRequest(1, "Practice", from, "miami"), default);
    var a = fixture.Transport.HoldLaps(1);
    var loadA = fixture.PitWall.LoadAsync(default);
    await a.Entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
    try
    {
        await fixture.Runner.SwitchToAsync(new SessionRequest(2, "Qualifying", from, "miami"), default);
        var b = fixture.Transport.HoldLaps(2);
        var loadB = fixture.PitWall.LoadAsync(default);
        try
        {
            await b.Entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
            a.Response.SetException(new InvalidOperationException("late classification failure"));
            try
            {
                await loadA;
                throw new InvalidOperationException("Expected the fixture's late failure");
            }
            catch (InvalidOperationException exception) when (exception.Message == "late classification failure")
            {
                Check(fixture.PitWall.IsPreparingTiming && fixture.PitWall.Status == "loading classification",
                    $"A's late failure changed B's presentation to '{fixture.PitWall.Status}'");
            }
        }
        finally
        {
            b.Response.TrySetResult(HttpStatusCode.Forbidden);
            await loadB;
        }

        Check(!fixture.PitWall.IsPreparingTiming && fixture.PitWall.Status.Contains("403", StringComparison.Ordinal),
            $"B did not settle on its refusal: '{fixture.PitWall.Status}'");
    }
    finally
    {
        a.Response.TrySetResult(HttpStatusCode.Forbidden);
    }
}

static async Task TrackStopsLoadingWhenNeitherDriverHasAnOutline()
{
    await using var fixture = new Fixture();
    await fixture.LoadAAsync();
    var track = fixture.Track();
    await track.LoadSelectedRaceAsync(fixture.Selection.Current!, default);
    Check(!track.IsBusy && track.Outline is null && track.Status.Contains("no car completed", StringComparison.OrdinalIgnoreCase),
        $"Track did not settle on missing geometry: busy={track.IsBusy}, status='{track.Status}'");
}

static void Check(bool condition, string message)
{
    if (!condition)
    {
        throw new InvalidOperationException(message);
    }
}

sealed class Fixture : IAsyncDisposable
{
    private readonly HttpClient _http;
    private readonly RaceVaultService _vault;
    private readonly SessionRunner _runner;
    private readonly RequestGate _gate = new(TimeSpan.FromMilliseconds(1), TimeProvider.System, burst: 50);
    private readonly FixtureClock _time = new();
    private readonly OpenF1Client _client;
    private readonly OpenF1SessionTimingLoader _timing;
    private readonly JolpicaRaceDetailClient _jolpica;

    public Fixture(HttpMessageHandler? transport = null)
    {
        _http = new HttpClient(transport ?? Transport);
        // Bypass the payload cache so a duplicate classification load reaches the transport.
        _client = new OpenF1Client(_http, _gate);
        var composer = new TimetableComposer(new OpenF1WeekendLoader(_client, _time), new BlacktopClient(_http, _gate, null), _time);
        _vault = new RaceVaultService(new JolpicaRaceVaultClient(_http, _gate), null, _time, NullLogger<RaceVaultService>.Instance);
        var store = new TelemetrySnapshotStore();
        var clock = new SystemClock();
        _runner = new SessionRunner(new OpenF1ReplayLoader(_client, new OpenF1TrackOutlineLoader(_client)),
            new DefaultSessionResolver(composer, new OpenF1CircuitCatalogue(_client), _time), store, _time, clock,
            NullLogger<SessionRunner>.Instance);
        Selection = new RaceSelectionService(_vault, composer, _runner, _time);
        _timing = new OpenF1SessionTimingLoader(_client);
        _jolpica = new JolpicaRaceDetailClient(_http, _gate, null, _time);
        var context = new SessionContextService(_client);
        ViewModel = CreateResultsViewModel();
        Compare = new CompareViewModel(_runner, Selection);
        Timing = new TimingTowerViewModel(_runner, Selection, context);
        PitWall = new PitWallViewModel(_runner, Selection, _timing, _client, store, context, clock);
    }

    public ResultsViewModel ViewModel { get; }
    public CompareViewModel Compare { get; }
    public TimingTowerViewModel Timing { get; }
    public PitWallViewModel PitWall { get; }
    public RaceSelectionService Selection { get; }
    public SessionRunner Runner => _runner;
    public ResultsTransport Transport { get; } = new();

    public ResultsViewModel CreateResultsViewModel() => new(Selection, _timing, _runner, _client, _jolpica, _time);

    public RaceDetailViewModel RaceDetail() => new(_jolpica, new OpenF1RaceDetailSource(null, _time),
        new LapChartService(new JolpicaLapTimesClient(_http, _gate), null, _time),
        new PositionChartService(_client), new RaceConditionsClient(_client), _time);

    public CircuitMapViewModel Track()
    {
        var time = new FixtureClock();
        var client = new OpenF1Client(_http, _gate);
        var calendar = new JolpicaClient(_http, _gate);
        return new CircuitMapViewModel(new OpenF1CircuitCatalogue(client), new OpenF1TrackOutlineLoader(client),
            new JolpicaCircuitWinners(_http, _gate, calendar, null, time), calendar,
            new WikimediaImageClient(_http, _gate, time), new F1Images(new F1ImageResolver(_http, new ImageMemoryCache(1))),
            new SqliteMediaCache(":memory:"), time);
    }

    public async Task LoadAAsync()
    {
        await ViewModel.EnsureScheduleAsync(refresh: false, default);
        await ViewModel.SelectSessionAsync(0, default);
        if (ViewModel.Rows.Single().Code != "AAA" || ViewModel.IsBusy)
        {
            throw new InvalidOperationException("failed to seed A");
        }
    }

    public async ValueTask DisposeAsync()
    {
        Transport.ReleaseAll();
        await _runner.DisposeAsync();
        _vault.Dispose();
        _http.Dispose();
    }

    private sealed class FixtureClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 5, 3, 10, 0, 0, TimeSpan.Zero);
    }
}

sealed class FactsFixtureClock : TimeProvider
{
    public DateTimeOffset Now { get; set; } = new(2026, 12, 20, 22, 15, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => Now;
}

sealed class FactsRefreshTransport : HttpMessageHandler
{
    private TaskCompletionSource? _entered;
    private TaskCompletionSource<HttpStatusCode>? _refresh;

    public (TaskCompletionSource Entered, TaskCompletionSource<HttpStatusCode> Response) HoldRefresh()
    {
        _entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        _refresh = new(TaskCreationOptions.RunContinuationsAsynchronously);
        return (_entered, _refresh);
    }

    // One refresh fans out per season, so clear the refusal latch only after the whole load settles.
    public void ClearHold()
    {
        _refresh = null;
        _entered = null;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var status = HttpStatusCode.OK;
        if (_refresh is { } refresh)
        {
            _entered?.TrySetResult();
            status = await refresh.Task.WaitAsync(cancellationToken);
        }

        if (status != HttpStatusCode.OK)
        {
            return new HttpResponseMessage(status);
        }

        var season = int.Parse(request.RequestUri!.Segments[^3].Trim('/'), CultureInfo.InvariantCulture);
        var text = season.ToString(CultureInfo.InvariantCulture);
        var body = System.Text.Json.JsonSerializer.Serialize(new
        {
            MRData = new
            {
                StandingsTable = new
                {
                    StandingsLists = new[]
                    {
                        new
                        {
                            season = text,
                            DriverStandings = new[]
                            {
                                new
                                {
                                    position = "1",
                                    points = (400 + 2026 - season).ToString(CultureInfo.InvariantCulture),
                                    wins = (2026 - season + 3).ToString(CultureInfo.InvariantCulture),
                                    Driver = new { givenName = "Champion", familyName = text },
                                    Constructors = new[] { new { name = $"Team {text}" } },
                                },
                            },
                        },
                    },
                },
            },
        });
        return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body) };
    }
}

sealed class ResultsTransport : HttpMessageHandler
{
    private readonly ConcurrentDictionary<int, PendingLaps> _pending = new();
    private readonly ConcurrentDictionary<int, PendingLaps> _outlines = new();
    private readonly ConcurrentQueue<(string Endpoint, int SessionKey)> _requests = new();
    private static readonly string[] Codes = ["", "AAA", "BBB", "CCC"];
    private PendingLaps? _schedule;

    public IReadOnlyCollection<(string Endpoint, int SessionKey)> Requests => _requests;
    public bool PublishReplaySamples { get; set; }

    public PendingLaps HoldLaps(int key) => _pending[key] = new PendingLaps();
    public PendingLaps HoldOutline(int key) => _outlines[key] = new PendingLaps();
    public PendingLaps HoldSchedule() => _schedule = new PendingLaps();

    public void ReleaseAll()
    {
        foreach (var pending in _pending.Values)
        {
            pending.Response.TrySetResult(HttpStatusCode.Forbidden);
        }
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var uri = request.RequestUri!;
        var endpoint = uri.Segments[^1];
        var sessionKey = HttpUtility.ParseQueryString(uri.Query)["session_key"];
        var key = sessionKey is null ? 0 : int.Parse(sessionKey, CultureInfo.InvariantCulture);
        _requests.Enqueue((endpoint, key));
        if (endpoint is "sessions" or "meetings" && Interlocked.Exchange(ref _schedule, null) is { } schedule)
        {
            schedule.Entered.SetResult();
            return new HttpResponseMessage(await schedule.Response.Task.WaitAsync(cancellationToken));
        }

        if (endpoint == "location" && _outlines.TryRemove(key, out var outline))
        {
            outline.Entered.SetResult();
            return new HttpResponseMessage(await outline.Response.Task.WaitAsync(cancellationToken));
        }

        if (endpoint == "laps" && _pending.TryRemove(key, out var pending))
        {
            pending.Entered.SetResult();
            // Deliberately model a transport that can finish after the caller cancelled.
            var status = await pending.Response.Task;
            if (status != HttpStatusCode.OK)
            {
                return new HttpResponseMessage(status);
            }
        }

        var body = endpoint switch
        {
            "sessions" => "[" + string.Join(",", Enumerable.Range(1, 3).Select(i =>
                $$"""{"meeting_key":1,"session_key":{{i}},"session_name":"Session {{i}}","session_type":"{{(i == 3 ? "Race" : "Practice")}}","year":2026,"circuit_short_name":"Miami","location":"Miami","country_name":"USA","date_start":"2026-05-03T1{{i}}:00:00+00:00","date_end":"2026-05-03T1{{i}}:30:00+00:00"}""")) + "]",
            "meetings" => """[{"meeting_key":1,"meeting_name":"Miami Grand Prix","circuit_short_name":"Miami"}]""",
            "laps" => """[{"driver_number":44,"lap_number":1,"lap_duration":94.0}]""",
            "results.json" => """{"MRData":{"RaceTable":{"Races":[{"season":"2026","round":"1","raceName":"Miami Grand Prix","date":"2026-05-03","Results":[{"position":"1","positionText":"1","points":"25","laps":"57","grid":"1","status":"Finished","Driver":{"driverId":"norris","givenName":"Lando","familyName":"Norris","code":"NOR"},"Constructor":{"constructorId":"mclaren","name":"McLaren"}},{"position":"2","positionText":"2","points":"18","laps":"57","grid":"2","status":"Finished","Driver":{"driverId":"piastri","givenName":"Oscar","familyName":"Piastri","code":"PIA"},"Constructor":{"constructorId":"mclaren","name":"McLaren"}}]}]}}}""",
            "drivers" when key > 0 && key < Codes.Length => $$"""[{"driver_number":44,"name_acronym":"{{Codes[key]}}","team_colour":"E8002D"}]""",
            "location" when PublishReplaySamples && key == 3 && uri.Query.Contains("driver_number=44", StringComparison.Ordinal) => Outline(),
            "location" when PublishReplaySamples && key == 3 => """[{"driver_number":44,"date":"2026-05-03T10:00:00+00:00","x":0,"y":0},{"driver_number":44,"date":"2026-05-03T10:00:01+00:00","x":1,"y":0}]""",
            "car_data" when PublishReplaySamples && key == 3 => """[{"driver_number":44,"date":"2026-05-03T10:00:00+00:00","speed":301},{"driver_number":44,"date":"2026-05-03T10:00:01+00:00","speed":302}]""",
            "position" or "intervals" or "stints" or "pit" or "session_result" or "overtakes" or "location" or "weather" or "race_control" => "[]",
            _ => throw new InvalidOperationException($"unexpected fixture request: {uri}"),
        };
        return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body) };
    }

    private static string Outline() => System.Text.Json.JsonSerializer.Serialize(Enumerable.Range(0, 61).Select(index => new
    {
        driver_number = 44,
        date = new DateTimeOffset(2026, 5, 3, 10, 0, 0, TimeSpan.Zero).AddSeconds(index),
        x = 5000 * Math.Cos(Math.Tau * index / 60),
        y = 5000 * Math.Sin(Math.Tau * index / 60),
    }));

    public sealed class PendingLaps
    {
        public TaskCompletionSource Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource<HttpStatusCode> Response { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }
}
