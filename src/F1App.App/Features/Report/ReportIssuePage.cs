using F1App.Services;
using F1App.Telemetry.Diagnostics;
using F1App.Theme;

namespace F1App.Features.Report;

/// <summary>
/// Writes a bug report or an enhancement request into a GitHub issue, with the user's own browser doing the filing.
/// </summary>
/// <remarks>
/// There is no crash-reporting service behind this screen, deliberately (ADR-001, ADR-027): every such service needs an
/// account and a project credential embedded in the app, and a sideloaded build cannot keep a secret. So the app keeps
/// its trace on the device, shows the exact excerpt it would contribute, and opens a prefilled
/// <c>github.com/.../issues/new</c> URL only when the user presses the button - their browser, their GitHub account.
///
/// Nothing on this page is async except the two taps: the log is read once, on construction, because a crash log that
/// grows while being read would produce an excerpt that never existed.
/// </remarks>
public sealed class ReportIssuePage : ContentPage
{
    private readonly Entry _title;
    private readonly Editor _details;
    private readonly Switch _attach;
    private readonly Label _status;
    private readonly Button _bug;
    private readonly Button _enhancement;
    private readonly string? _digest;

    private IssueKind _kind = IssueKind.Bug;

    public ReportIssuePage()
    {
        Title = "Report a problem";
        BackgroundColor = Themes.Current.Background;
        SafeAreaEdges = SafeAreaEdges.Container;

        _digest = CrashDigest.FromLog(ReadLogTail());

        _bug = Chip("Bug", IssueKind.Bug);
        _enhancement = Chip("Enhancement", IssueKind.Enhancement);

        _title = new Entry
        {
            AutomationId = "report.title",
            Placeholder = "One line: what went wrong?",
            PlaceholderColor = Themes.Current.TextSecondary,
            TextColor = Themes.Current.TextPrimary,
            BackgroundColor = Colors.Transparent,
            FontSize = Tokens.FontBody,
            VerticalOptions = LayoutOptions.Center,
            Margin = new Thickness(Tokens.Space3, 0),
        };
        SemanticProperties.SetDescription(_title, "Issue title, one line");

        _details = new Editor
        {
            AutomationId = "report.details",
            Placeholder = "What happened, and what did you expect instead?",
            PlaceholderColor = Themes.Current.TextSecondary,
            TextColor = Themes.Current.TextPrimary,
            BackgroundColor = Colors.Transparent,
            FontSize = Tokens.FontBody,
            Margin = new Thickness(Tokens.Space2, Tokens.Space2),
        };
        SemanticProperties.SetDescription(_details, "What happened and what you expected");

        _attach = new Switch
        {
            IsToggled = _digest is not null,
            IsEnabled = _digest is not null,
            OnColor = Themes.Current.Live,
            ThumbColor = Themes.Current.TextPrimary,
            HorizontalOptions = LayoutOptions.End,
            HeightRequest = Tokens.MinTouchTarget,
            WidthRequest = Tokens.MinTouchTarget + 8,
        };
        // The heading beside it labels it, and the second column keeps the two on one line.
        Grid.SetColumn(_attach, 1);
        _attach.AutomationId = "report.attach";
        SemanticProperties.SetDescription(_attach, "Attach the last crash from the app log to the report");

        _status = Surfaces.Mono(string.Empty, Tokens.FontCaption, Themes.Current.TextSecondary);

        _attach.Toggled += (_, _) => UpdatePreview();
        Content = BuildContent();
        Themes.RebuildOnChange(this, BuildContent);
    }

    private View BuildContent()
    {
        Surfaces.Detach(_title, _details, _attach, _status, _bug, _enhancement);
        _title.TextColor = _details.TextColor = _attach.ThumbColor = Themes.Current.TextPrimary;
        _title.PlaceholderColor = _details.PlaceholderColor = _status.TextColor = Themes.Current.TextSecondary;
        ApplyKind();

        var open = new Button
        {
            AutomationId = "report.open",
            Text = "Open on GitHub",
            BackgroundColor = Themes.Current.Live,
            TextColor = Themes.Current.Background,
            HeightRequest = Tokens.MinTouchTarget,
            HorizontalOptions = LayoutOptions.Fill,
        };
        open.Clicked += async (_, _) => await OpenAsync();

        var copy = new Button
        {
            AutomationId = "report.copy",
            Text = "Copy instead",
            BackgroundColor = Themes.Current.SurfaceMuted,
            TextColor = Themes.Current.TextPrimary,
            HeightRequest = Tokens.MinTouchTarget,
            HorizontalOptions = LayoutOptions.Fill,
            Margin = new Thickness(0, Tokens.TouchSpacing, 0, 0),
        };
        copy.Clicked += async (_, _) => await CopyAsync();

        return new ScrollView
        {
            BackgroundColor = Themes.Current.Background,
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(Tokens.Space4),
                Spacing = Tokens.Space3,
                Children =
                {
                    Surfaces.PageIntro(
                        "Builds a crash report from your description and the app's own log, and opens it as a prefilled "
                        + "GitHub issue in your browser; nothing here needs a token."),
                    Surfaces.Text("WHAT KIND", Tokens.FontCaption, Themes.Current.TextSecondary, bold: true),
                    new HorizontalStackLayout
                    {
                        Spacing = Tokens.TouchSpacing,
                        Children = { _bug, _enhancement },
                    },
                    Surfaces.Field(_title, Tokens.MinTouchTarget),
                    Surfaces.Field(_details, 168),
                    new Grid
                    {
                        ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)],
                        Children =
                        {
                            Surfaces.Text("ATTACH THE LAST CRASH", Tokens.FontCaption, Themes.Current.TextSecondary, bold: true),
                            _attach,
                        },
                    },
                    _status,
                    open,
                    copy,
                    new Label
                    {
                        Text = "Nothing is sent from this app: the button opens a prefilled issue in your browser and you "
                            + "submit it. The excerpt above is exactly what goes in it, minus anything that identifies you - "
                            + "paths inside your home directory read %USERPROFILE%. A path such as C:/a/_work/... is the "
                            + "build machine that compiled the app, not your computer.",
                        FontSize = Tokens.FontCaption,
                        TextColor = Themes.Current.TextSecondary,
                    },
                },
            },
        };
    }

    private Button Chip(string text, IssueKind kind)
    {
        var chip = new Button
        {
            AutomationId = $"report.kind.{kind}",
            Text = text,
            HeightRequest = Tokens.MinTouchTarget,
            BackgroundColor = Themes.Current.SurfaceMuted,
            TextColor = Themes.Current.TextPrimary,
            Padding = new Thickness(Tokens.Space4, 0),
        };

        chip.Clicked += (_, _) =>
        {
            _kind = kind;
            ApplyKind();
        };

        return chip;
    }

    /// <summary>The chosen chip is filled; the other is not. One visual state, not two switches to keep in step.</summary>
    private void ApplyKind()
    {
        _bug.BackgroundColor = _kind == IssueKind.Bug ? Themes.Current.Live : Themes.Current.SurfaceMuted;
        _bug.TextColor = _kind == IssueKind.Bug ? Themes.Current.Background : Themes.Current.TextPrimary;
        _enhancement.BackgroundColor = _kind == IssueKind.Enhancement ? Themes.Current.Live : Themes.Current.SurfaceMuted;
        _enhancement.TextColor = _kind == IssueKind.Enhancement ? Themes.Current.Background : Themes.Current.TextPrimary;
        UpdatePreview();
    }

    /// <summary>
    /// Shows what the attachment is, or says there is none. Shown in full rather than summarised: a report the user
    /// cannot read before sending is a report they cannot consent to.
    /// </summary>
    private void UpdatePreview()
    {
        if (_digest is null)
        {
            _status.Text = "No crash recorded in the app log.";
            _status.MaxLines = 1;
            return;
        }

        _status.MaxLines = _attach.IsToggled ? 14 : 1;
        _status.Text = _attach.IsToggled ? _digest : $"{_digest.Length} characters of crash log — not attached.";
    }

    private async Task OpenAsync()
    {
        try
        {
            await Launcher.OpenAsync(BuildUri());
            _status.Text = "Opened in your browser.";
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // No browser, or the platform refused the launch. The report is not lost: copy it instead.
            await CopyAsync();
            _status.Text = "Could not open a browser, so the report was copied to the clipboard.";
        }
    }

    private async Task CopyAsync()
    {
        await Clipboard.Default.SetTextAsync(BuildBody());
        _status.Text = "Report copied — paste it into a new issue.";
    }

    private Uri BuildUri() =>
        IssueReport.BuildUri(_kind, string.IsNullOrWhiteSpace(_title.Text) ? FallbackTitle() : _title.Text, BuildBody());

    private string BuildBody() =>
        IssueReport.BuildBody(
            _details.Text ?? string.Empty,
            Environment(),
            _attach.IsToggled ? _digest : null);

    private string FallbackTitle() =>
        _kind == IssueKind.Bug ? "Bug report" : "Enhancement request";

    private static string Environment() =>
        $"F1 companion {AppInfo.Current.VersionString} · {DeviceInfo.Platform} {DeviceInfo.VersionString}";

    /// <summary>
    /// The tail of the log, not the whole thing: it is append-only and a long session makes it large, while every crash
    /// worth reporting is in the last few kilobytes.
    /// </summary>
    private static string? ReadLogTail(int maxBytes = 128 * 1024)
    {
        var path = Diagnostics.LogPath;
        if (path is null || !File.Exists(path))
        {
            return null;
        }

        try
        {
            // FileStreamOptions rather than the positional overload: .NET 11 added a (string, FileAccess) shape that
            // makes the five-argument call ambiguous.
            using var stream = new FileStream(path, new FileStreamOptions
            {
                Mode = FileMode.Open,
                Access = FileAccess.Read,
                Share = FileShare.ReadWrite,
                BufferSize = 4096,
            });
            if (stream.Length > maxBytes)
            {
                // Seeking into the middle of a UTF-8 sequence is fine: the reader substitutes the broken character.
                stream.Seek(-maxBytes, SeekOrigin.End);
            }

            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }
}
