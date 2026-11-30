using System.Text;
using F1App.Telemetry.Diagnostics;
// No `using Sentry;` here on purpose: Sentry.targets injects a global using for it, and adding one back is an IDE0005.
using Microsoft.Extensions.Logging;

namespace F1App.Services;

/// <summary>
/// Writes everything the app logs to a file, including crashes, and forwards unhandled exceptions to Sentry when the
/// build carries a DSN.
/// </summary>
/// <remarks>
/// The debug logger only reaches the debugger, which means an exception a user sees on screen leaves no
/// trace once the window is closed. This provider appends to <c>logs/app.log</c> in app data, and the
/// global handlers below capture unhandled exceptions from the app domain and from unobserved tasks.
///
/// Sentry is <b>opt-in per build</b> (ADR-028): with no <c>SentryDsn</c> baked in, and with the Settings toggle off,
/// nothing leaves the device and only the file is written. Forwarding happens here rather than through a second set of
/// platform hooks so that one place decides what a crash is, and so the file log stays the source of truth a user can
/// read and attach to an issue themselves (ADR-027).
/// </remarks>
public static class Diagnostics
{
    private static readonly Lock Gate = new();
    private static string? _logPath;
    private static Func<bool>? _mayReport;

    /// <summary>Full path of the log file, once <see cref="Initialize"/> has run.</summary>
    public static string? LogPath => _logPath;

    /// <summary>Whether this build can report to Sentry at all — the DSN was present and the SDK accepted it.</summary>
    public static bool SentryConfigured { get; private set; }

    /// <summary>Starts file logging and installs the crash handlers. Call once, early.</summary>
    /// <param name="directory">Directory for the log file.</param>
    /// <param name="sentryDsn">The build's DSN, or <c>null</c> for a build that reports nothing.</param>
    /// <param name="mayReport">Reads the user's toggle at crash time, not at start time.</param>
    /// <returns>A logger provider to register with the app's logging pipeline.</returns>
    public static ILoggerProvider Initialize(string directory, string? sentryDsn = null, Func<bool>? mayReport = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);

        var logs = Path.Combine(directory, "logs");
        Directory.CreateDirectory(logs);
        _logPath = Path.Combine(logs, "app.log");
        _mayReport = mayReport;

        StartSentry(sentryDsn);

        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            Write("CRASH", args.ExceptionObject as Exception ?? new Exception(args.ExceptionObject?.ToString() ?? "unknown"));

#if ANDROID
        // Android raises this for an exception on the main looper, and it is NOT the same path as the AppDomain hook
        // above: a crash inside a UI event handler reached this raiser while app.log stayed empty, which is exactly how
        // the theme-switch crash of 2026-11-29 became unreproducible anywhere except the phone it happened on.
        Android.Runtime.AndroidEnvironment.UnhandledExceptionRaiser += (_, args) =>
        {
            // Logcat as well as the file: app.log sits in the app's private directory, which a Release install does
            // not let anyone read, so a crash reported from a phone left nothing anyone could diagnose. The logcat line
            // carries the managed exception and its inner exception, which is what a JavaProxyThrowable hides.
            Android.Util.Log.Error("F1APP-CRASH", args.Exception?.ToString() ?? "unknown");
            Write("CRASH", args.Exception, "android main thread");
        };
#endif

        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            Write("UNOBSERVED", args.Exception);
            args.SetObserved();
        };

        Write("INFO", null, $"diagnostics started · sentry {(SentryConfigured ? "on" : "off")}");
        return new FileLoggerProvider(_logPath);
    }

    /// <summary>
    /// Initialises the SDK when a DSN exists. A bad DSN, a missing network or a broken SDK is not a reason for the app to
    /// fail, so every failure path here ends with file logging only.
    /// </summary>
    private static void StartSentry(string? dsn)
    {
        if (string.IsNullOrWhiteSpace(dsn))
        {
            return;
        }

        try
        {
            SentrySdk.Init(options =>
            {
                options.Dsn = dsn;
                options.SendDefaultPii = false;
                options.AutoSessionTracking = false;
                options.AttachStacktrace = true;
                options.Release = $"f1-companion@{AppInfo.Current.VersionString}";
                options.Environment = AppInfo.Current.BuildString;
                options.SetBeforeSend(ScrubPaths);
            });

            SentryConfigured = SentrySdk.IsEnabled;
        }
        catch (Exception)
        {
            SentryConfigured = false;
        }
    }

    /// <summary>
    /// Removes the user's home directory from every stack frame before the event leaves the process, and drops the
    /// machine name. Sentry's own "before send" hook is the only client-side place a frame can still be edited; after
    /// this the event is already queued for the wire.
    /// </summary>
    /// <remarks>
    /// A native Android crash is a second payload shape, and it carries no home directory: its frames name the file as
    /// <c>debug_meta.images[].code_file</c>, either <c>/data/app/~~…/&lt;package&gt;-…/lib/arm64/libmonosgen-2.0.so</c>
    /// or <c>/data/user/0/&lt;package&gt;/…</c>, where the random segments are per install and the rest is the package.
    /// That names the app, never an account. Two consequences: <see cref="CrashDigest.Scrub"/>'s three home-path rules
    /// match none of it, so nothing is removed; and an event from the embedded Android SDK only reaches this hook at
    /// all when <c>Native.EnableBeforeSend</c> is turned on, which it is not (off by default).
    /// docs/research/2026-11-29-native-frames.md holds the per-field decision, CrashDigestTests the fixture.
    /// </remarks>
    private static SentryEvent ScrubPaths(SentryEvent sentryEvent)
    {
        sentryEvent.ServerName = null;

        if (sentryEvent.SentryExceptions is { } exceptions)
        {
            foreach (var exception in exceptions)
            {
                if (exception.Stacktrace?.Frames is not { } frames)
                {
                    continue;
                }

                foreach (var frame in frames)
                {
                    if (frame.FileName is { Length: > 0 } file)
                    {
                        frame.FileName = CrashDigest.Scrub(file);
                    }
                }
            }
        }

        return sentryEvent;
    }

    /// <summary>Appends one entry. Safe to call from any thread.</summary>
    public static void Write(string level, Exception? exception, string? message = null)
    {
        if (_logPath is null)
        {
            return;
        }

        var builder = new StringBuilder()
            .Append(DateTimeOffset.UtcNow.ToString("O", System.Globalization.CultureInfo.InvariantCulture))
            .Append(' ')
            .Append(level)
            .Append(' ');

        if (message is not null)
        {
            builder.AppendLine(message);
        }

        if (exception is not null)
        {
            builder.AppendLine(exception.ToString());
        }

        lock (Gate)
        {
            try
            {
                File.AppendAllText(_logPath, builder.ToString());
            }
            catch (IOException)
            {
                // Logging must never be the reason the app fails.
            }
            catch (UnauthorizedAccessException)
            {
            }
        }

        Forward(level, exception);
    }

    /// <summary>
    /// Sends a crash to Sentry when this build has a DSN and the user has left the toggle on.
    /// </summary>
    /// <remarks>
    /// The file write happens first, so the trace is on disk even if the network hangs. An unhandled exception is
    /// usually the last thing that happens to the process, so the queue is flushed here — a captured event that never
    /// leaves the buffer is worse than no event, because the dashboard stays empty while the user believes it sent
    /// something.
    /// </remarks>
    private static void Forward(string level, Exception? exception)
    {
        if (!SentryConfigured || exception is null || level is not ("CRASH" or "UNOBSERVED"))
        {
            return;
        }

        try
        {
            if (_mayReport?.Invoke() == false)
            {
                return;
            }

            SentrySdk.CaptureException(exception);
            SentrySdk.Flush(TimeSpan.FromSeconds(2));
        }
        catch (Exception)
        {
            // Reporting must never be the reason the app fails.
        }
    }

    private sealed class FileLoggerProvider(string path) : ILoggerProvider
    {
        public ILogger CreateLogger(string categoryName) => new FileLogger(path, categoryName);

        public void Dispose()
        {
        }

        private sealed class FileLogger(string path, string category) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state)
                where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Information;

            public void Log<TState>(
                LogLevel logLevel,
                EventId eventId,
                TState state,
                Exception? exception,
                Func<TState, Exception?, string> formatter)
            {
                if (!IsEnabled(logLevel))
                {
                    return;
                }

                var message = $"{category}: {formatter(state, exception)}";
                var entry = $"{DateTimeOffset.UtcNow:O} {logLevel.ToString().ToUpperInvariant()} {message}\n";

                lock (Gate)
                {
                    try
                    {
                        File.AppendAllText(path, exception is null ? entry : entry + exception + Environment.NewLine);
                    }
                    catch (IOException)
                    {
                    }
                    catch (UnauthorizedAccessException)
                    {
                    }
                }
            }
        }
    }
}
