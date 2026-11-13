using System.Text.Json.Serialization;

namespace DeskHider;

/// <summary>
/// 应用程序配置
/// </summary>
public class Config
{
    // 行为设置
    public bool AutoStart { get; set; } = false;
    public bool OnlyDesktopTrigger { get; set; } = true;
    public bool RightClickClassicMenu { get; set; } = true;
    public bool AutoMinimizeWindows { get; set; } = true;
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
    public bool EnableScreenshotHistory { get; set; } = true;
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
