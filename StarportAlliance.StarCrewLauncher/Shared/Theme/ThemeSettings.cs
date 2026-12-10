namespace StarportAlliance.StarCrewLauncher.Shared.Theme;

internal sealed class ThemeSettings
{
    public const string ThemeKey = "AppTheme";
    public const string LightAccentColorKey = "LightAccentColor";
    public const string DarkAccentColorKey = "DarkAccentColor";
    public const string DisplayFontKey = "DisplayFont";
    public const string OptimizeHighDpiTextKey = "OptimizeHighDpiText";
    public const string BackgroundKey = "BackgroundKind";
    public const string SolidBackgroundColorKey = "SolidBackgroundColor";
    public const string SolidBackgroundFollowsThemeKey = "SolidBackgroundFollowsTheme";
    public const string BackgroundImagePathKey = "BackgroundImagePath";
    public const string BuiltInBackgroundIdKey = "BuiltInBackgroundId";
    public const string UseCustomBackgroundImageKey = "UseCustomBackgroundImage";
    public const string ScrimTintOpacityKey = "ScrimTintOpacity";
    public const string SidebarMaskKey = "SidebarMask";
    public const string SidebarMaskTightToWindowKey = "SidebarMaskTightToWindow";
    public const string SidebarTunedAcrylicKey = "SidebarTunedAcrylic";
    public const string HomeComponentMaskKey = "HomeComponentMask";
    public const string HomeLaunchButtonSizeKey = "HomeLaunchButtonSize";
    public const double DefaultScrimTintOpacity = 0.6;

    private readonly IDictionary<string, object> _store;

    public ThemeSettings(IDictionary<string, object> store)
    {
        ArgumentNullException.ThrowIfNull(store);
        _store = store;
    }

    public event EventHandler<AppTheme>? ThemeChanged;

    public event EventHandler? AccentColorsChanged;

    public event EventHandler? DisplayFontChanged;

    public event EventHandler? OptimizeHighDpiTextChanged;

    public event EventHandler? ScrimTintOpacityChanged;

    public event EventHandler? SidebarMaskChanged;

    public event EventHandler? SidebarMaskTightToWindowChanged;

    public event EventHandler? SidebarTunedAcrylicChanged;

    public AppTheme Theme
    {
        get => Load();
        set
        {
            if (Load() == value)
            {
                return;
            }

            Save(value);
            ThemeChanged?.Invoke(this, value);
        }
    }

    public string? LightAccentColor
    {
        get => LoadAccent(LightAccentColorKey);
        set => SaveAccent(LightAccentColorKey, value);
    }

    public string? DarkAccentColor
    {
        get => LoadAccent(DarkAccentColorKey);
        set => SaveAccent(DarkAccentColorKey, value);
    }

    public string? DisplayFont
    {
        get => LoadDisplayFont();
        set => SaveDisplayFont(value);
    }

    public bool OptimizeHighDpiText
    {
        get => LoadOptimizeHighDpiText();
        set => SaveOptimizeHighDpiText(value);
    }

    public BackgroundKind Background
    {
        get => LoadBackground();
        set => SaveBackground(value);
    }

    public string? SolidBackgroundColor
    {
        get => LoadSolidBackgroundColor();
        set => SaveSolidBackgroundColor(value);
    }

    public bool SolidBackgroundFollowsTheme
    {
        get => LoadSolidBackgroundFollowsTheme();
        set => SaveSolidBackgroundFollowsTheme(value);
    }

    public string? BackgroundImagePath
    {
        get => LoadBackgroundImagePath();
        set => SaveBackgroundImagePath(value);
    }

    public string? BuiltInBackgroundId
    {
        get => LoadBuiltInBackgroundId();
        set => SaveBuiltInBackgroundId(value);
    }

    public bool UseCustomBackgroundImage
    {
        get => LoadUseCustomBackgroundImage();
        set => SaveUseCustomBackgroundImage(value);
    }

    public double ScrimTintOpacity
    {
        get => LoadScrimTintOpacity();
        set => SaveScrimTintOpacity(value);
    }

    public bool SidebarMask
    {
        get => LoadSidebarMask();
        set => SaveSidebarMask(value);
    }

    public bool SidebarMaskTightToWindow
    {
        get => LoadSidebarMaskTightToWindow();
        set => SaveSidebarMaskTightToWindow(value);
    }

    public bool SidebarTunedAcrylic
    {
        get => LoadSidebarTunedAcrylic();
        set => SaveSidebarTunedAcrylic(value);
    }

    public bool HomeComponentMask
    {
        get => LoadHomeComponentMask();
        set => SaveHomeComponentMask(value);
    }

    public LaunchButtonSize HomeLaunchButtonSize
    {
        get => LoadHomeLaunchButtonSize();
        set => SaveHomeLaunchButtonSize(value);
    }

    private AppTheme Load()
    {
        if (!_store.TryGetValue(ThemeKey, out object? raw) || raw is null)
        {
            return AppTheme.System;
        }

        if (
            raw is string text
            && Enum.TryParse(text, ignoreCase: true, out AppTheme parsed)
            && Enum.IsDefined(parsed)
        )
        {
            return parsed;
        }

        return AppTheme.System;
    }

    private void Save(AppTheme theme)
    {
        if (!Enum.IsDefined(theme))
        {
            throw new ArgumentOutOfRangeException(nameof(theme), theme, "未知的主题偏好。");
        }

        _store[ThemeKey] = theme.ToString();
    }

    private string? LoadAccent(string key) =>
        _store.TryGetValue(key, out object? raw) && raw is string text
            ? AccentPalette.Normalize(text)
            : null;

    private void SaveAccent(string key, string? value)
    {
        string? normalized = value is null
            ? null
            : AccentPalette.Normalize(value)
                ?? throw new ArgumentException("强调色必须是 #RRGGBB 格式。", nameof(value));

        if (normalized == LoadAccent(key))
        {
            return;
        }

        if (normalized is null)
        {
            _store.Remove(key);
        }
        else
        {
            _store[key] = normalized;
        }

        AccentColorsChanged?.Invoke(this, EventArgs.Empty);
    }

    private string? LoadDisplayFont() =>
        _store.TryGetValue(DisplayFontKey, out object? raw)
        && raw is string text
        && !string.IsNullOrWhiteSpace(text)
            ? text.Trim()
            : null;

    private void SaveDisplayFont(string? value)
    {
        string? normalized =
            value is null ? null
            : string.IsNullOrWhiteSpace(value)
                ? throw new ArgumentException("字体名称不能为空。", nameof(value))
            : value.Trim();

        if (normalized == LoadDisplayFont())
        {
            return;
        }

        if (normalized is null)
        {
            _store.Remove(DisplayFontKey);
        }
        else
        {
            _store[DisplayFontKey] = normalized;
        }

        DisplayFontChanged?.Invoke(this, EventArgs.Empty);
    }

    private bool LoadOptimizeHighDpiText() =>
        _store.TryGetValue(OptimizeHighDpiTextKey, out object? raw)
        && raw is bool optimize
        && optimize;

    private void SaveOptimizeHighDpiText(bool optimize)
    {
        if (LoadOptimizeHighDpiText() == optimize)
        {
            return;
        }

        if (optimize)
        {
            _store[OptimizeHighDpiTextKey] = true;
        }
        else
        {
            _store.Remove(OptimizeHighDpiTextKey);
        }

        OptimizeHighDpiTextChanged?.Invoke(this, EventArgs.Empty);
    }

    private BackgroundKind LoadBackground()
    {
        if (!_store.TryGetValue(BackgroundKey, out object? raw) || raw is null)
        {
            return BackgroundKind.Mica;
        }

        if (
            raw is string text
            && Enum.TryParse(text, ignoreCase: true, out BackgroundKind parsed)
            && Enum.IsDefined(parsed)
        )
        {
            return parsed;
        }

        return BackgroundKind.Mica;
    }

    private void SaveBackground(BackgroundKind background)
    {
        if (!Enum.IsDefined(background))
        {
            throw new ArgumentOutOfRangeException(
                nameof(background),
                background,
                "未知的背景类型。"
            );
        }

        if (LoadBackground() == background)
        {
            return;
        }

        _store[BackgroundKey] = background.ToString();
    }

    private string? LoadSolidBackgroundColor() =>
        _store.TryGetValue(SolidBackgroundColorKey, out object? raw) && raw is string text
            ? AccentPalette.Normalize(text)
            : null;

    private void SaveSolidBackgroundColor(string? value)
    {
        string? normalized = value is null
            ? null
            : AccentPalette.Normalize(value)
                ?? throw new ArgumentException("背景色必须是 #RRGGBB 格式。", nameof(value));

        if (normalized == LoadSolidBackgroundColor())
        {
            return;
        }

        if (normalized is null)
        {
            _store.Remove(SolidBackgroundColorKey);
        }
        else
        {
            _store[SolidBackgroundColorKey] = normalized;
        }
    }

    private bool LoadUseCustomBackgroundImage()
    {
        if (
            _store.TryGetValue(UseCustomBackgroundImageKey, out object? raw)
            && raw is bool useCustom
        )
        {
            return useCustom;
        }

        return LoadBackgroundImagePath() is not null;
    }

    private void SaveUseCustomBackgroundImage(bool useCustom)
    {
        if (LoadUseCustomBackgroundImage() == useCustom)
        {
            return;
        }

        _store[UseCustomBackgroundImageKey] = useCustom;
    }

    private bool LoadSolidBackgroundFollowsTheme()
    {
        if (
            _store.TryGetValue(SolidBackgroundFollowsThemeKey, out object? raw)
            && raw is bool follows
        )
        {
            return follows;
        }

        return LoadSolidBackgroundColor() is null;
    }

    private void SaveSolidBackgroundFollowsTheme(bool follows)
    {
        if (LoadSolidBackgroundFollowsTheme() == follows)
        {
            return;
        }

        _store[SolidBackgroundFollowsThemeKey] = follows;
    }

    private string? LoadBackgroundImagePath() =>
        _store.TryGetValue(BackgroundImagePathKey, out object? raw)
        && raw is string text
        && !string.IsNullOrWhiteSpace(text)
            ? text.Trim()
            : null;

    private string? LoadBuiltInBackgroundId()
    {
        if (_store.TryGetValue(BuiltInBackgroundIdKey, out object? raw) && raw is string text)
        {
            return BuiltInBackgroundCatalog
                .All.FirstOrDefault(background =>
                    string.Equals(background.Id, text, StringComparison.OrdinalIgnoreCase)
                )
                ?.Id;
        }

        return null;
    }

    private double LoadScrimTintOpacity()
    {
        if (
            _store.TryGetValue(ScrimTintOpacityKey, out object? raw)
            && raw is double value
            && double.IsFinite(value)
        )
        {
            return Math.Clamp(value, 0, 1);
        }

        return DefaultScrimTintOpacity;
    }

    private void SaveScrimTintOpacity(double value)
    {
        if (!double.IsFinite(value))
        {
            throw new ArgumentOutOfRangeException(
                nameof(value),
                value,
                "亚克力着色不透明度必须是 0 到 1 之间的数值。"
            );
        }

        double normalized = Math.Round(Math.Clamp(value, 0, 1), 2, MidpointRounding.AwayFromZero);
        if (normalized == LoadScrimTintOpacity())
        {
            return;
        }

        _store[ScrimTintOpacityKey] = normalized;
        ScrimTintOpacityChanged?.Invoke(this, EventArgs.Empty);
    }

    private bool LoadSidebarMask() =>
        _store.TryGetValue(SidebarMaskKey, out object? raw) && raw is bool mask && mask;

    private void SaveSidebarMask(bool mask)
    {
        if (LoadSidebarMask() == mask)
        {
            return;
        }

        _store[SidebarMaskKey] = mask;
        SidebarMaskChanged?.Invoke(this, EventArgs.Empty);
    }

    private bool LoadSidebarMaskTightToWindow()
    {
        if (_store.TryGetValue(SidebarMaskTightToWindowKey, out object? raw) && raw is bool tight)
        {
            return tight;
        }

        return true;
    }

    private void SaveSidebarMaskTightToWindow(bool tight)
    {
        if (LoadSidebarMaskTightToWindow() == tight)
        {
            return;
        }

        _store[SidebarMaskTightToWindowKey] = tight;
        SidebarMaskTightToWindowChanged?.Invoke(this, EventArgs.Empty);
    }

    private bool LoadSidebarTunedAcrylic() =>
        _store.TryGetValue(SidebarTunedAcrylicKey, out object? raw) && raw is bool tuned && tuned;

    private void SaveSidebarTunedAcrylic(bool tuned)
    {
        if (LoadSidebarTunedAcrylic() == tuned)
        {
            return;
        }

        if (tuned)
        {
            _store[SidebarTunedAcrylicKey] = true;
        }
        else
        {
            _store.Remove(SidebarTunedAcrylicKey);
        }

        SidebarTunedAcrylicChanged?.Invoke(this, EventArgs.Empty);
    }

    private bool LoadHomeComponentMask() =>
        _store.TryGetValue(HomeComponentMaskKey, out object? raw) && raw is bool mask && mask;

    private void SaveHomeComponentMask(bool mask)
    {
        if (LoadHomeComponentMask() == mask)
        {
            return;
        }

        _store[HomeComponentMaskKey] = mask;
    }

    private LaunchButtonSize LoadHomeLaunchButtonSize()
    {
        if (
            _store.TryGetValue(HomeLaunchButtonSizeKey, out object? raw)
            && raw is string text
            && Enum.TryParse(text, ignoreCase: true, out LaunchButtonSize parsed)
            && Enum.IsDefined(parsed)
        )
        {
            return parsed;
        }

        return LaunchButtonSize.Large;
    }

    private void SaveHomeLaunchButtonSize(LaunchButtonSize size)
    {
        if (!Enum.IsDefined(size))
        {
            throw new ArgumentOutOfRangeException(nameof(size), size, "未知的启动按钮尺寸。");
        }

        if (LoadHomeLaunchButtonSize() == size)
        {
            return;
        }

        _store[HomeLaunchButtonSizeKey] = size.ToString();
    }

    private void SaveBackgroundImagePath(string? value)
    {
        string? normalized =
            value is null ? null
            : string.IsNullOrWhiteSpace(value)
                ? throw new ArgumentException("背景图片路径不能为空。", nameof(value))
            : value.Trim();

        if (normalized == LoadBackgroundImagePath())
        {
            return;
        }

        if (normalized is null)
        {
            _store.Remove(BackgroundImagePathKey);
        }
        else
        {
            _store[BackgroundImagePathKey] = normalized;
        }
    }

    private void SaveBuiltInBackgroundId(string? value)
    {
        string? normalized = null;
        if (value is not null)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("内置背景图标识不能为空。", nameof(value));
            }

            normalized =
                BuiltInBackgroundCatalog
                    .All.FirstOrDefault(background =>
                        string.Equals(
                            background.Id,
                            value.Trim(),
                            StringComparison.OrdinalIgnoreCase
                        )
                    )
                    ?.Id
                ?? throw new ArgumentException("未知的内置背景图标识。", nameof(value));

            if (normalized == BuiltInBackgroundCatalog.Default.Id)
            {
                normalized = null;
            }
        }

        if (normalized == LoadBuiltInBackgroundId())
        {
            return;
        }

        if (normalized is null)
        {
            _store.Remove(BuiltInBackgroundIdKey);
        }
        else
        {
            _store[BuiltInBackgroundIdKey] = normalized;
        }
    }
}
