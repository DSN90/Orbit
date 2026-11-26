namespace Orbit;

// Published atomically from the UI. Hook callbacks never read mutable UI settings.
internal sealed record InputHookSettings
{
    public string AutoClickToggleKey { get; init; } = "";
    public bool EnableDesktopMiddleButtonSwitch { get; init; }
    public bool EnableMouseAutoClick { get; init; }
    public bool EnableRegionScreenshotHotkey { get; init; }
    public bool EnableScreenshotHotkey { get; init; }
    public bool EnableWindowTopMostOnDoubleClick { get; init; }
    public bool? HideTaskbarWithDesktop { get; init; }
    public bool MiddleClickWallpaperMode { get; init; }
    public bool OnlyDesktopTrigger { get; init; }
    public bool RegionScreenshotHotkeyAlt { get; init; }
    public bool RegionScreenshotHotkeyCtrl { get; init; }
    public string RegionScreenshotHotkeyKeys { get; init; } = "";
    public bool RegionScreenshotHotkeyMouseLeft { get; init; }
    public bool RegionScreenshotHotkeyMouseMiddle { get; init; }
    public bool RegionScreenshotHotkeyMouseRight { get; init; }
    public bool RegionScreenshotHotkeyMouseX1 { get; init; }
    public bool RegionScreenshotHotkeyMouseX2 { get; init; }
    public bool RegionScreenshotHotkeyShift { get; init; }
    public bool RegionScreenshotHotkeyTab { get; init; }
    public bool RegionScreenshotHotkeyWin { get; init; }
    public bool RightClickClassicMenu { get; init; }
    public bool ScreenshotHotkeyAlt { get; init; }
    public bool ScreenshotHotkeyCtrl { get; init; }
    public string ScreenshotHotkeyKeys { get; init; } = "";
    public bool ScreenshotHotkeyMouseLeft { get; init; }
    public bool ScreenshotHotkeyMouseMiddle { get; init; }
    public bool ScreenshotHotkeyMouseRight { get; init; }
    public bool ScreenshotHotkeyMouseX1 { get; init; }
    public bool ScreenshotHotkeyMouseX2 { get; init; }
    public bool ScreenshotHotkeyShift { get; init; }
    public bool ScreenshotHotkeyTab { get; init; }
    public bool ScreenshotHotkeyWin { get; init; }

    public static InputHookSettings FromConfig(Config config) => new()
    {
        AutoClickToggleKey = config.AutoClickToggleKey,
        EnableDesktopMiddleButtonSwitch = config.EnableDesktopMiddleButtonSwitch,
        EnableMouseAutoClick = config.EnableMouseAutoClick,
        EnableRegionScreenshotHotkey = config.EnableRegionScreenshotHotkey,
        EnableScreenshotHotkey = config.EnableScreenshotHotkey,
        EnableWindowTopMostOnDoubleClick = config.EnableWindowTopMostOnDoubleClick,
        HideTaskbarWithDesktop = config.HideTaskbarWithDesktop,
        MiddleClickWallpaperMode = config.MiddleClickWallpaperMode,
        OnlyDesktopTrigger = config.OnlyDesktopTrigger,
        RegionScreenshotHotkeyAlt = config.RegionScreenshotHotkeyAlt,
        RegionScreenshotHotkeyCtrl = config.RegionScreenshotHotkeyCtrl,
        RegionScreenshotHotkeyKeys = config.RegionScreenshotHotkeyKeys,
        RegionScreenshotHotkeyMouseLeft = config.RegionScreenshotHotkeyMouseLeft,
        RegionScreenshotHotkeyMouseMiddle = config.RegionScreenshotHotkeyMouseMiddle,
        RegionScreenshotHotkeyMouseRight = config.RegionScreenshotHotkeyMouseRight,
        RegionScreenshotHotkeyMouseX1 = config.RegionScreenshotHotkeyMouseX1,
        RegionScreenshotHotkeyMouseX2 = config.RegionScreenshotHotkeyMouseX2,
        RegionScreenshotHotkeyShift = config.RegionScreenshotHotkeyShift,
        RegionScreenshotHotkeyTab = config.RegionScreenshotHotkeyTab,
        RegionScreenshotHotkeyWin = config.RegionScreenshotHotkeyWin,
        RightClickClassicMenu = config.RightClickClassicMenu,
        ScreenshotHotkeyAlt = config.ScreenshotHotkeyAlt,
        ScreenshotHotkeyCtrl = config.ScreenshotHotkeyCtrl,
        ScreenshotHotkeyKeys = config.ScreenshotHotkeyKeys,
        ScreenshotHotkeyMouseLeft = config.ScreenshotHotkeyMouseLeft,
        ScreenshotHotkeyMouseMiddle = config.ScreenshotHotkeyMouseMiddle,
        ScreenshotHotkeyMouseRight = config.ScreenshotHotkeyMouseRight,
        ScreenshotHotkeyMouseX1 = config.ScreenshotHotkeyMouseX1,
        ScreenshotHotkeyMouseX2 = config.ScreenshotHotkeyMouseX2,
        ScreenshotHotkeyShift = config.ScreenshotHotkeyShift,
        ScreenshotHotkeyTab = config.ScreenshotHotkeyTab,
        ScreenshotHotkeyWin = config.ScreenshotHotkeyWin,
    };
}
