using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Orbit;

public sealed class FeatureCenterControl : UserControl
{
    private readonly List<WindowInfo> _hiddenWindows = new();
    private Config _config;
    private string _language;
    private readonly Control _desktopSettings;
    private readonly Action<Config> _saveAndApply;
    private readonly Action _openFloatingBar;
    private readonly TabControl _tabs = new ThemeTabControl() { Dock = DockStyle.Fill, Multiline = true };
    private ListView _history = null!;
    private ListBox _scenes = null!;
    private ListView _windows = null!;
    private TextBox _diagnostics = null!;

    public FeatureCenterControl(Control desktopSettings, Config config, Action<Config> saveAndApply, Action openFloatingBar)
    {
        _config = config;
        _language = config.Language;
        _desktopSettings = desktopSettings;
        _saveAndApply = saveAndApply;
        _openFloatingBar = openFloatingBar;
        Dock = DockStyle.Fill;
        Font = new Font("Microsoft YaHei UI", 9F);
        Controls.Add(_tabs);
        BuildPages();
    }

    public void SelectSessionMonitor() => _tabs.SelectedIndex = 0;

    public void UpdateConfiguration(Config config)
    {
        if (ReferenceEquals(_config, config) && _language == config.Language) return;
        string selected = _tabs.SelectedTab?.Name ?? "page0";
        // Keep the desktop controls and their immediate-apply handlers when rebuilding translations.
        _desktopSettings.Parent?.Controls.Remove(_desktopSettings);
        _config = config;
        _language = config.Language;
        foreach (TabPage page in _tabs.TabPages.Cast<TabPage>().ToArray()) page.Dispose();
        _tabs.TabPages.Clear();
        BuildPages();
        if (_tabs.TabPages.ContainsKey(selected)) _tabs.SelectedTab = _tabs.TabPages[selected];
    }

    private void BuildPages()
    {
        _history = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true };
        _scenes = new ListBox { Dock = DockStyle.Fill };
        _windows = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true };
        _diagnostics = new TextBox { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical };
        var sessionsPage = NewPage(T("会话监测", "Session Monitor"));
        Config sessionConfig = _config;
        sessionsPage.Controls.Add(new SessionMonitoring.SessionMonitorControl(sessionConfig, () =>
        {
            if (ReferenceEquals(sessionConfig, _config)) ConfigManager.Save(sessionConfig);
        }, _openFloatingBar));
        var settingsPage = NewPage(T("桌面设置", "Desktop Settings"));
        settingsPage.Padding = Padding.Empty;
        settingsPage.Controls.Add(_desktopSettings);
        BuildHotkeysTab();
        BuildHistoryTab();
        BuildScenesTab();
        BuildWindowsTab();
        BuildDiagnosticsTab();
        BuildConfigTab();
        AppTheme.Apply(this);
    }

    private bool IsEnglish => _config.Language == "English";
    private string T(string zh, string en) => IsEnglish ? en : zh;

    private void BuildHotkeysTab()
    {
        var page = NewPage(T("快捷键录制", "Hotkey Recorder"));
        var layout = NewStack();
        layout.Controls.Add(new Label { AutoSize = true, MaximumSize = new Size(760, 0), Text = T("在录制窗口中直接按键盘组合或鼠标侧键，可检查系统是否能收到该输入。录制结果不会自动覆盖现有设置。", "Press a keyboard combination or side mouse button in the recorder to verify that Windows receives it. Recording does not overwrite current settings.") });
        var record = NewButton(T("开始录制与测试", "Record and Test"));
        var result = new Label { AutoSize = true, Font = new Font(Font, FontStyle.Bold) };
        record.Click += (_, _) => { using var dialog = new HotkeyRecorderForm(); if (dialog.ShowDialog(this) == DialogResult.OK) result.Text = dialog.RecordedCombination; };
        layout.Controls.Add(record);
        layout.Controls.Add(result);
        page.Controls.Add(layout);
    }

    private void BuildHistoryTab()
    {
        var page = NewPage(T("截图历史", "Screenshot History"));
        _history.Columns.Add(T("时间", "Time"), 170);
        _history.Columns.Add(T("尺寸", "Size"), 100);
        _history.Columns.Add(T("文件", "File"), 560);
        _history.DoubleClick += (_, _) => CopySelectedHistory();
        var toolbar = NewToolbar();
        var refresh = NewButton(T("刷新", "Refresh"));
        var copy = NewButton(T("复制", "Copy"));
        var open = NewButton(T("打开目录", "Open Folder"));
        var clear = NewButton(T("清空", "Clear"));
        var enabled = new CheckBox { AutoSize = true, Text = T("保留截图历史", "Keep screenshot history"), Checked = _config.EnableScreenshotHistory };
        var autoSave = new CheckBox { AutoSize = true, Text = T("自动保存到图片目录", "Auto-save to Pictures"), Checked = _config.AutoSaveScreenshots };
        enabled.CheckedChanged += (_, _) => { _config.EnableScreenshotHistory = enabled.Checked; Save(); };
        autoSave.CheckedChanged += (_, _) => { _config.AutoSaveScreenshots = autoSave.Checked; Save(); };
        refresh.Click += (_, _) => RefreshHistory();
        copy.Click += (_, _) => CopySelectedHistory();
        open.Click += (_, _) => OpenPath(ScreenshotHistoryManager.DirectoryPath);
        clear.Click += (_, _) =>
        {
            if (AppDialog.Show(T("确定清空本机截图历史？删除后无法撤销。", "Clear local screenshot history? This cannot be undone."), AppBrand.DisplayName, MessageBoxButtons.YesNo) != DialogResult.Yes) return;
            ScreenshotHistoryManager.Clear(); RefreshHistory();
        };
        toolbar.Controls.AddRange(new Control[] { refresh, copy, open, clear, enabled, autoSave });
        enabled.AccessibleDescription = T("开启后截图会保存在本机，可能包含敏感信息。关闭不会删除已有历史。", "When enabled, screenshots are stored locally and may contain sensitive content. Disabling does not delete existing history.");
        page.Controls.Add(_history);
        page.Controls.Add(new Label { Dock = DockStyle.Bottom, Height = 44, Padding = new Padding(8),
            Text = T("截图历史与自动保存会把图片写入本机，可能包含敏感信息；关闭不会删除已有副本。", "History and auto-save store images locally and may contain sensitive content. Disabling does not delete existing copies.") });
        page.Controls.Add(toolbar);
        RefreshHistory();
    }

    private void BuildScenesTab()
    {
        var page = NewPage(T("场景与自动规则", "Scenes and Rules"));
        var split = new SplitContainer { Dock = DockStyle.Fill, SplitterDistance = 260 };
        var leftButtons = NewToolbar();
        var add = NewButton(T("新增", "Add"));
        var delete = NewButton(T("删除", "Delete"));
        var apply = NewButton(T("应用", "Apply"));
        leftButtons.Controls.AddRange(new Control[] { add, delete, apply });
        split.Panel1.Controls.Add(_scenes);
        split.Panel1.Controls.Add(leftButtons);

        var editor = NewStack();
        var name = NewTextBox();
        var hideIcons = NewCheck(T("隐藏桌面图标", "Hide desktop icons"));
        var hideTaskbar = NewCheck(T("隐藏任务栏", "Hide taskbar"));
        var corners = NewCheck(T("启用圆角遮罩", "Enable corner mask"));
        var screenshots = NewCheck(T("启用截图快捷键", "Enable screenshot hotkeys"));
        var processes = NewTextBox();
        editor.Controls.AddRange(new Control[] {
            NewLabel(T("场景名称", "Scene name")), name, hideIcons, hideTaskbar, corners, screenshots,
            NewLabel(T("应用场景时最小化的进程（逗号分隔）", "Processes to minimize when applied (comma-separated)")), processes
        });
        var saveScene = NewButton(T("保存场景", "Save Scene"));
        editor.Controls.Add(saveScene);
        editor.Controls.Add(NewLabel(T("自动规则：在下面输入“进程名=场景名”，每行一条。当前台程序匹配时自动切换。", "Auto rules: enter process=scene, one per line. The scene activates when the foreground process matches.")));
        var rules = new TextBox { Multiline = true, Height = 130, Width = 520, ScrollBars = ScrollBars.Vertical };
        rules.Text = string.Join(Environment.NewLine, _config.AppSceneRules.Select(rule => $"{rule.ProcessName}={rule.SceneName}"));
        var saveRules = NewButton(T("保存自动规则", "Save Rules"));
        saveRules.Click += (_, _) =>
        {
            _config.AppSceneRules = rules.Lines.Select(line => line.Split('=', 2)).Where(parts => parts.Length == 2)
                .Select(parts => new AppSceneRule { ProcessName = parts[0].Trim(), SceneName = parts[1].Trim() }).ToList();
            Save();
        };
        editor.Controls.Add(rules);
        editor.Controls.Add(saveRules);
        split.Panel2.Controls.Add(editor);
        page.Controls.Add(split);

        void RefreshScenes() { _scenes.Items.Clear(); _scenes.Items.AddRange(_config.Scenes.Select(scene => scene.Name).ToArray()); }
        _scenes.SelectedIndexChanged += (_, _) =>
        {
            if (_scenes.SelectedIndex < 0) return;
            SceneConfig scene = _config.Scenes[_scenes.SelectedIndex];
            name.Text = scene.Name; hideIcons.Checked = scene.HideDesktopIcons; hideTaskbar.Checked = scene.HideTaskbar;
            corners.Checked = scene.EnableCornerMask; screenshots.Checked = scene.EnableScreenshots; processes.Text = scene.MinimizeProcesses;
        };
        add.Click += (_, _) => { _config.Scenes.Add(new SceneConfig { Name = T("新场景", "New Scene") }); Save(); RefreshScenes(); _scenes.SelectedIndex = _scenes.Items.Count - 1; };
        delete.Click += (_, _) => { if (_scenes.SelectedIndex < 0) return; _config.Scenes.RemoveAt(_scenes.SelectedIndex); Save(); RefreshScenes(); };
        saveScene.Click += (_, _) =>
        {
            if (_scenes.SelectedIndex < 0) return;
            SceneConfig scene = _config.Scenes[_scenes.SelectedIndex];
            scene.Name = name.Text.Trim(); scene.HideDesktopIcons = hideIcons.Checked; scene.HideTaskbar = hideTaskbar.Checked;
            scene.EnableCornerMask = corners.Checked; scene.EnableScreenshots = screenshots.Checked; scene.MinimizeProcesses = processes.Text;
            Save(); RefreshScenes();
        };
        apply.Click += (_, _) => { if (_scenes.SelectedIndex >= 0) ApplyScene(_config.Scenes[_scenes.SelectedIndex]); };
        RefreshScenes();
    }

    private void BuildWindowsTab()
    {
        var page = NewPage(T("窗口管理", "Window Manager"));
        _windows.Columns.Add(T("程序", "Process"), 180);
        _windows.Columns.Add(T("标题", "Title"), 600);
        var toolbar = NewToolbar();
        var refresh = NewButton(T("刷新", "Refresh"));
        var top = NewButton(T("切换置顶", "Toggle Topmost"));
        var center = NewButton(T("居中", "Center"));
        var nextMonitor = NewButton(T("移到下一显示器", "Move to Next Display"));
        var opacity = NewButton(T("80% 透明度", "80% Opacity"));
        var opaque = NewButton(T("恢复不透明", "Restore Opacity"));
        var pass = NewButton(T("鼠标穿透", "Mouse Passthrough"));
        var unpass = NewButton(T("取消穿透", "Disable Passthrough"));
        var clearTop = NewButton(T("取消全部置顶", "Clear All Topmost"));
        var hide = NewButton(T("隐藏窗口", "Hide Window"));
        var restore = NewButton(T("恢复隐藏窗口", "Restore Hidden"));
        refresh.Click += (_, _) => RefreshWindows();
        top.Click += (_, _) => { if (SelectedWindow() is { } window) { new WindowManager().ToggleWindowTopMost(window.Handle); RefreshWindows(); } };
        center.Click += (_, _) => { if (SelectedWindow() is { } window) WindowManager.CenterWindow(window.Handle); };
        nextMonitor.Click += (_, _) => { if (SelectedWindow() is { } window) WindowManager.MoveToNextMonitor(window.Handle); };
        opacity.Click += (_, _) => { if (SelectedWindow() is { } window) WindowManager.SetOpacity(window.Handle, 204); };
        opaque.Click += (_, _) => { if (SelectedWindow() is { } window) WindowManager.SetOpacity(window.Handle, 255); };
        pass.Click += (_, _) => { if (SelectedWindow() is { } window) WindowManager.SetMousePassthrough(window.Handle, true); };
        unpass.Click += (_, _) => { if (SelectedWindow() is { } window) WindowManager.SetMousePassthrough(window.Handle, false); };
        clearTop.Click += (_, _) => WindowManager.ClearAllTopmost();
        hide.Click += (_, _) => { if (SelectedWindow() is { } window) { _hiddenWindows.Add(window); WindowManager.HideWindow(window.Handle); RefreshWindows(); } };
        restore.Click += (_, _) => { foreach (WindowInfo window in _hiddenWindows) WindowManager.ShowWindow(window.Handle); _hiddenWindows.Clear(); RefreshWindows(); };
        toolbar.Height = 84;
        toolbar.WrapContents = true;
        toolbar.Controls.AddRange(new Control[] { refresh, top, clearTop, center, nextMonitor, opacity, opaque, pass, unpass, hide, restore });
        page.Controls.Add(_windows);
        page.Controls.Add(toolbar);
        RefreshWindows();
    }

    private void BuildDiagnosticsTab()
    {
        var page = NewPage(T("诊断", "Diagnostics"));
        var refresh = NewButton(T("重新检测", "Run Diagnostics"));
        refresh.Dock = DockStyle.Top;
        refresh.Click += (_, _) => RefreshDiagnostics();
        page.Controls.Add(_diagnostics);
        page.Controls.Add(refresh);
        RefreshDiagnostics();
    }

    private void BuildConfigTab()
    {
        var page = NewPage(T("配置与维护", "Configuration"));
        var stack = NewStack();
        var idle = NewCheck(T("无操作后自动进入桌面展示模式", "Enter desktop showcase mode when idle"));
        idle.Checked = _config.EnableIdleShowcase;
        var idleSeconds = new NumericUpDown { Minimum = 10, Maximum = 86400, Value = Math.Clamp(_config.IdleShowcaseSeconds, 10, 86400), Width = 120 };
        var annotate = NewCheck(T("区域截图后打开标注编辑器", "Open annotation editor after region capture"));
        annotate.Checked = _config.OpenAnnotationAfterRegionCapture;
        var pauseFullscreen = NewCheck(T("全屏应用时暂停圆角遮罩", "Pause corner mask for fullscreen apps"));
        pauseFullscreen.Checked = _config.PauseCornerMaskForFullscreenApps;
        var historyLimit = new NumericUpDown { Minimum = 1, Maximum = 200, Value = Math.Clamp(_config.ScreenshotHistoryLimit, 1, 200), Width = 120 };
        void SaveBehavior(object? sender, EventArgs e)
        {
            _config.EnableIdleShowcase = idle.Checked;
            _config.IdleShowcaseSeconds = (int)idleSeconds.Value;
            _config.OpenAnnotationAfterRegionCapture = annotate.Checked;
            _config.PauseCornerMaskForFullscreenApps = pauseFullscreen.Checked;
            _config.ScreenshotHistoryLimit = (int)historyLimit.Value;
            Save();
        }
        idle.CheckedChanged += SaveBehavior;
        idleSeconds.ValueChanged += SaveBehavior;
        annotate.CheckedChanged += SaveBehavior;
        pauseFullscreen.CheckedChanged += SaveBehavior;
        historyLimit.ValueChanged += SaveBehavior;
        var export = NewButton(T("导出配置", "Export Configuration"));
        var import = NewButton(T("导入配置", "Import Configuration"));
        var backup = NewButton(T("立即备份", "Create Backup"));
        var reset = NewButton(T("恢复默认设置", "Restore Defaults"));
        var open = NewButton(T("打开配置目录", "Open Configuration Folder"));
        export.Click += (_, _) => { using var d = new SaveFileDialog { Filter = "JSON|*.json", FileName = "Orbit-config.json" }; if (d.ShowDialog(this) == DialogResult.OK) ConfigManager.Export(d.FileName); };
        import.Click += (_, _) =>
        {
            using var d = new OpenFileDialog { Filter = "JSON|*.json" };
            if (d.ShowDialog(this) != DialogResult.OK) return;
            if (ConfigManager.Import(d.FileName) is { } imported) { ReplaceConfiguration(imported); AppDialog.Show(T("导入成功", "Imported successfully")); }
            else AppDialog.Show(T("导入失败：请选择有效的本地 JSON 配置（最大 1 MB）。", "Import failed: select a valid local JSON configuration (maximum 1 MB)."));
        };
        backup.Click += (_, _) => AppDialog.Show(ConfigManager.Backup() ?? T("备份失败", "Backup failed"));
        reset.Click += (_, _) => { if (AppDialog.Show(T("确定恢复默认设置？", "Restore default settings?"), Text, MessageBoxButtons.YesNo) == DialogResult.Yes) ReplaceConfiguration(new Config { Language = _config.Language }); };
        open.Click += (_, _) => OpenPath(Path.GetDirectoryName(ConfigManager.FilePath)!);
        stack.Controls.AddRange(new Control[] {
            NewLabel(T("功能选项", "Feature Options")), idle,
            NewLabel(T("空闲秒数", "Idle seconds")), idleSeconds, annotate, pauseFullscreen,
            NewLabel(T("截图历史数量", "Screenshot history limit")), historyLimit,
            NewLabel(T("配置文件", "Configuration File")), NewLabel(ConfigManager.FilePath), export, import, backup, reset, open
        });
        page.Controls.Add(stack);
    }

    private void ApplyScene(SceneConfig scene)
    {
        _config.ActiveSceneName = scene.Name;
        _config.EnableRoundedCornerMask = scene.EnableCornerMask;
        _config.CornerRadius = scene.CornerRadius;
        _config.UseFixedCornerColor = scene.UseFixedCornerColor;
        _config.CornerFixedColorArgb = scene.CornerColorArgb;
        _config.EnableScreenshotHotkey = scene.EnableScreenshots;
        _config.EnableRegionScreenshotHotkey = scene.EnableScreenshots;
        _config.AutoMinimizeWindows = !string.IsNullOrWhiteSpace(scene.MinimizeProcesses);
        _config.ProcessNamesToMinimize = scene.MinimizeProcesses;
        Save();
    }

    private void Save() { ConfigManager.Save(_config); ScreenshotHistoryManager.CurrentConfig = _config; _saveAndApply(_config); }
    private void ReplaceConfiguration(Config config)
    {
        ConfigManager.Save(config);
        ScreenshotHistoryManager.CurrentConfig = config;
        _saveAndApply(config);
        UpdateConfiguration(config);
    }
    private TabPage NewPage(string title) { var page = new TabPage(title) { Name = "page" + _tabs.TabPages.Count, Padding = new Padding(12) }; _tabs.TabPages.Add(page); return page; }
    private static FlowLayoutPanel NewStack() => new() { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(12) };
    private static FlowLayoutPanel NewToolbar() => new() { Dock = DockStyle.Top, Height = 48, Padding = new Padding(6), WrapContents = false };
    private static Button NewButton(string text) => new() { Text = text, AutoSize = true, Margin = new Padding(4) };
    private static CheckBox NewCheck(string text) => new() { Text = text, AutoSize = true, Margin = new Padding(4) };
    private static Label NewLabel(string text) => new() { Text = text, AutoSize = true, MaximumSize = new Size(700, 0), Margin = new Padding(4, 10, 4, 2) };
    private static TextBox NewTextBox() => new() { Width = 520, Margin = new Padding(4) };

    private void RefreshHistory()
    {
        _history.Items.Clear();
        foreach (var item in ScreenshotHistoryManager.GetItems())
        {
            var row = new ListViewItem(item.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss")) { Tag = item };
            row.SubItems.Add($"{item.Size.Width} x {item.Size.Height}"); row.SubItems.Add(item.FilePath); _history.Items.Add(row);
        }
    }
    private void CopySelectedHistory()
    {
        if (_history.SelectedItems.Count == 0 || _history.SelectedItems[0].Tag is not ScreenshotHistoryItem item) return;
        if (!LocalPathPolicy.IsUnlinkedLocalPath(item.FilePath)) return;
        using var bitmap = new Bitmap(item.FilePath); Clipboard.SetDataObject(bitmap, true);
    }
    private void RefreshWindows()
    {
        _windows.Items.Clear();
        foreach (WindowInfo window in WindowManager.GetVisibleWindows())
        {
            var row = new ListViewItem(window.ProcessName) { Tag = window }; row.SubItems.Add(window.Title); _windows.Items.Add(row);
        }
    }
    private WindowInfo? SelectedWindow() => _windows.SelectedItems.Count == 0 ? null : _windows.SelectedItems[0].Tag as WindowInfo;
    private void RefreshDiagnostics()
    {
        var lines = new List<string>
        {
            $"Orbit: {Application.ProductVersion}", $"Windows: {Environment.OSVersion}", $".NET: {Environment.Version}",
            $"64-bit: {Environment.Is64BitProcess}", $"Displays: {Screen.AllScreens.Length}",
            $"Virtual screen: {SystemInformation.VirtualScreen}", "Clipboard contents: not inspected",
            $"Taskbar auto-hide: {DesktopVisibilityManager.IsTaskbarAutoHideEnabled()}",
            $"Visible windows: {WindowManager.GetVisibleWindows().Count}", $"Config: {ConfigManager.FilePath}",
            $"Log: {AppLogger.LogPath}", "", T("鼠标侧键检测请使用“快捷键录制”页。", "Use the Hotkey Recorder tab to test side mouse buttons."),
            "", T("最近日志：", "Recent log:"), AppLogger.ReadRecent()
        };
        _diagnostics.Text = string.Join(Environment.NewLine, lines);
    }
    private static void OpenPath(string path)
    {
        if (!LocalPathPolicy.IsUnlinkedLocalPath(path)) return;
        Directory.CreateDirectory(path);
        Process.Start(new ProcessStartInfo { FileName = path, UseShellExecute = true });
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            foreach (WindowInfo window in _hiddenWindows) WindowManager.ShowWindow(window.Handle);
            _hiddenWindows.Clear();
        }
        base.Dispose(disposing);
    }
}
