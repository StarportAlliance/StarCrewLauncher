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

    private readonly FrameworkElement _root;
    private readonly ThemeSettings _themeSettings;
    private readonly HighContrastWatcher _highContrast;
    private readonly Dictionary<string, Windows.UI.Color> _defaultLightAccents;
    private readonly Dictionary<string, Windows.UI.Color> _defaultDarkAccents;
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
        _defaultLightAccents = CaptureDefaultAccents("Light");
        _defaultDarkAccents = CaptureDefaultAccents("Dark");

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
        _highContrast.Changed += OnHighContrastChanged;
    }

    internal void Apply()
    {
        ApplyTheme(_themeSettings.Theme);
        ApplyDisplayFont();
        ApplyAccentColors(refreshThemeResources: false);
        RefreshThemeResources();
    }

    internal void Detach()
    {
        _themeSettings.ThemeChanged -= OnThemeChanged;
        _themeSettings.AccentColorsChanged -= OnAccentColorsChanged;
        _themeSettings.DisplayFontChanged -= OnDisplayFontChanged;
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

    private void OnHighContrastChanged(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        ApplyAccentColors(refreshThemeResources: true);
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

    private static Dictionary<string, Windows.UI.Color> CaptureDefaultAccents(string themeKey)
    {
        Dictionary<string, Windows.UI.Color> defaults = new(StringComparer.Ordinal);
        if (
            Application.Current.Resources.ThemeDictionaries.TryGetValue(
                themeKey,
                out object? dictionaryObject
            ) && dictionaryObject is ResourceDictionary themeDictionary
        )
        {
            foreach (string key in AccentResourceKeys)
            {
                if (
                    themeDictionary.TryGetValue(key, out object? value)
                    && value is Windows.UI.Color color
                )
                {
                    defaults[key] = color;
                }
            }
        }

        return defaults;
    }

    private void ApplyAccentColors(bool refreshThemeResources)
    {
        ResourceDictionary resources = Application.Current.Resources;
        foreach (string key in AccentResourceKeys)
        {
            resources.Remove(key);
        }

        WriteAccentColors(
            "Light",
            _highContrast.IsEnabled ? null : _themeSettings.LightAccentColor,
            _defaultLightAccents
        );
        WriteAccentColors(
            "Dark",
            _highContrast.IsEnabled ? null : _themeSettings.DarkAccentColor,
            _defaultDarkAccents
        );

        if (refreshThemeResources)
        {
            QueueAccentRefresh();
        }
    }

    private static void WriteAccentColors(
        string themeKey,
        string? custom,
        IReadOnlyDictionary<string, Windows.UI.Color> defaults
    )
    {
        if (
            !Application.Current.Resources.ThemeDictionaries.TryGetValue(
                themeKey,
                out object? dictionaryObject
            ) || dictionaryObject is not ResourceDictionary themeDictionary
        )
        {
            return;
        }

        if (custom is null)
        {
            foreach ((string key, Windows.UI.Color color) in defaults)
            {
                themeDictionary[key] = color;
            }

            return;
        }

        AccentShades shades = AccentPalette.Derive(custom);
        themeDictionary["SystemAccentColor"] = ToColor(shades.Base);
        themeDictionary["SystemAccentColorLight1"] = ToColor(shades.Light1);
        themeDictionary["SystemAccentColorLight2"] = ToColor(shades.Light2);
        themeDictionary["SystemAccentColorLight3"] = ToColor(shades.Light3);
        themeDictionary["SystemAccentColorDark1"] = ToColor(shades.Dark1);
        themeDictionary["SystemAccentColorDark2"] = ToColor(shades.Dark2);
        themeDictionary["SystemAccentColorDark3"] = ToColor(shades.Dark3);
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
        _root.RequestedTheme =
            _root.ActualTheme == ElementTheme.Light ? ElementTheme.Dark : ElementTheme.Light;
        _root.RequestedTheme = requested;
    }

    private static Windows.UI.Color ToColor(AccentRgb rgb) =>
        Windows.UI.Color.FromArgb(255, rgb.R, rgb.G, rgb.B);
}
