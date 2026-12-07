using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using StarportAlliance.StarCrewLauncher.Features.Appearance;
using StarportAlliance.StarCrewLauncher.Shared.Theme;

namespace StarportAlliance.StarCrewLauncher.Shell;

internal sealed class ThemeApplier
{
    private static readonly string[] AccentResourceKeys =
    [
        "SystemAccentColor",
        "SystemAccentColorLight1",
        "SystemAccentColorLight2",
        "SystemAccentColorLight3",
        "SystemAccentColorDark1",
        "SystemAccentColorDark2",
        "SystemAccentColorDark3",
    ];

    private static readonly (
        string Key,
        double DefaultSize,
        double OptimizedSize
    )[] FontSizeResources =
    [
        ("AppCaptionFontSize", 12, 13),
        ("AppBodyFontSize", 14, 15),
        ("AppSubtitleFontSize", 20, 21),
        ("AppTitleFontSize", 28, 30),
        ("ControlContentThemeFontSize", 14, 15),
        ("SettingsCardDescriptionFontSize", 12, 13),
    ];

    private readonly FrameworkElement _root;
    private readonly ThemeSettings _themeSettings;
    private readonly HighContrastWatcher _highContrast;
    private bool _refreshingAccent;
    private bool _accentRefreshPending;

    internal ThemeApplier(
        FrameworkElement root,
        ThemeSettings themeSettings,
        SystemFontCatalog fontCatalog,
        HighContrastWatcher highContrast
    )
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(themeSettings);
        ArgumentNullException.ThrowIfNull(fontCatalog);
        ArgumentNullException.ThrowIfNull(highContrast);
        _root = root;
        _themeSettings = themeSettings;
        _highContrast = highContrast;

        if (
            themeSettings.DisplayFont is { } displayFont
            && !fontCatalog
                .GetFonts()
                .Any(font =>
                    string.Equals(font.FamilyName, displayFont, StringComparison.OrdinalIgnoreCase)
                )
        )
        {
            themeSettings.DisplayFont = null;
        }

        _themeSettings.ThemeChanged += OnThemeChanged;
        _themeSettings.AccentColorsChanged += OnAccentColorsChanged;
        _themeSettings.DisplayFontChanged += OnDisplayFontChanged;
        _themeSettings.OptimizeHighDpiTextChanged += OnOptimizeHighDpiTextChanged;
        _root.ActualThemeChanged += OnActualThemeChanged;
        _highContrast.Changed += OnHighContrastChanged;
    }

    internal void Apply()
    {
        ApplyTheme(_themeSettings.Theme);
        ApplyTextSizes();
        ApplyDisplayFont();
        ApplyAccentColors(refreshThemeResources: false);
        RefreshThemeResources();
    }

    internal void Detach()
    {
        _themeSettings.ThemeChanged -= OnThemeChanged;
        _themeSettings.AccentColorsChanged -= OnAccentColorsChanged;
        _themeSettings.DisplayFontChanged -= OnDisplayFontChanged;
        _themeSettings.OptimizeHighDpiTextChanged -= OnOptimizeHighDpiTextChanged;
        _root.ActualThemeChanged -= OnActualThemeChanged;
        _highContrast.Changed -= OnHighContrastChanged;
    }

    private void OnThemeChanged(object? sender, AppTheme theme)
    {
        _ = sender;
        ApplyTheme(theme);
        ApplyAccentColors(refreshThemeResources: true);
    }

    private void OnAccentColorsChanged(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        ApplyAccentColors(refreshThemeResources: true);
    }

    private void OnDisplayFontChanged(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        ApplyDisplayFont();
        RefreshThemeResources();
    }

    private void OnOptimizeHighDpiTextChanged(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        ApplyTextSizes();
        RefreshThemeResources();
    }

    private void OnActualThemeChanged(FrameworkElement sender, object args)
    {
        _ = sender;
        _ = args;
        if (_refreshingAccent)
        {
            return;
        }

        ApplyAccentColors(refreshThemeResources: false);
    }

    private void OnHighContrastChanged(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        ApplyAccentColors(refreshThemeResources: false);
    }

    private void ApplyTheme(AppTheme theme)
    {
        _root.RequestedTheme = theme switch
        {
            AppTheme.Light => ElementTheme.Light,
            AppTheme.Dark => ElementTheme.Dark,
            _ => ElementTheme.Default,
        };
    }

    private void ApplyTextSizes()
    {
        bool optimize = _themeSettings.OptimizeHighDpiText;
        foreach ((string key, double defaultSize, double optimizedSize) in FontSizeResources)
        {
            Application.Current.Resources[key] = optimize ? optimizedSize : defaultSize;
        }
    }

    private void ApplyDisplayFont()
    {
        string? name = _themeSettings.DisplayFont;
        FontFamily family = name is null ? FontFamily.XamlAutoFontFamily : new FontFamily(name);
        Application.Current.Resources["AppDisplayFontFamily"] = family;
        if (name is null)
        {
            Application.Current.Resources.Remove("ContentControlThemeFontFamily");
        }
        else
        {
            Application.Current.Resources["ContentControlThemeFontFamily"] = family;
        }

        ApplyFontToTree(_root, family);
    }

    private static void ApplyFontToTree(DependencyObject node, FontFamily family)
    {
        if (node is IconElement)
        {
            return;
        }

        switch (node)
        {
            case TextBlock textBlock:
                if (!IsIconFont(textBlock.FontFamily))
                {
                    textBlock.FontFamily = family;
                }

                break;
            case Control control:
                if (!IsIconFont(control.FontFamily))
                {
                    control.FontFamily = family;
                }

                break;
            case ContentPresenter presenter:
                if (!IsIconFont(presenter.FontFamily))
                {
                    presenter.FontFamily = family;
                }

                break;
            case RichTextBlock richTextBlock:
                if (!IsIconFont(richTextBlock.FontFamily))
                {
                    richTextBlock.FontFamily = family;
                }

                break;
        }

        int count = VisualTreeHelper.GetChildrenCount(node);
        for (int index = 0; index < count; index++)
        {
            ApplyFontToTree(VisualTreeHelper.GetChild(node, index), family);
        }
    }

    private static bool IsIconFont(FontFamily? fontFamily) =>
        fontFamily?.Source is { } source
        && (
            source.Contains("Segoe Fluent Icons", StringComparison.OrdinalIgnoreCase)
            || source.Contains("Segoe MDL2 Assets", StringComparison.OrdinalIgnoreCase)
        );

    private void ApplyAccentColors(bool refreshThemeResources)
    {
        ResourceDictionary resources = Application.Current.Resources;
        string? custom = null;
        if (!_highContrast.IsEnabled)
        {
            custom =
                _root.ActualTheme == ElementTheme.Dark
                    ? _themeSettings.DarkAccentColor
                    : _themeSettings.LightAccentColor;
        }

        if (_highContrast.IsEnabled)
        {
            foreach (string key in AccentResourceKeys)
            {
                resources.Remove(key);
            }
        }
        else if (custom is null)
        {
            resources.ThemeDictionaries.TryGetValue(
                _root.ActualTheme == ElementTheme.Dark ? "Dark" : "Light",
                out object? themeDictionary
            );
            ResourceDictionary? defaults = themeDictionary as ResourceDictionary;
            foreach (string key in AccentResourceKeys)
            {
                if (defaults is not null && defaults.TryGetValue(key, out object? color))
                {
                    resources[key] = color;
                }
                else
                {
                    resources.Remove(key);
                }
            }
        }
        else
        {
            AccentShades shades = AccentPalette.Derive(custom);
            resources["SystemAccentColor"] = ToColor(shades.Base);
            resources["SystemAccentColorLight1"] = ToColor(shades.Light1);
            resources["SystemAccentColorLight2"] = ToColor(shades.Light2);
            resources["SystemAccentColorLight3"] = ToColor(shades.Light3);
            resources["SystemAccentColorDark1"] = ToColor(shades.Dark1);
            resources["SystemAccentColorDark2"] = ToColor(shades.Dark2);
            resources["SystemAccentColorDark3"] = ToColor(shades.Dark3);
        }

        if (refreshThemeResources)
        {
            QueueAccentRefresh();
        }
    }

    private void QueueAccentRefresh()
    {
        if (_accentRefreshPending)
        {
            return;
        }

        _accentRefreshPending = true;
        _root.DispatcherQueue.TryEnqueue(() =>
        {
            _accentRefreshPending = false;
            RefreshThemeResources();
        });
    }

    private void RefreshThemeResources()
    {
        ElementTheme requested = _root.RequestedTheme;
        _refreshingAccent = true;
        try
        {
            _root.RequestedTheme =
                requested == ElementTheme.Light ? ElementTheme.Dark : ElementTheme.Light;
            _root.RequestedTheme = requested;
        }
        finally
        {
            _refreshingAccent = false;
        }
    }

    private static Windows.UI.Color ToColor(AccentRgb rgb) =>
        Windows.UI.Color.FromArgb(255, rgb.R, rgb.G, rgb.B);
}
