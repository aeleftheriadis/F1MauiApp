namespace F1App.Theme;

/// <summary>Card surfaces, so every screen raises content the same way.</summary>
public static class Surfaces
{
    /// <summary>Wraps content in a raised, rounded card with the platform's own shadow.</summary>
    public static Border Card(View content, Thickness margin)
    {
        ArgumentNullException.ThrowIfNull(content);

        return new Border
        {
            Content = content,
            Margin = margin,
            Padding = new Thickness(Tokens.Space3, Tokens.Space2),
            BackgroundColor = Themes.Current.Surface,
            Stroke = Themes.Current.Border,
            StrokeThickness = 1,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle
            {
                CornerRadius = Tokens.RadiusCard,
            },
            Shadow = new Shadow { Opacity = 0f },
        };
    }

    /// <summary>
    /// An input inside the app's own surface, instead of the platform's underlined box.
    /// </summary>
    /// <param name="input">The entry, editor or picker.</param>
    /// <param name="height">Minimum height for a picker, or the explicit height of another field.</param>
    /// <remarks>
    /// The underline is removed once, platform-side (see <c>Platforms/Android/FlatFields</c>). Without this wrapper a
    /// flattened field has no edge at all and reads as loose text — which is exactly how the report form looked the
    /// first time it was tried.
    /// </remarks>
    public static Border Field(View input, double height)
    {
        ArgumentNullException.ThrowIfNull(input);

        if (input is Picker picker)
        {
            picker.TextColor = Themes.Current.TextPrimary;
            picker.TitleColor = Themes.Current.TextSecondary;
        }

        return new Border
        {
            Content = input,
            HeightRequest = input is Picker ? -1 : height,
            MinimumHeightRequest = height,
            BackgroundColor = Themes.Current.Surface,
            Stroke = Themes.Current.Border,
            StrokeThickness = 1,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle
            {
                CornerRadius = Tokens.RadiusCard,
            },
        };
    }

    /// <summary>
    /// A list row as the platform draws it: full width, no corner radius, no shadow, a hairline
    /// separator underneath and a 44 pt minimum height.
    /// </summary>
    /// <remarks>
    /// Cards are for content that is genuinely a group. A list of cards is a web pattern: it reads as
    /// boxes floating on a background rather than as a list, which is why the same data in a native app
    /// is flat rows on the surface colour.
    /// </remarks>
    public static View Row(View content, Thickness margin)
    {
        ArgumentNullException.ThrowIfNull(content);

        var padded = new Border
        {
            Content = content,
            Margin = margin,
            Padding = new Thickness(Tokens.Space4, Tokens.Space2),
            BackgroundColor = Themes.Current.Background,
            StrokeThickness = 0,
        };

        var separator = new BoxView
        {
            HeightRequest = 1,
            Color = Themes.Current.Border,
            Margin = new Thickness(Tokens.Space4, 0, 0, 0),
        };

        return new VerticalStackLayout
        {
            Spacing = 0,
            MinimumHeightRequest = Tokens.MinTouchTarget,
            Children = { padded, separator },
        };
    }

    /// <summary>Shows static loading feedback in an empty data region.</summary>
    public static View LoadingPlaceholder(object source, string busyPath, string loadingText, string automationId, string? statusPath = null)
    {
        ArgumentNullException.ThrowIfNull(source);

        var label = Text(loadingText, Tokens.FontBody, Themes.Current.TextSecondary);
        label.AutomationId = automationId;
        label.LineBreakMode = LineBreakMode.WordWrap;
        AutomationProperties.SetIsInAccessibleTree(label, true);
        if (statusPath is not null)
        {
            label.SetBinding(Label.TextProperty, statusPath);
        }

        var bars = new Grid
        {
            RowDefinitions = { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Auto) },
            ColumnDefinitions = { new ColumnDefinition(new GridLength(2, GridUnitType.Star)), new ColumnDefinition(GridLength.Star) },
            RowSpacing = Tokens.Space2,
            InputTransparent = true,
        };
        bars.SetValue(AutomationProperties.ExcludedWithChildrenProperty, true);
        var longBar = Bar();
        bars.Add(longBar);
        bars.SetColumnSpan(longBar, 2);
        bars.Add(Bar(), 0, 1);

        var placeholder = Card(new VerticalStackLayout
        {
            Spacing = Tokens.Space2,
            Children = { label, bars },
        }, new Thickness(Tokens.Space4, Tokens.Space2));
        placeholder.VerticalOptions = LayoutOptions.Start;
        placeholder.BindingContext = source;
        placeholder.SetBinding(VisualElement.IsVisibleProperty, busyPath);
        return placeholder;

        static BoxView Bar() => new()
        {
            HeightRequest = Tokens.Space2,
            CornerRadius = Tokens.RadiusSmall,
            Color = Themes.Current.Border,
        };
    }

    /// <summary>
    /// The status row every screen ends with: a spinner while work is running, the sentence either way.
    /// </summary>
    /// <remarks>
    /// A load that shows nothing but text looks frozen. The spinner is the platform's own progress affordance
    /// and it is tied to the view model's <c>IsBusy</c>, so a screen cannot report "loading" without showing it.
    /// </remarks>
    public static View StatusBar(object source, string statusPath, string busyPath, bool wrap = false, RefreshView? pullToRefresh = null)
    {
        ArgumentNullException.ThrowIfNull(source);

        var spinner = new ActivityIndicator
        {
            Color = Themes.Current.TextSecondary,
            WidthRequest = 16,
            HeightRequest = 16,
            VerticalOptions = LayoutOptions.Center,
            IsRunning = false,
            BindingContext = source,
        };
        spinner.SetBinding(ActivityIndicator.IsRunningProperty, busyPath);
        spinner.SetBinding(VisualElement.IsVisibleProperty, busyPath);
        if (pullToRefresh is not null)
        {
            spinner.Triggers.Add(new DataTrigger(typeof(ActivityIndicator))
            {
                Binding = new Binding(nameof(RefreshView.IsRefreshing), source: pullToRefresh),
                Value = true,
                Setters =
                {
                    new Setter { Property = VisualElement.IsVisibleProperty, Value = false },
                    new Setter { Property = ActivityIndicator.IsRunningProperty, Value = false },
                },
            });
        }

        var label = Mono(string.Empty, Tokens.FontCaption, Themes.Current.TextSecondary);
        label.SetBinding(Label.TextProperty, statusPath);
        label.VerticalTextAlignment = TextAlignment.Center;

        if (wrap)
        {
            label.LineBreakMode = LineBreakMode.WordWrap;
            var grid = new Grid
            {
                ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) },
                Padding = new Thickness(Tokens.Space4, Tokens.Space2),
                BindingContext = source,
            };
            spinner.Margin = new Thickness(0, 0, Tokens.Space2, 0);
            grid.Add(spinner, 0, 0);
            grid.Add(label, 1, 0);
            return grid;
        }

        var row = new HorizontalStackLayout
        {
            Spacing = Tokens.Space2,
            Padding = new Thickness(Tokens.Space4, Tokens.Space2),
            Children = { spinner, label },
            BindingContext = source,
        };

        return row;
    }

    /// <summary>Links to the source and licence for Jolpica data presented by this app.</summary>
    public static View JolpicaCredit()
    {
        var links = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star) },
            ColumnSpacing = Tokens.Space1,
        };
        links.Add(CreditButton("Data: Jolpica-F1", "https://github.com/jolpica/jolpica-f1"), 0, 0);
        links.Add(CreditButton("CC BY-NC-SA 4.0", "https://creativecommons.org/licenses/by-nc-sa/4.0/"), 1, 0);
        return links;

        static Button CreditButton(string text, string url)
        {
            var button = new Button
            {
                Text = text,
                TextColor = Themes.Current.TextPrimary,
                BackgroundColor = Themes.Current.SurfaceRaised,
                MinimumHeightRequest = Tokens.MinTouchTarget,
                Padding = new Thickness(Tokens.Space1),
                FontSize = Tokens.FontCaption,
            };
            SemanticProperties.SetHint(button, "Opens in your browser");
            button.Clicked += async (_, _) =>
            {
                try
                {
                    await Launcher.OpenAsync(new Uri(url));
                }
                catch (Exception exception)
                {
                    F1App.Services.Diagnostics.Write("PAGE", exception, "Jolpica attribution link");
                }
            };
            return button;
        }
    }

    /// <summary>Links to the source and licence for bundled F1DB data presented by this app.</summary>
    public static View F1DbCredit()
    {
        var links = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star) },
            ColumnSpacing = Tokens.Space1,
        };
        links.Add(CreditButton("Data: F1DB", "https://github.com/f1db/f1db"), 0, 0);
        links.Add(CreditButton("CC BY 4.0", "https://creativecommons.org/licenses/by/4.0/"), 1, 0);
        return links;

        static Button CreditButton(string text, string url)
        {
            var button = new Button
            {
                Text = text,
                TextColor = Themes.Current.TextPrimary,
                BackgroundColor = Themes.Current.SurfaceRaised,
                MinimumHeightRequest = Tokens.MinTouchTarget,
                Padding = new Thickness(Tokens.Space1),
                FontSize = Tokens.FontCaption,
            };
            SemanticProperties.SetHint(button, "Opens in your browser");
            button.Clicked += async (_, _) =>
            {
                try
                {
                    await Launcher.OpenAsync(new Uri(url));
                }
                catch (Exception exception)
                {
                    F1App.Services.Diagnostics.Write("PAGE", exception, "F1DB attribution link");
                }
            };
            return button;
        }
    }

    /// <summary>
    /// Detaches controls that outlive a page rebuild.
    /// </summary>
    /// <remarks>
    /// Every page rebuilds its content when the palette changes, but controls created once in the constructor
    /// still belong to the previous tree. Re-adding them corrupts the native visual tree: on WinUI it throws
    /// <c>COMException 0x800F1000</c> from <c>LayoutHandler.SetVirtualView</c>, and on the paths that do not
    /// catch it the process dies with no managed trace. Detach before every rebuild.
    /// </remarks>
    public static void Detach(params View?[] views)
    {
        foreach (var view in views)
        {
            if (view?.Parent is Layout parent)
            {
                parent.Remove(view);
            }
            else if (view?.Parent is Border border && ReferenceEquals(border.Content, view))
            {
                border.Content = null;
            }
        }
    }

    /// <summary>Prose label in the display family: bold is the heading weight, regular is body.</summary>
    /// <remarks>
    /// One change here re-skins every screen's prose, which is the point of routing type through a single
    /// helper. Numerals keep <see cref="Mono"/> so timing columns still align.
    /// </remarks>
    public static Label Text(string text, double size, Color colour, bool bold = false) => new()
    {
        Text = text,
        FontFamily = bold ? Tokens.DisplayFont : Tokens.BodyFont,
        FontSize = size,
        FontAttributes = bold ? FontAttributes.Bold : FontAttributes.None,
        TextColor = colour,
    };

    /// <summary>
    /// One sentence under a screen's heading: what this screen is, and what it follows.
    /// </summary>
    /// <remarks>
    /// Every destination gets one, because the app's headings are nouns a newcomer cannot resolve - "Pit wall",
    /// "Facts", "Archive" - and a screen that shows data without saying what the data is makes the reader reverse-engineer
    /// the app. It is body type at the caption size and secondary colour: present, never competing with the data.
    /// </remarks>
    public static Label PageIntro(string text) => new()
    {
        Text = text,
        FontFamily = Tokens.BodyFont,
        FontSize = Tokens.FontCaption,
        TextColor = Themes.Current.TextSecondary,
        LineBreakMode = LineBreakMode.WordWrap,
    };

    /// <summary>Numeric label in the platform's monospaced face, so columns line up.</summary>
    public static Label Mono(string text, double size, Color colour, bool bold = false) => new()
    {
        Text = text,
        FontSize = size,
        FontFamily = Tokens.MonoFont,
        FontAttributes = bold ? FontAttributes.Bold : FontAttributes.None,
        TextColor = colour,
    };
}
