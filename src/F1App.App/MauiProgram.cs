#if DEBUG
using Ailoha.Agent;
#endif
using F1App.Domain;
using F1App.Features.Archive;
using F1App.Features.Facts;
using F1App.Features.More;
using F1App.Features.News;
using F1App.Features.PitWall;
using F1App.Features.Races;
using F1App.Features.Report;
using F1App.Features.Paddock;
using F1App.Features.Season;
using F1App.Features.Compare;
using F1App.Features.Results;
using F1App.Features.Strategy;
using F1App.Features.Settings;
using F1App.Features.TimingTower;
using F1App.Features.TrackMap;
using F1App.Features.Weekend;
using F1App.Services;
using F1App.Telemetry.Diagnostics;
using F1App.Telemetry;
using F1App.Telemetry.Providers;
using F1App.Telemetry.News;
using F1App.Telemetry.Replay;
using F1App.Telemetry.Regulations;
using F1App.Telemetry.Circuits;
using F1App.Telemetry.Facts;
using F1App.Telemetry.Media;
using F1App.Telemetry.Strategy;
using F1App.Telemetry.Timing;
using F1App.Telemetry.Weekend;
using Microsoft.Extensions.Logging;
using SkiaSharp.Views.Maui.Controls.Hosting;

namespace F1App;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
#if DEBUG && FACTS_LOADING_UI_TEST && WINDOWS
        if (BuildMetadata.Read("Microsoft.Maui.ApplicationModel.AppInfo.PackageName", typeof(MauiProgram).Assembly)
            != "org.f1telemetry.factsuitest")
        {
            throw new InvalidOperationException("Build the Facts UI fixture with a separate --artifacts-path.");
        }
#endif
#if DEBUG && DEVICE_UI_FIXTURE && WINDOWS
        if (BuildMetadata.Read("Microsoft.Maui.ApplicationModel.AppInfo.PackageName", typeof(MauiProgram).Assembly)
            != "org.f1telemetry.devicefixture")
        {
            throw new InvalidOperationException("Build the device UI fixture with a separate --artifacts-path.");
        }
#endif
        var builder = MauiApp.CreateBuilder();

#if ANDROID
        // The underlined Material field is the platform's look, not this app's; see FlatFields.
        Platforms.Android.FlatFields.Install();
#endif


        builder
            .UseMauiApp<App>()
            .UseSkiaSharp()

            // Barlow Semi Condensed, SIL OFL 1.1 - the closest open relative of F1's own display face.
            // The OFL text ships beside the files in Resources/Fonts, as the licence requires.
            .ConfigureFonts(static fonts =>
            {
                fonts.AddFont("BarlowSemiCondensed-Regular.ttf", "BarlowRegular");
                fonts.AddFont("BarlowSemiCondensed-SemiBold.ttf", "BarlowSemiBold");
                fonts.AddFont("BarlowSemiCondensed-Bold.ttf", "BarlowBold");
            });

        // Dev-only, and after UseMauiApp: the agent hooks MAUI's own inspection providers, which do not exist
        // yet if this runs first. Debug builds only - a release build has no agent and no listening port.
#if DEBUG
        builder.AddMauiDevFlowAgent(options =>
        {
            options.EnableProfiler = true;
            // The agent's file log uses MAUI's cache directory, which F1APP_DATA_DIR does not redirect.
            options.EnableFileLogging = string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(AppDataDirectory.OverrideVariable));
        });
#endif

        // One gate per provider: the free tiers are per-credential budgets, not per-call.
        // Burst 3: a session load issues three requests back to back (outline, positions, telemetry).
        // Pacing them instead would stall the first screen for seconds for no benefit.
        var openF1Gate = RequestGate.ForRequestsPerMinute(
            ProviderLimits.OpenF1PerMinute, TimeProvider.System, burst: ProviderLimits.OpenF1Burst);
        // One Jolpica gate for every Jolpica client: the hourly cap is per IP, so separate buckets for the
        // calendar, the champions and the vault would together send several times the published budget.
        var jolpicaGate = RequestGate.ForRequestsPerMinute(
            ProviderLimits.JolpicaPerMinute, TimeProvider.System, burst: ProviderLimits.JolpicaBurst);

        // Blacktop needs a provider key and this app ships none: the only caller that may hold one is a Worker the
        // reader runs themselves (tools/blacktop-proxy), and the client sends that Worker's token instead.
        var blacktopGate = RequestGate.ForRequestsPerMinute(
            ProviderLimits.BlacktopPerMinute, TimeProvider.System, burst: ProviderLimits.BlacktopBurst);

        // Pacing is the gate's job; this pipeline retries what pacing cannot fix (timeouts, 5xx) and stops
        // calling a provider that is failing outright. It never retries a 429 - that is a throttle, not a fault.
        var openF1Resilience = OpenF1Resilience.Create();

        var newsGate = RequestGate.ForRequestsPerMinute(20, TimeProvider.System, burst: 10);

        // The FIA publishes no limit for its regulations library, and one screen load is one request kept for a day:
        // a deliberately low pace is enough to stay polite.
        var fiaGate = RequestGate.ForRequestsPerMinute(
            ProviderLimits.FiaPerMinute, TimeProvider.System, burst: ProviderLimits.FiaBurst);

        // F1's artwork is hotlinked and held in memory only: no disk cache, nothing to redistribute.
        builder.Services.AddSingleton(_ => new F1App.Telemetry.Media.ImageMemoryCache(capacity: 96));
        builder.Services.AddSingleton(sp => new F1App.Telemetry.Media.F1ImageResolver(
            sp.GetRequiredService<HttpClient>(),
            sp.GetRequiredService<F1App.Telemetry.Media.ImageMemoryCache>()));
        builder.Services.AddSingleton<F1Images>();

        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddSingleton<IClock, SystemClock>();
        var cacheOrigin = BuildMetadata.Read("JolpicaCacheOrigin", typeof(MauiProgram).Assembly);
        if (Uri.TryCreate(cacheOrigin, UriKind.Absolute, out var jolpicaOrigin) && JolpicaSnapshotClient.IsValidOrigin(jolpicaOrigin))
        {
            builder.Services.AddKeyedSingleton<HttpClient>("jolpica-cache", static (_, _) => new HttpClient(new HttpClientHandler
            {
                AllowAutoRedirect = false,
                UseCookies = false,
            }));
            builder.Services.AddSingleton(_ => new JolpicaEnrollment(jolpicaOrigin, SecureStorage.Default));
            builder.Services.AddSingleton(sp => new JolpicaSnapshotClient(sp.GetRequiredKeyedService<HttpClient>("jolpica-cache"),
                jolpicaOrigin, sp.GetRequiredService<TimeProvider>(), sp.GetRequiredService<JolpicaEnrollment>().ReadKeyAsync));
        }

        builder.Services.AddSingleton(_ =>
        {
#if DEBUG && DEVICE_UI_FIXTURE
            var http = new HttpClient(new DeviceHttpFixture()) { Timeout = TimeSpan.FromSeconds(20) };
#else
            var http = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
#endif

            // A spoofed Windows browser agent made Jolpica's Cloudflare challenge answer 403 (measured
            // 2026-12-25); this honest identifier answers 200 on every configured provider and feed.
            http.DefaultRequestHeaders.UserAgent.ParseAdd(
                "f1telemetry/0.1 (F1 Telemetry companion; +https://github.com/aeleftheriadis/F1MauiApp)");
            return http;
        });

        var databasePath = Path.Combine(AppDataDirectory.Current, "f1app.db");

        // Every provider response is kept in SQLite, so a restart re-uses what the free tier already paid for.
        builder.Services.AddSingleton(_ => new SqlitePayloadCache(databasePath));

        builder.Services.AddSingleton(sp => new OpenF1Client(
            sp.GetRequiredService<HttpClient>(),
            openF1Gate,
            openF1Resilience,
            sp.GetRequiredService<SqlitePayloadCache>(),
            sp.GetRequiredService<TimeProvider>()));
        builder.Services.AddSingleton(sp => new JolpicaClient(sp.GetRequiredService<HttpClient>(), jolpicaGate,
            sp.GetService<JolpicaSnapshotClient>()));
#if DEBUG && FACTS_LOADING_UI_TEST
        builder.Services.AddKeyedSingleton<HttpClient>("facts-loading-test", static (_, _) => new HttpClient(new FactsLoadingFixture()));
        builder.Services.AddSingleton(sp => new JolpicaFactsClient(
            sp.GetRequiredKeyedService<HttpClient>("facts-loading-test"), RequestGate.ForRequestsPerMinute(6000, TimeProvider.System, burst: 20)));
#else
        builder.Services.AddSingleton(sp => new JolpicaFactsClient(sp.GetRequiredService<HttpClient>(), jolpicaGate));
#endif
        // The vault costs one request per season since 1950 and syncs once, resuming where it stopped: at
        // the published 500/hour it takes about ten minutes the first time, and is then cached for good.
        builder.Services.AddSingleton(sp => new JolpicaRaceVaultClient(sp.GetRequiredService<HttpClient>(), jolpicaGate));
        builder.Services.AddSingleton(sp => new JolpicaSeasonResultsClient(sp.GetRequiredService<HttpClient>(), jolpicaGate));
        builder.Services.AddSingleton(sp => new JolpicaLapTimesClient(sp.GetRequiredService<HttpClient>(), jolpicaGate));
        builder.Services.AddSingleton(sp => new JolpicaStandingsClient(sp.GetRequiredService<HttpClient>(), jolpicaGate,
            sp.GetService<JolpicaSnapshotClient>()));
        builder.Services.AddSingleton(sp => new JolpicaDriverCareerClient(sp.GetRequiredService<HttpClient>(), jolpicaGate));
        builder.Services.AddSingleton(sp => new JolpicaTeamCareerClient(sp.GetRequiredService<HttpClient>(), jolpicaGate));
        builder.Services.AddSingleton(sp => new JolpicaCircuitRecordClient(
            sp.GetRequiredService<JolpicaClient>(),
            sp.GetRequiredService<HttpClient>(),
            jolpicaGate));
        builder.Services.AddSingleton(sp => new SessionContextService(sp.GetRequiredService<OpenF1Client>()));
        builder.Services.AddSingleton(sp => new RaceConditionsClient(sp.GetRequiredService<OpenF1Client>()));
        builder.Services.AddSingleton(sp => new PositionChartService(sp.GetRequiredService<OpenF1Client>()));
        builder.Services.AddSingleton(sp => new SeasonRecordsBackfill(
            sp.GetRequiredService<JolpicaSeasonResultsClient>(),
            sp.GetService<SqliteFactsCache>(),
            TimeProvider.System));
        builder.Services.AddSingleton(sp => new LapChartService(
            sp.GetRequiredService<JolpicaLapTimesClient>(),
            sp.GetService<SqliteFactsCache>(),
            TimeProvider.System));
        builder.Services.AddSingleton(sp => new DriverResultsService(
            sp.GetRequiredService<JolpicaDriverCareerClient>(),
            sp.GetService<SqliteFactsCache>(),
            TimeProvider.System));
        builder.Services.AddSingleton(sp => new SeasonStatusService(
            sp.GetRequiredService<JolpicaSeasonResultsClient>(),
            sp.GetService<SqliteFactsCache>(),
            TimeProvider.System));
#if DEBUG && FACTS_LOADING_UI_TEST
        // The fixture starts cold on every launch and never reads or writes real champions.
        builder.Services.AddSingleton(sp => new ChampionsService(sp.GetRequiredService<JolpicaFactsClient>(),
            null, sp.GetRequiredService<TimeProvider>(), sp.GetRequiredService<ILogger<ChampionsService>>()));
#else
        builder.Services.AddSingleton<ChampionsService>();
#endif
        builder.Services.AddSingleton(sp => new RaceVaultService(
            sp.GetRequiredService<JolpicaRaceVaultClient>(),
            sp.GetRequiredService<SqliteFactsCache>(),
            sp.GetRequiredService<TimeProvider>(),
            sp.GetRequiredService<ILogger<RaceVaultService>>(),
            sp.GetService<JolpicaSeasonPolesClient>(),
            RaceArchiveSeed.LoadBundled()));
        builder.Services.AddSingleton<TeammateDuelService>();
        builder.Services.AddSingleton(sp => new DriverSeasonProfileService(sp.GetService<SqliteFactsCache>()));

        builder.Services.AddSingleton(sp => new SqliteRaceCalendarStore(
            databasePath,
            sp.GetRequiredService<JolpicaClient>()));

        builder.Services.AddSingleton(_ => new SqliteFactsCache(databasePath));
        builder.Services.AddSingleton<IRaceCalendarStore>(sp => sp.GetRequiredService<SqliteRaceCalendarStore>());

        builder.Services.AddSingleton<TelemetrySnapshotStore>();
        builder.Services.AddSingleton<OpenF1TrackOutlineLoader>();
        builder.Services.AddSingleton<OpenF1ReplayLoader>();
        builder.Services.AddSingleton<OpenF1CircuitCatalogue>();
        builder.Services.AddSingleton<OpenF1StrategyLoader>();
        builder.Services.AddSingleton(sp => new JolpicaCircuitWinners(
            sp.GetRequiredService<HttpClient>(),
            jolpicaGate,
            sp.GetRequiredService<JolpicaClient>(),
            sp.GetRequiredService<SqliteFactsCache>(),
            sp.GetRequiredService<TimeProvider>()));
        builder.Services.AddSingleton<OpenF1SessionTimingLoader>();
        builder.Services.AddSingleton<DefaultSessionResolver>();
        builder.Services.AddSingleton<SessionRunner>();
        builder.Services.AddSingleton<RaceSelectionService>();
        builder.Services.AddTransient<RacePickerPage>();
        builder.Services.AddSingleton(sp => new OpenF1WeekendLoader(
            sp.GetRequiredService<OpenF1Client>(),
            sp.GetRequiredService<TimeProvider>()));

        // An empty gateway address is the default and means off: the client then answers "no key" without a request
        // and the composer returns OpenF1's own answer, which is exactly how the app behaved before a gateway existed.
        // The address and token are read once, when the client is first resolved; editing them later needs a restart,
        // which is why the gateway fields on the Settings screen say exactly that.
        builder.Services.AddSingleton(sp => new BlacktopClient(
            sp.GetRequiredService<HttpClient>(),
            blacktopGate,
            sp.GetRequiredService<AppSettings>().GatewayToken,
            sp.GetRequiredService<AppSettings>().GatewayAddress));
        builder.Services.AddSingleton<TimetableComposer>();

        builder.Services.AddSingleton(sp => new NewsService(
            sp.GetRequiredService<HttpClient>(),
            newsGate,
            sp.GetRequiredService<TimeProvider>(),
            sp.GetRequiredService<ILogger<NewsService>>()));

        builder.Services.AddSingleton(sp => new FiaRegulationsClient(
            sp.GetRequiredService<HttpClient>(),
            fiaGate,
            sp.GetRequiredService<TimeProvider>()));

        builder.Services.AddSingleton<AppSettings>();
#if ANDROID
        builder.Services.AddSingleton<ISessionNotificationScheduler, Platforms.Android.AndroidSessionNotificationScheduler>();
#else
        builder.Services.AddSingleton<ISessionNotificationScheduler, UnsupportedSessionNotificationScheduler>();
#endif
        builder.Services.AddSingleton<SessionNotificationCoordinator>();
        builder.Services.AddTransient<TimingTowerViewModel>();
        builder.Services.AddTransient<TimingTowerPage>();
        builder.Services.AddTransient<CircuitMapViewModel>();
        builder.Services.AddTransient<TrackMapPage>();
        builder.Services.AddSingleton<WeekendViewModel>();
        builder.Services.AddSingleton<WeekendPage>();
        builder.Services.AddSingleton<NewsViewModel>();
        builder.Services.AddSingleton<NewsPage>();
        builder.Services.AddSingleton<SettingsViewModel>();
        builder.Services.AddSingleton<SettingsPage>();
        builder.Services.AddSingleton<ReportIssuePage>();
        builder.Services.AddTransient<ResultsViewModel>();
        builder.Services.AddTransient<ResultsPage>();
        builder.Services.AddSingleton<FactsViewModel>();
        builder.Services.AddSingleton<FactsPage>();
        builder.Services.AddSingleton<StrategyViewModel>();
        builder.Services.AddSingleton<StrategyPage>();
        builder.Services.AddSingleton<CompareViewModel>();
        builder.Services.AddSingleton<ComparePage>();
        builder.Services.AddSingleton<PitWallViewModel>();
        builder.Services.AddSingleton<PitWallPage>();
        builder.Services.AddSingleton<SeasonHubViewModel>();
        builder.Services.AddSingleton<SeasonHubPage>();
        builder.Services.AddSingleton<ArchiveViewModel>();
        builder.Services.AddSingleton<ArchiveRaceDetailResolver>();
        builder.Services.AddSingleton<ArchivePage>();
        builder.Services.AddSingleton(sp => new JolpicaRaceDetailClient(
            sp.GetRequiredService<HttpClient>(),
            jolpicaGate,
            sp.GetRequiredService<SqlitePayloadCache>(),
            sp.GetRequiredService<TimeProvider>(),
            sp.GetService<JolpicaSnapshotClient>()));
        builder.Services.AddSingleton(sp => new OpenF1RaceDetailSource(
            sp.GetService<SqlitePayloadCache>(),
            sp.GetRequiredService<TimeProvider>()));
        builder.Services.AddSingleton(_ => RaceArchiveDetails.LoadBundled() ?? RaceArchiveDetails.Empty);
        builder.Services.AddTransient<RaceDetailViewModel>();
        builder.Services.AddTransient<RaceDetailPage>();
        builder.Services.AddTransient<StandingsViewModel>();
        builder.Services.AddTransient<StandingsPage>();
        builder.Services.AddTransient<WhatIfViewModel>();
        builder.Services.AddTransient<WhatIfPage>();
        builder.Services.AddTransient<DriverCareerViewModel>();
        builder.Services.AddTransient<DriverCareerPage>();
        builder.Services.AddTransient<TeamCareerViewModel>();
        builder.Services.AddTransient<TeamCareerPage>();
        builder.Services.AddSingleton(sp => new JolpicaSeasonPitStopsClient(
            sp.GetRequiredService<HttpClient>(),
            jolpicaGate));
        builder.Services.AddSingleton(sp => new SeasonPitStopsService(
            sp.GetRequiredService<JolpicaSeasonPitStopsClient>(),
            sp.GetRequiredService<JolpicaLapTimesClient>(),
            sp.GetRequiredService<IRaceCalendarStore>(),
            sp.GetRequiredService<SqliteFactsCache>(),
            sp.GetRequiredService<TimeProvider>()));
        builder.Services.AddTransient<PitStopLeadersViewModel>();
        builder.Services.AddTransient<PitStopLeadersPage>();
        builder.Services.AddTransient<RegulationsViewModel>();
        builder.Services.AddTransient<RegulationsPage>();
        builder.Services.AddTransient<CircuitRecordViewModel>();
        builder.Services.AddTransient<CircuitRecordPage>();
        builder.Services.AddTransient<CircuitLocationMapViewModel>();
        builder.Services.AddTransient<CircuitLocationMapPage>();
        builder.Services.AddSingleton<MorePage>();
        // Commons asks clients to be conservative: its own bucket, two at a time, not the F1 providers' gates.
        var commonsGate = RequestGate.ForRequestsPerMinute(30, TimeProvider.System, burst: 2);
        builder.Services.AddSingleton(sp => new WikimediaImageClient(
            sp.GetRequiredService<HttpClient>(),
            commonsGate,
            sp.GetRequiredService<TimeProvider>()));
        builder.Services.AddSingleton(_ => new SqliteMediaCache(databasePath));
        builder.Services.AddSingleton<PaddockViewModel>();
        builder.Services.AddSingleton<PaddockPage>();



        // File logging first: an exception the user sees on screen must leave a trace behind. The DSN comes from the
        // build (a secret in CI), so a build without one reports nothing at all; the predicate reads the user's toggle
        // at crash time rather than now.
        var sentryDsn = BuildMetadata.Read("SentryDsn", typeof(MauiProgram).Assembly);
        var preferences = new AppSettings();
        builder.Logging.AddProvider(
            Diagnostics.Initialize(AppDataDirectory.Current, sentryDsn, () => preferences.SendCrashReports));

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
