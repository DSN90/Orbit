using System.Text.Json.Serialization;

namespace Orbit;

/// <summary>
/// 应用程序配置
/// </summary>
public class Config
{
    // 行为设置
    public bool MiddleClickWallpaperMode { get; set; }
    public bool AutoStart { get; set; } = false;
    public bool OnlyDesktopTrigger { get; set; } = true;
    public bool RightClickClassicMenu { get; set; } = true;
    public bool AutoMinimizeWindows { get; set; } = false;
    public int MinimizeDelaySeconds { get; set; } = 90;
    public string ProcessNamesToMinimize { get; set; } = "QQ";
    public bool EnableMemoryOptimization { get; set; } = false;
    public int MemoryOptimizationIntervalSeconds { get; set; } = 10;
    public bool EnableRoundedCornerMask { get; set; } = false;
    public int CornerRadius { get; set; } = 32;
    public bool UseFixedCornerColor { get; set; } = false;
    public int CornerFixedColorArgb { get; set; } = Color.Black.ToArgb();

    // 快捷键设置
    public bool EnableDesktopMiddleButtonSwitch { get; set; } = true;
    public bool? HideTaskbarWithDesktop { get; set; }
    public bool HotkeyCtrl { get; set; } = true;
    public bool HotkeyAlt { get; set; } = true;
    public bool HotkeyShift { get; set; } = false;
    public bool HotkeyWin { get; set; } = false;
    public string HotkeyKey { get; set; } = "None";

    public bool EnableMouseAutoClick { get; set; } = false;
    public string AutoClickToggleKey { get; set; } = "F8";
    public int ClickIntervalMs { get; set; } = 100;

    public bool EnableWindowTopMostOnDoubleClick { get; set; } = true;

    // 截屏设置
    public bool EnableScreenshotHotkey { get; set; } = true;
    public bool ScreenshotHotkeyCtrl { get; set; } = false;
    public bool ScreenshotHotkeyAlt { get; set; } = false;
    public bool ScreenshotHotkeyShift { get; set; } = false;
    public bool ScreenshotHotkeyTab { get; set; } = true;
    public bool ScreenshotHotkeyWin { get; set; } = false;
    public string ScreenshotHotkeyKeys { get; set; } = ""; // 字母/数字键，逗号分隔
    public bool ScreenshotHotkeyMouseLeft { get; set; } = false;
    public bool ScreenshotHotkeyMouseMiddle { get; set; } = false;
    public bool ScreenshotHotkeyMouseRight { get; set; } = false;
    public bool ScreenshotHotkeyMouseX1 { get; set; } = true; // 侧键1
    public bool ScreenshotHotkeyMouseX2 { get; set; } = false; // 侧键2

    public bool EnableRegionScreenshotHotkey { get; set; } = true;
    public bool RegionScreenshotHotkeyCtrl { get; set; } = false;
    public bool RegionScreenshotHotkeyAlt { get; set; } = false;
    public bool RegionScreenshotHotkeyShift { get; set; } = false;
    public bool RegionScreenshotHotkeyTab { get; set; } = true;
    public bool RegionScreenshotHotkeyWin { get; set; } = false;
    public string RegionScreenshotHotkeyKeys { get; set; } = ""; // 字母/数字键，逗号分隔
    public bool RegionScreenshotHotkeyMouseLeft { get; set; } = false;
    public bool RegionScreenshotHotkeyMouseMiddle { get; set; } = false;
    public bool RegionScreenshotHotkeyMouseRight { get; set; } = false;
    public bool RegionScreenshotHotkeyMouseX1 { get; set; } = false; // 侧键1
    public bool RegionScreenshotHotkeyMouseX2 { get; set; } = true; // 侧键2

    // 截图历史与保存
    public bool EnableScreenshotHistory { get; set; } = false;
    public int ScreenshotHistoryLimit { get; set; } = 20;
    public bool AutoSaveScreenshots { get; set; } = false;
    public string ScreenshotSaveDirectory { get; set; } = "";
    public string ScreenshotFormat { get; set; } = "PNG";
    public bool OpenAnnotationAfterRegionCapture { get; set; } = false;

    // 桌面展示与圆角增强
    public bool EnableIdleShowcase { get; set; } = false;
    public int IdleShowcaseSeconds { get; set; } = 300;
    public bool PauseCornerMaskForFullscreenApps { get; set; } = true;
    public int CornerColorRefreshMs { get; set; } = 250;

    // 场景与自动规则
    public string ActiveSceneName { get; set; } = "默认";
    public List<SceneConfig> Scenes { get; set; } = new();
    public List<AppSceneRule> AppSceneRules { get; set; } = new();

    // Local, read-only agent telemetry. Empty paths use each tool's standard directory.
    public string CodexSessionLogDirectory { get; set; } = "";
    public string ClaudeSessionLogDirectory { get; set; } = "";
    public int CodexContextCapacityOverride { get; set; }
    public int ClaudeContextCapacityOverride { get; set; }
    public int SessionMonitorWarningPercent { get; set; } = 70;
    public int SessionMonitorCriticalPercent { get; set; } = 90;
    public SessionMonitoring.FloatingBarSettings SessionFloatingBar { get; set; } = new();

    // 语言设置
    public string Language { get; set; } = "中文";

    public void Normalize()
    {
        MinimizeDelaySeconds = Math.Clamp(MinimizeDelaySeconds, 1, 3600);
        MemoryOptimizationIntervalSeconds = Math.Clamp(MemoryOptimizationIntervalSeconds, 5, 600);
        CornerRadius = Math.Clamp(CornerRadius, 1, 100);
        ClickIntervalMs = Math.Clamp(ClickIntervalMs, 10, 5000);
        ScreenshotHistoryLimit = Math.Clamp(ScreenshotHistoryLimit, 1, 200);
        IdleShowcaseSeconds = Math.Clamp(IdleShowcaseSeconds, 10, 86400);
        CornerColorRefreshMs = Math.Clamp(CornerColorRefreshMs, 100, 5000);
        CodexContextCapacityOverride = Math.Clamp(CodexContextCapacityOverride, 0, 10_000_000);
        ClaudeContextCapacityOverride = Math.Clamp(ClaudeContextCapacityOverride, 0, 10_000_000);
        SessionMonitorWarningPercent = Math.Clamp(SessionMonitorWarningPercent, 1, 99);
        SessionMonitorCriticalPercent = Math.Clamp(SessionMonitorCriticalPercent, SessionMonitorWarningPercent + 1, 100);
        Language = Language == "English" ? "English" : "中文";
        ProcessNamesToMinimize = Clean(ProcessNamesToMinimize, 2048);
        HotkeyKey = Clean(HotkeyKey, 40);
        AutoClickToggleKey = Clean(AutoClickToggleKey, 40);
        ScreenshotHotkeyKeys = Clean(ScreenshotHotkeyKeys, 256);
        RegionScreenshotHotkeyKeys = Clean(RegionScreenshotHotkeyKeys, 256);
        ScreenshotSaveDirectory = Clean(ScreenshotSaveDirectory, 4096);
        ScreenshotFormat = string.Equals(ScreenshotFormat, "JPEG", StringComparison.OrdinalIgnoreCase) ? "JPEG" : "PNG";
        ActiveSceneName = Clean(ActiveSceneName, 128);
        CodexSessionLogDirectory = Clean(CodexSessionLogDirectory, 4096);
        ClaudeSessionLogDirectory = Clean(ClaudeSessionLogDirectory, 4096);
        Scenes = (Scenes ?? new()).Where(s => s != null).Take(100).ToList();
        foreach (var scene in Scenes)
        {
            scene.Name = Clean(scene.Name, 128);
            scene.MinimizeProcesses = Clean(scene.MinimizeProcesses, 2048);
            scene.CornerRadius = Math.Clamp(scene.CornerRadius, 1, 100);
        }
        AppSceneRules = (AppSceneRules ?? new()).Where(r => r != null).Take(200).ToList();
        foreach (var rule in AppSceneRules)
        {
            rule.ProcessName = Clean(rule.ProcessName, 256);
            rule.SceneName = Clean(rule.SceneName, 128);
        }
        SessionFloatingBar ??= new();
        SessionFloatingBar.FontSize = Math.Clamp(SessionFloatingBar.FontSize, 8, 14);
        SessionFloatingBar.OpacityPercent = Math.Clamp(SessionFloatingBar.OpacityPercent, 50, 100);
        SessionFloatingBar.Fields = SessionFloatingBar.VisibleFields.ToList();
        SessionFloatingBar.PinnedSessionPath = Clean(SessionFloatingBar.PinnedSessionPath, 4096);
        if (!Enum.IsDefined(SessionFloatingBar.FollowMode)) SessionFloatingBar.FollowMode = SessionMonitoring.FloatingSessionMode.Selected;
    }

    private static string Clean(string? value, int limit) => value == null ? "" : value[..Math.Min(value.Length, limit)].Replace("\0", "");
}

public class SceneConfig
{
    public string Name { get; set; } = "新场景";
    public bool HideDesktopIcons { get; set; }
    public bool HideTaskbar { get; set; }
    public bool EnableCornerMask { get; set; }
    public int CornerRadius { get; set; } = 32;
    public bool UseFixedCornerColor { get; set; }
    public int CornerColorArgb { get; set; } = Color.Black.ToArgb();
    public bool EnableScreenshots { get; set; } = true;
    public string MinimizeProcesses { get; set; } = "";
}

public class AppSceneRule
{
    public string ProcessName { get; set; } = "";
    public string SceneName { get; set; } = "";
}
