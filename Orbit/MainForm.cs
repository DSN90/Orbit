namespace Orbit;

public partial class MainForm : Form
{
    private static readonly Color PageColor = AppTheme.Canvas;
    private static readonly Color SurfaceColor = AppTheme.Surface;
    private static readonly Color AccentColor = AppTheme.Accent;
    private static readonly Color TextColor = AppTheme.Text;
    private static readonly Color MutedTextColor = AppTheme.Muted;
    private Config _config = new();
    private InputHookSettings _inputSettings = InputHookSettings.FromConfig(new Config());
    private InputHookThread? _inputThread;
    private HotkeyManager? _hotkeyManager;
    private MemoryOptimizer? _memoryOptimizer;
    private MouseClickSimulator? _mouseClickSimulator;
    private WindowManager _windowManager = new();
    private readonly DesktopVisibilityManager _desktopVisibilityManager = new();
    private NotifyIcon? _notifyIcon;
    private ToolStripMenuItem? _memoryOptMenuItem;
    private ToolStripMenuItem? _roundedCornerMenuItem;
    private ToolStripMenuItem? _autoClickMenuItem;
    private ToolStripMenuItem? _autoStartMenuItem;
    private ToolStripMenuItem? _showWindowMenuItem;
    private ToolStripMenuItem? _exitMenuItem;
    private ToolStripMenuItem? _sessionMonitorMenuItem;
    private ToolStripMenuItem? _floatingBarMenuItem;
    private SessionMonitoring.FloatingSessionBar? _floatingBar;
    private IntPtr _mouseHookHandle = IntPtr.Zero;
    private IntPtr _keyboardHookHandle = IntPtr.Zero;
    private NativeMethods.HookProc? _mouseHookProc;
    private NativeMethods.HookProc? _keyboardHookProc;
    private DateTime _lastMiddleClickTime = DateTime.MinValue;
    private IntPtr _lastMiddleClickWindow = IntPtr.Zero;
    private HashSet<uint> _pressedKeys = new(); // 当前按下的键
    private RoundedCornerOverlay? _roundedCornerOverlay;
    private readonly CheckBox _wallpaperOption = new() { AutoSize = true };
    private readonly DesktopVisibilityManager _wallpaperDesktop = new();
    private bool _wallpaperActive, _restoreBall;
    private CheckBox? _chkHideTaskbar;
    private CheckBox? _chkFixedCornerColor;
    private Button? _btnCornerColor;
    private System.Windows.Forms.Timer? _applyDebounceTimer;
    private FlowLayoutPanel? _contentPanel;
    private TableLayoutPanel? _headerPanel;
    private TableLayoutPanel? _rootLayout;
    private FeatureCenterControl? _featureCenter;
    private System.Windows.Forms.Timer? _automationTimer;
    private string _lastAutoScene = "";
    private string _appliedSceneName = "";
    private bool _idleShowcaseApplied;
    private bool _loadingUi;
    private volatile bool _regionCaptureActive;
    private volatile bool _cleanupCompleted;

    public MainForm() : this(initializeServices: true) { }

    // Allow layout checks to construct the real UI without installing hooks,
    // opening the tray, reading user settings or changing the desktop.
    internal MainForm(bool initializeServices)
    {
        InitializeComponent();
        ApplyVisualStyle();
        if (initializeServices) InitializeApp();
        else LoadConfigToUI();
        AppTheme.Apply(this);
        UpdateCornerColorButton();
    }

    private void InitializeApp()
    {
        // 加载配置
        _config = ConfigManager.Load();
        if (_config.AutoStart && !ConfigManager.SetAutoStart(true))
            AppLogger.Info("Could not refresh the Orbit startup shortcut.");
        if (_config.HideTaskbarWithDesktop is null)
        {
            _config.HideTaskbarWithDesktop = DesktopVisibilityManager.IsTaskbarAutoHideEnabled();
            ConfigManager.Save(_config);
        }
        if (_config.Scenes.Count == 0)
        {
            _config.Scenes.AddRange(new[]
            {
                new SceneConfig { Name = "默认", EnableScreenshots = true },
                new SceneConfig { Name = "壁纸展示", HideDesktopIcons = true, HideTaskbar = true, EnableCornerMask = true, EnableScreenshots = true },
                new SceneConfig { Name = "游戏", EnableCornerMask = false, EnableScreenshots = false },
                new SceneConfig { Name = "工作", EnableScreenshots = true }
            });
            ConfigManager.Save(_config);
        }

        // 初始化系统托盘
        InitializeTrayIcon();

        // 初始化热键管理器
        _hotkeyManager = new HotkeyManager(this);

        // 加载界面数据
        LoadConfigToUI();

        WireImmediateApplyEvents();
        // Session and history pages are created when first opened.

        // 应用配置
        ApplyConfig();
        StartAutomationTimer();

    }

    private void InitializeTrayIcon()
    {
        _notifyIcon = new NotifyIcon
        {
            Icon = AppBrand.Icon,
            Text = AppBrand.DisplayName,
            Visible = true
        };

        var contextMenu = new ContextMenuStrip();

        // 快速功能菜单项
        _memoryOptMenuItem = new ToolStripMenuItem("内存优化");
        _memoryOptMenuItem.Checked = _config.EnableMemoryOptimization;
        _memoryOptMenuItem.Click += (s, e) =>
        {
            _config.EnableMemoryOptimization = !_config.EnableMemoryOptimization;
            _memoryOptMenuItem.Checked = _config.EnableMemoryOptimization;
            ConfigManager.Save(_config);
            ApplyMemoryOptimization();
        };

        _roundedCornerMenuItem = new ToolStripMenuItem("桌面圆角遮罩");
        _roundedCornerMenuItem.Checked = _config.EnableRoundedCornerMask;
        _roundedCornerMenuItem.Click += (s, e) =>
        {
            _config.EnableRoundedCornerMask = !_config.EnableRoundedCornerMask;
            _roundedCornerMenuItem.Checked = _config.EnableRoundedCornerMask;
            ConfigManager.Save(_config);
            ApplyRoundedCornerMask();
        };

        _autoClickMenuItem = new ToolStripMenuItem("鼠标连点");
        _autoClickMenuItem.Checked = _config.EnableMouseAutoClick;
        _autoClickMenuItem.Click += (s, e) =>
        {
            _config.EnableMouseAutoClick = !_config.EnableMouseAutoClick;
            _autoClickMenuItem.Checked = _config.EnableMouseAutoClick;
            ConfigManager.Save(_config);
            ApplyAutoClick();
        };

        _autoStartMenuItem = new ToolStripMenuItem("开机自启");
        _autoStartMenuItem.Checked = _config.AutoStart;
        _autoStartMenuItem.Click += (s, e) =>
        {
            _config.AutoStart = !_config.AutoStart;
            _autoStartMenuItem.Checked = _config.AutoStart;
            ConfigManager.Save(_config);
            ConfigManager.SetAutoStart(_config.AutoStart);
        };

        _showWindowMenuItem = new ToolStripMenuItem("显示主窗口", null, (s, e) => ShowMainWindow());
        _exitMenuItem = new ToolStripMenuItem("退出", null, (s, e) => ExitApplication());
        _sessionMonitorMenuItem = new ToolStripMenuItem("会话监测", null, (_, _) => ShowSessionMonitor());
        _floatingBarMenuItem = new ToolStripMenuItem("显示会话悬浮球", null, (_, _) =>
        {
            if (_floatingBar?.Visible == true) _floatingBar.Hide();
            else ShowFloatingBar();
        });
        contextMenu.Items.Add(_memoryOptMenuItem);
        contextMenu.Items.Add(_roundedCornerMenuItem);
        contextMenu.Items.Add(_autoClickMenuItem);
        contextMenu.Items.Add(_autoStartMenuItem);
        contextMenu.Items.Add(new ToolStripSeparator());
        contextMenu.Items.Add(_sessionMonitorMenuItem);
        contextMenu.Items.Add(_floatingBarMenuItem);
        contextMenu.Items.Add(_showWindowMenuItem);
        contextMenu.Items.Add(_exitMenuItem);

        _notifyIcon.ContextMenuStrip = contextMenu;
        AppTheme.Apply(contextMenu);
        _notifyIcon.DoubleClick += (s, e) => ShowMainWindow();
    }

    internal void RestoreStartupBall()
    {
        if (_config.SessionFloatingBar?.ShowOnStartup == true) ShowFloatingBar();
    }

    internal void ShowMainWindow()
    {
        if (_featureCenter == null) InitializeFeatureCenter();
        Show();
        WindowState = FormWindowState.Normal;
        Activate();
    }

    private void ShowSessionMonitor()
    {
        ShowMainWindow();
        _featureCenter?.SelectSessionMonitor();
    }

    private void InitializeFeatureCenter()
    {
        if (_rootLayout is null || _contentPanel is null) return;
        _rootLayout.Controls.Remove(_contentPanel);
        _featureCenter = new FeatureCenterControl(_contentPanel, _config, config =>
        {
            bool startupChanged = _config.AutoStart != config.AutoStart;
            _config = config;
            _config.Normalize();
            if (startupChanged && !ConfigManager.SetAutoStart(_config.AutoStart))
                ShowNotification("开机启动", "设置失败，请检查启动目录权限");
            LoadConfigToUI();
            ApplyConfig();
        }, ShowFloatingBar);
        _rootLayout.Controls.Add(_featureCenter, 0, 1);
    }

    private void ShowFloatingBar()
    {
        if (_wallpaperActive) return;
        if (_floatingBar is null || _floatingBar.IsDisposed)
        {
            _floatingBar = new SessionMonitoring.FloatingSessionBar(() => _config, () => ConfigManager.Save(_config), ShowSessionMonitor);
            _floatingBar.VisibleChanged += (_, _) =>
            {
                UpdateFloatingBarMenu();
                if (_wallpaperActive || _restoringBall || _cleanupCompleted) return;
                var settings = _config.SessionFloatingBar ??= new();
                if (settings.ShowOnStartup != _floatingBar.Visible)
                { settings.ShowOnStartup = _floatingBar.Visible; ConfigManager.Save(_config); }
            };
        }
        _floatingBar.RefreshSettings();
        _floatingBar.Show();
        UpdateFloatingBarMenu();
    }

    private void UpdateFloatingBarMenu()
    {
        if (_floatingBarMenuItem is null) return;
        bool visible = _floatingBar?.Visible == true;
        _floatingBarMenuItem.Enabled = !_wallpaperActive;
        _floatingBarMenuItem.Checked = visible;
        bool english = _config.Language == "English";
        _floatingBarMenuItem.Text = english ? visible ? "Hide session ball" : "Show session ball" : visible ? "隐藏会话悬浮球" : "显示会话悬浮球";
    }

    private void ToggleWallpaper()
    {
        if (_wallpaperActive) { LeaveWallpaper(); return; }
        if (!_wallpaperDesktop.SetHidden(true, _config.HideTaskbarWithDesktop == true)) return;
        _restoreBall = _floatingBar?.Visible == true;
        _wallpaperActive = true;
        if (_restoreBall) _floatingBar!.Hide();
        UpdateFloatingBarMenu();
    }

    private void LeaveWallpaper()
    {
        _wallpaperDesktop.Restore();
        _wallpaperActive = false;
        if (_restoreBall && !_cleanupCompleted) { _restoringBall = true; try { ShowFloatingBar(); } finally { _restoringBall = false; } }
        _restoreBall = false;
        UpdateFloatingBarMenu();
    }
    private bool _restoringBall;

    private void ExitApplication()
    {
        Cleanup();
        Application.Exit();
    }

    private void ApplyConfig()
    {
        if (_memoryOptMenuItem != null) _memoryOptMenuItem.Checked = _config.EnableMemoryOptimization;
        if (_roundedCornerMenuItem != null) _roundedCornerMenuItem.Checked = _config.EnableRoundedCornerMask;
        if (_autoClickMenuItem != null) _autoClickMenuItem.Checked = _config.EnableMouseAutoClick;
        if (_autoStartMenuItem != null) _autoStartMenuItem.Checked = _config.AutoStart;

        // 设置开机自启
        ApplyMemoryOptimization();
        ApplyAutoClick();
        ApplyRoundedCornerMask();
        if (_wallpaperActive && (!_config.EnableDesktopMiddleButtonSwitch || !_config.MiddleClickWallpaperMode)) LeaveWallpaper();
        if (_wallpaperActive) _wallpaperDesktop.SyncTaskbarPreference(_config.HideTaskbarWithDesktop == true);
        else _desktopVisibilityManager.SyncTaskbarPreference(_config.HideTaskbarWithDesktop == true);
        ScreenshotHistoryManager.CurrentConfig = _config;

        SceneConfig? activeScene = _config.Scenes.FirstOrDefault(scene => scene.Name == _config.ActiveSceneName);
        if (!_wallpaperActive && activeScene != null && _appliedSceneName != activeScene.Name)
        {
            _desktopVisibilityManager.SetHidden(activeScene.HideDesktopIcons, activeScene.HideTaskbar);
            _appliedSceneName = activeScene.Name;
        }

        // 自动最小化窗口
        if (_config.AutoMinimizeWindows)
        {
            _windowManager.StartAutoMinimize(_config.MinimizeDelaySeconds, _config.ProcessNamesToMinimize);
        }
        else
        {
            _windowManager.StopAutoMinimize();
        }

        Volatile.Write(ref _inputSettings, InputHookSettings.FromConfig(_config));
        // Create the UI dispatcher before the worker can post shortcut actions.
        _ = Handle;
        _inputThread ??= new InputHookThread(() =>
        {
            InstallMouseHook();
            InstallKeyboardHook();
            if (_mouseHookHandle == IntPtr.Zero || _keyboardHookHandle == IntPtr.Zero)
            {
                PostInputAction(() => ShowNotification("输入监听", "快捷键监听启动失败，请重新启动 Orbit。"));
                throw new InvalidOperationException("Could not install input hooks.");
            }
        }, UninstallInputHooks);
    }

    private void ApplyMemoryOptimization()
    {
        _memoryOptimizer?.Stop();
        _memoryOptimizer = null;

        if (_config.EnableMemoryOptimization)
        {
            _memoryOptimizer = new MemoryOptimizer(_config.MemoryOptimizationIntervalSeconds);
            _memoryOptimizer.Start();
        }
    }

    private void ApplyAutoClick()
    {
        _mouseClickSimulator?.Stop();
        _mouseClickSimulator = null;

        if (_config.EnableMouseAutoClick)
        {
            _mouseClickSimulator = new MouseClickSimulator(_config.ClickIntervalMs);
        }
    }

    private void ApplyRoundedCornerMask()
    {
        if (_config.EnableRoundedCornerMask)
        {
            if (_roundedCornerOverlay == null)
            {
                _roundedCornerOverlay = new RoundedCornerOverlay(
                    _config.CornerRadius,
                    _config.UseFixedCornerColor,
                    Color.FromArgb(_config.CornerFixedColorArgb));
                _roundedCornerOverlay.Show();
            }
            else
            {
                _roundedCornerOverlay.UpdateSettings(
                    _config.CornerRadius,
                    _config.UseFixedCornerColor,
                    Color.FromArgb(_config.CornerFixedColorArgb));
                _roundedCornerOverlay.Show();
            }
        }
        else
        {
            if (_roundedCornerOverlay != null)
            {
                _roundedCornerOverlay.Hide();
                _roundedCornerOverlay.Dispose();
                _roundedCornerOverlay = null;
            }
        }
    }

    private void PostInputAction(Action action)
    {
        if (_cleanupCompleted || !IsHandleCreated) return;
        try
        {
            BeginInvoke((MethodInvoker)(() =>
            {
                if (!_cleanupCompleted && !IsDisposed) action();
            }));
        }
        catch (InvalidOperationException) { } // Window is closing.
    }

    private void UninstallInputHooks()
    {
        if (_mouseHookHandle != IntPtr.Zero) NativeMethods.UnhookWindowsHookEx(_mouseHookHandle);
        if (_keyboardHookHandle != IntPtr.Zero) NativeMethods.UnhookWindowsHookEx(_keyboardHookHandle);
        _mouseHookHandle = _keyboardHookHandle = IntPtr.Zero;
        _pressedKeys.Clear();
    }

    private void InstallMouseHook()
    {
        if (_mouseHookHandle != IntPtr.Zero) return;

        _mouseHookProc = MouseHookCallback;
        using (var curProcess = System.Diagnostics.Process.GetCurrentProcess())
        using (var curModule = curProcess.MainModule)
        {
            if (curModule != null)
            {
                _mouseHookHandle = NativeMethods.SetWindowsHookEx(
                    NativeMethods.WH_MOUSE_LL,
                    _mouseHookProc,
                    NativeMethods.GetModuleHandle(curModule.ModuleName),
                    0);
            }
        }
    }

    private void InstallKeyboardHook()
    {
        if (_keyboardHookHandle != IntPtr.Zero) return;

        _keyboardHookProc = KeyboardHookCallback;
        using (var curProcess = System.Diagnostics.Process.GetCurrentProcess())
        using (var curModule = curProcess.MainModule)
        {
            if (curModule != null)
            {
                _keyboardHookHandle = NativeMethods.SetWindowsHookEx(
                    NativeMethods.WH_KEYBOARD_LL,
                    _keyboardHookProc,
                    NativeMethods.GetModuleHandle(curModule.ModuleName),
                    0);
            }
        }
    }

    private IntPtr MouseHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        // Mouse moves/wheel/up events take the allocation-free pass-through path.
        bool buttonDown = wParam == (IntPtr)NativeMethods.WM_LBUTTONDOWN ||
            wParam == (IntPtr)NativeMethods.WM_MBUTTONDOWN ||
            wParam == (IntPtr)NativeMethods.WM_RBUTTONDOWN ||
            wParam == (IntPtr)NativeMethods.WM_XBUTTONDOWN;
        if (nCode >= 0 && buttonDown && !_cleanupCompleted)
        {
            InputHookSettings settings = Volatile.Read(ref _inputSettings);
            var hookStruct = System.Runtime.InteropServices.Marshal.PtrToStructure<NativeMethods.MSLLHOOKSTRUCT>(lParam);

            if (_regionCaptureActive)
            {
                return NativeMethods.CallNextHookEx(_mouseHookHandle, nCode, wParam, lParam);
            }

            if (CheckScreenshotHotkey(settings, wParam, hookStruct))
            {
                return (IntPtr)1;
            }

            // 右键点击 - 经典菜单
            if (wParam == (IntPtr)NativeMethods.WM_RBUTTONDOWN && settings.RightClickClassicMenu)
            {
                IntPtr hWnd = NativeMethods.WindowFromPoint(hookStruct.pt);
                hWnd = WindowManager.GetRootWindow(hWnd);
                if (settings.OnlyDesktopTrigger)
                {
                    if (WindowManager.IsDesktopWindow(hWnd))
                    {
                        // 发送Shift+F10显示经典右键菜单
                        PostInputAction(() =>
                        {
                            NativeMethods.keybd_event(0x10, 0, 0, UIntPtr.Zero); // Shift down
                            NativeMethods.keybd_event(0x79, 0, 0, UIntPtr.Zero); // F10 down
                            NativeMethods.keybd_event(0x79, 0, NativeMethods.KEYEVENTF_KEYUP, UIntPtr.Zero); // F10 up
                            NativeMethods.keybd_event(0x10, 0, NativeMethods.KEYEVENTF_KEYUP, UIntPtr.Zero); // Shift up
                        });
                    }
                }
            }

            // 中键点击
            if (wParam == (IntPtr)NativeMethods.WM_MBUTTONDOWN)
            {
                IntPtr hWnd = NativeMethods.WindowFromPoint(hookStruct.pt);

                if (settings.EnableDesktopMiddleButtonSwitch && _desktopVisibilityManager.IsDesktopPoint(hookStruct.pt))
                {
                    PostInputAction(() =>
                    {
                        if (settings.MiddleClickWallpaperMode || _wallpaperActive) { ToggleWallpaper(); return; }
                        bool changed = _desktopVisibilityManager.Toggle(settings.HideTaskbarWithDesktop == true);
                        if (changed)
                        {
                            ShowNotification("桌面图标", _desktopVisibilityManager.IconsHidden ? "已隐藏" : "已显示");
                        }
                    });
                    return (IntPtr)1;
                }

                // 窗口双击置顶 - 对任何窗口有效
                if (settings.EnableWindowTopMostOnDoubleClick && hWnd != IntPtr.Zero)
                {
                    if (hWnd == _lastMiddleClickWindow &&
                        (DateTime.Now - _lastMiddleClickTime).TotalMilliseconds < SystemInformation.DoubleClickTime)
                    {
                        // 双击中键切换窗口置顶状态
                        PostInputAction(() =>
                        {
                            _windowManager.ToggleWindowTopMost(hWnd);
                            ShowNotification("窗口置顶", _windowManager.IsWindowTopMost(hWnd) ? "已置顶" : "已取消置顶");
                        });
                    }

                    _lastMiddleClickWindow = hWnd;
                    _lastMiddleClickTime = DateTime.Now;
                }
            }

        }

        return NativeMethods.CallNextHookEx(_mouseHookHandle, nCode, wParam, lParam);
    }

    private bool CheckScreenshotHotkey(InputHookSettings settings, IntPtr wParam, NativeMethods.MSLLHOOKSTRUCT hookStruct)
    {
        // 检查全屏截图
        if (settings.EnableScreenshotHotkey && IsHotkeyMatch(
            settings.ScreenshotHotkeyCtrl, settings.ScreenshotHotkeyAlt, settings.ScreenshotHotkeyShift,
            settings.ScreenshotHotkeyTab, settings.ScreenshotHotkeyWin, settings.ScreenshotHotkeyKeys,
            settings.ScreenshotHotkeyMouseLeft, settings.ScreenshotHotkeyMouseMiddle, settings.ScreenshotHotkeyMouseRight,
            settings.ScreenshotHotkeyMouseX1, settings.ScreenshotHotkeyMouseX2, wParam, hookStruct))
        {
            PostInputAction(() =>
            {
                bool copied = ScreenshotHelper.CaptureScreenToClipboard();
                ShowNotification("全屏截图", copied ? "截图已复制到剪贴板" : "复制失败，请稍后重试");
            });
            return true;
        }
        // 检查区域截图
        else if (settings.EnableRegionScreenshotHotkey && IsHotkeyMatch(
            settings.RegionScreenshotHotkeyCtrl, settings.RegionScreenshotHotkeyAlt, settings.RegionScreenshotHotkeyShift,
            settings.RegionScreenshotHotkeyTab, settings.RegionScreenshotHotkeyWin, settings.RegionScreenshotHotkeyKeys,
            settings.RegionScreenshotHotkeyMouseLeft, settings.RegionScreenshotHotkeyMouseMiddle, settings.RegionScreenshotHotkeyMouseRight,
            settings.RegionScreenshotHotkeyMouseX1, settings.RegionScreenshotHotkeyMouseX2, wParam, hookStruct))
        {
            PostInputAction(() =>
            {
                CaptureRegion();
            });
            return true;
        }

        return false;
    }

    private bool IsHotkeyMatch(bool needCtrl, bool needAlt, bool needShift, bool needTab, bool needWin, string needKeys,
        bool needMouseLeft, bool needMouseMiddle, bool needMouseRight, bool needMouseX1, bool needMouseX2,
        IntPtr mouseMsg, NativeMethods.MSLLHOOKSTRUCT hookStruct)
    {
        // 检查修饰键
        if (needCtrl && !IsAnyKeyPressed(0x11, 0xA2, 0xA3)) return false;
        if (needAlt && !IsAnyKeyPressed(0x12, 0xA4, 0xA5)) return false;
        if (needShift && !IsAnyKeyPressed(0x10, 0xA0, 0xA1)) return false;
        if (needTab && !_pressedKeys.Contains(0x09)) return false; // VK_TAB
        if (needWin && !IsAnyKeyPressed(0x5B, 0x5C)) return false;

        // 检查字母/数字键
        if (!string.IsNullOrWhiteSpace(needKeys))
        {
            var keys = needKeys.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            bool anyKeyPressed = false;
            foreach (var key in keys)
            {
                uint vk = GetVirtualKeyCode(key);
                if (vk > 0 && _pressedKeys.Contains(vk))
                {
                    anyKeyPressed = true;
                    break;
                }
            }
            if (!anyKeyPressed) return false;
        }

        bool anyMouseSelected = needMouseLeft || needMouseMiddle || needMouseRight || needMouseX1 || needMouseX2;
        if (!anyMouseSelected) return false;

        if (needMouseLeft && mouseMsg == (IntPtr)NativeMethods.WM_LBUTTONDOWN) return true;
        if (needMouseMiddle && mouseMsg == (IntPtr)NativeMethods.WM_MBUTTONDOWN) return true;
        if (needMouseRight && mouseMsg == (IntPtr)NativeMethods.WM_RBUTTONDOWN) return true;
        if (mouseMsg != (IntPtr)NativeMethods.WM_XBUTTONDOWN) return false;

        int xButton = (int)((hookStruct.mouseData >> 16) & 0xFFFF);
        return (needMouseX1 && xButton == NativeMethods.XBUTTON1) ||
               (needMouseX2 && xButton == NativeMethods.XBUTTON2);
    }

    private uint GetVirtualKeyCode(string key)
    {
        if (string.IsNullOrEmpty(key)) return 0;

        key = key.ToUpperInvariant().Trim();

        // 字母键 A-Z
        if (key.Length == 1 && key[0] >= 'A' && key[0] <= 'Z')
        {
            return (uint)key[0];
        }

        // 数字键 0-9
        if (key.Length == 1 && key[0] >= '0' && key[0] <= '9')
        {
            return (uint)key[0];
        }

        return 0;
    }

    private IntPtr KeyboardHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && !_cleanupCompleted)
        {
            InputHookSettings settings = Volatile.Read(ref _inputSettings);
            var hookStruct = System.Runtime.InteropServices.Marshal.PtrToStructure<NativeMethods.KBDLLHOOKSTRUCT>(lParam);

            // 跟踪按键状态
            if (wParam == (IntPtr)0x0100 || wParam == (IntPtr)0x0104) // WM_KEYDOWN || WM_SYSKEYDOWN
            {
                bool firstPress = _pressedKeys.Add(hookStruct.vkCode);
                if (firstPress && !_regionCaptureActive && CheckKeyboardScreenshotHotkey(settings, hookStruct.vkCode))
                {
                    return (IntPtr)1;
                }
            }
            else if (wParam == (IntPtr)0x0101 || wParam == (IntPtr)0x0105) // WM_KEYUP || WM_SYSKEYUP
            {
                _pressedKeys.Remove(hookStruct.vkCode);
            }

            if (_regionCaptureActive)
            {
                return NativeMethods.CallNextHookEx(_keyboardHookHandle, nCode, wParam, lParam);
            }

            // 检查连点切换键
            if (wParam == (IntPtr)0x0100 && settings.EnableMouseAutoClick)
            {
                if (TryParseKeyCode(settings.AutoClickToggleKey, out uint keyCode) && hookStruct.vkCode == keyCode)
                {
                    PostInputAction(() =>
                    {
                        if (_mouseClickSimulator == null) return;
                        _mouseClickSimulator.Toggle();
                        ShowNotification("鼠标连点", _mouseClickSimulator.IsRunning ? "已开启" : "已关闭");
                    });
                }
            }
        }

        return NativeMethods.CallNextHookEx(_keyboardHookHandle, nCode, wParam, lParam);
    }

    private bool CheckKeyboardScreenshotHotkey(InputHookSettings settings, uint pressedKey)
    {
        if (settings.EnableScreenshotHotkey &&
            !HasMouseButton(settings.ScreenshotHotkeyMouseLeft, settings.ScreenshotHotkeyMouseMiddle,
                settings.ScreenshotHotkeyMouseRight, settings.ScreenshotHotkeyMouseX1, settings.ScreenshotHotkeyMouseX2) &&
            IsKeyboardHotkeyMatch(settings.ScreenshotHotkeyCtrl, settings.ScreenshotHotkeyAlt,
                settings.ScreenshotHotkeyShift, settings.ScreenshotHotkeyTab, settings.ScreenshotHotkeyWin,
                settings.ScreenshotHotkeyKeys, pressedKey))
        {
            PostInputAction(() =>
            {
                bool copied = ScreenshotHelper.CaptureScreenToClipboard();
                ShowNotification("全屏截图", copied ? "截图已复制到剪贴板" : "复制失败，请稍后重试");
            });
            return true;
        }

        if (settings.EnableRegionScreenshotHotkey &&
            !HasMouseButton(settings.RegionScreenshotHotkeyMouseLeft, settings.RegionScreenshotHotkeyMouseMiddle,
                settings.RegionScreenshotHotkeyMouseRight, settings.RegionScreenshotHotkeyMouseX1, settings.RegionScreenshotHotkeyMouseX2) &&
            IsKeyboardHotkeyMatch(settings.RegionScreenshotHotkeyCtrl, settings.RegionScreenshotHotkeyAlt,
                settings.RegionScreenshotHotkeyShift, settings.RegionScreenshotHotkeyTab, settings.RegionScreenshotHotkeyWin,
                settings.RegionScreenshotHotkeyKeys, pressedKey))
        {
            PostInputAction(() =>
            {
                CaptureRegion();
            });
            return true;
        }

        return false;
    }

    private bool IsKeyboardHotkeyMatch(bool needCtrl, bool needAlt, bool needShift, bool needTab, bool needWin,
        string keys, uint pressedKey)
    {
        if (needCtrl && !IsAnyKeyPressed(0x11, 0xA2, 0xA3)) return false;
        if (needAlt && !IsAnyKeyPressed(0x12, 0xA4, 0xA5)) return false;
        if (needShift && !IsAnyKeyPressed(0x10, 0xA0, 0xA1)) return false;
        if (needTab && !_pressedKeys.Contains(0x09)) return false;
        if (needWin && !IsAnyKeyPressed(0x5B, 0x5C)) return false;
        if (string.IsNullOrWhiteSpace(keys)) return false;

        return keys.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(GetVirtualKeyCode)
            .Any(key => key != 0 && key == pressedKey);
    }

    private static bool HasMouseButton(params bool[] values) => values.Any(value => value);

    private bool IsAnyKeyPressed(params uint[] keyCodes) => keyCodes.Any(_pressedKeys.Contains);

    private void CaptureRegion()
    {
        if (_regionCaptureActive) return;
        _regionCaptureActive = true;
        try
        {
            if (ScreenshotHelper.CaptureRegionToClipboard())
            {
                ShowNotification("区域截图", "截图已复制到剪贴板");
            }
        }
        finally
        {
            _regionCaptureActive = false;
        }
    }

    private void ShowNotification(string title, string message)
    {
        _notifyIcon?.ShowBalloonTip(2000, title, message, ToolTipIcon.Info);
    }

    private bool TryParseKeyCode(string keyName, out uint keyCode)
    {
        keyCode = 0;
        if (string.IsNullOrEmpty(keyName) || keyName == "None") return false;

        // F键
        if (keyName.StartsWith("F") && int.TryParse(keyName.Substring(1), out int fNum) && fNum >= 1 && fNum <= 24)
        {
            keyCode = (uint)(0x70 + fNum - 1);
            return true;
        }

        return false;
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        // 最小化到托盘而不是关闭
        if (e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            Hide();
        }
        else
        {
            base.OnFormClosing(e);
        }
    }

    internal void Cleanup()
    {
        if (_cleanupCompleted) return;
        _cleanupCompleted = true;
        if (_wallpaperActive) LeaveWallpaper();
        _floatingBar?.Dispose();

        _inputThread?.Dispose();
        _inputThread = null;

        // 停止各种服务
        _memoryOptimizer?.Stop();
        _mouseClickSimulator?.Stop();
        _windowManager.StopAutoMinimize();
        _hotkeyManager?.Dispose();
        _desktopVisibilityManager.Restore();
        _applyDebounceTimer?.Dispose();
        _automationTimer?.Dispose();

        // 移除托盘图标
        if (_notifyIcon != null)
        {
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
        }
    }

    // UI相关方法
    private void LoadConfigToUI()
    {
        _loadingUi = true;
        // 行为设置
        chkAutoStart.Checked = _config.AutoStart;
        chkOnlyDesktopTrigger.Checked = _config.OnlyDesktopTrigger;
        chkRightClickMenu.Checked = _config.RightClickClassicMenu;
        chkAutoMinimize.Checked = _config.AutoMinimizeWindows;
        numMinimizeDelay.Value = _config.MinimizeDelaySeconds;
        txtProcessNames.Text = _config.ProcessNamesToMinimize;
        chkMemoryOptimization.Checked = _config.EnableMemoryOptimization;
        numMemoryInterval.Value = _config.MemoryOptimizationIntervalSeconds;
        chkRoundedCorner.Checked = _config.EnableRoundedCornerMask;
        numCornerRadius.Value = _config.CornerRadius;
        if (_chkFixedCornerColor != null) _chkFixedCornerColor.Checked = _config.UseFixedCornerColor;
        UpdateCornerColorButton();

        // 快捷键设置
        chkDesktopSwitch.Checked = _config.EnableDesktopMiddleButtonSwitch;
        _wallpaperOption.Checked = _config.MiddleClickWallpaperMode;
        if (_chkHideTaskbar != null) _chkHideTaskbar.Checked = _config.HideTaskbarWithDesktop == true;
        chkAutoClick.Checked = _config.EnableMouseAutoClick;
        cmbAutoClickKey.Text = _config.AutoClickToggleKey;
        numClickInterval.Value = _config.ClickIntervalMs;
        chkWindowTopMost.Checked = _config.EnableWindowTopMostOnDoubleClick;

        // 全屏截图快捷键
        chkScreenshotHotkey.Checked = _config.EnableScreenshotHotkey;
        chkSsCtrl.Checked = _config.ScreenshotHotkeyCtrl;
        chkSsAlt.Checked = _config.ScreenshotHotkeyAlt;
        chkSsShift.Checked = _config.ScreenshotHotkeyShift;
        chkSsTab.Checked = _config.ScreenshotHotkeyTab;
        chkSsWin.Checked = _config.ScreenshotHotkeyWin;
        txtSsKeys.Text = _config.ScreenshotHotkeyKeys;
        chkSsMouseLeft.Checked = _config.ScreenshotHotkeyMouseLeft;
        chkSsMouseMiddle.Checked = _config.ScreenshotHotkeyMouseMiddle;
        chkSsMouseRight.Checked = _config.ScreenshotHotkeyMouseRight;
        chkSsMouseX1.Checked = _config.ScreenshotHotkeyMouseX1;
        chkSsMouseX2.Checked = _config.ScreenshotHotkeyMouseX2;

        // 区域截图快捷键
        chkRegionScreenshot.Checked = _config.EnableRegionScreenshotHotkey;
        chkRsCtrl.Checked = _config.RegionScreenshotHotkeyCtrl;
        chkRsAlt.Checked = _config.RegionScreenshotHotkeyAlt;
        chkRsShift.Checked = _config.RegionScreenshotHotkeyShift;
        chkRsTab.Checked = _config.RegionScreenshotHotkeyTab;
        chkRsWin.Checked = _config.RegionScreenshotHotkeyWin;
        txtRsKeys.Text = _config.RegionScreenshotHotkeyKeys;
        chkRsMouseLeft.Checked = _config.RegionScreenshotHotkeyMouseLeft;
        chkRsMouseMiddle.Checked = _config.RegionScreenshotHotkeyMouseMiddle;
        chkRsMouseRight.Checked = _config.RegionScreenshotHotkeyMouseRight;
        chkRsMouseX1.Checked = _config.RegionScreenshotHotkeyMouseX1;
        chkRsMouseX2.Checked = _config.RegionScreenshotHotkeyMouseX2;

        cmbLanguage.Text = _config.Language;
        ApplyLanguage();
        _loadingUi = false;
    }

    private void SaveConfigFromUI()
    {
        bool autoStartChanged = _config.AutoStart != chkAutoStart.Checked;
        // 行为设置
        _config.AutoStart = chkAutoStart.Checked;
        _config.OnlyDesktopTrigger = chkOnlyDesktopTrigger.Checked;
        _config.RightClickClassicMenu = chkRightClickMenu.Checked;
        _config.AutoMinimizeWindows = chkAutoMinimize.Checked;
        _config.MinimizeDelaySeconds = (int)numMinimizeDelay.Value;
        _config.ProcessNamesToMinimize = txtProcessNames.Text;
        _config.EnableMemoryOptimization = chkMemoryOptimization.Checked;
        _config.MemoryOptimizationIntervalSeconds = (int)numMemoryInterval.Value;
        _config.EnableRoundedCornerMask = chkRoundedCorner.Checked;
        _config.CornerRadius = (int)numCornerRadius.Value;
        _config.UseFixedCornerColor = _chkFixedCornerColor?.Checked == true;

        // 快捷键设置
        _config.EnableDesktopMiddleButtonSwitch = chkDesktopSwitch.Checked;
        _config.MiddleClickWallpaperMode = _wallpaperOption.Checked;
        _config.HideTaskbarWithDesktop = _chkHideTaskbar?.Checked == true;
        _config.EnableMouseAutoClick = chkAutoClick.Checked;
        _config.AutoClickToggleKey = cmbAutoClickKey.Text;
        _config.ClickIntervalMs = (int)numClickInterval.Value;
        _config.EnableWindowTopMostOnDoubleClick = chkWindowTopMost.Checked;

        // 全屏截图快捷键
        _config.EnableScreenshotHotkey = chkScreenshotHotkey.Checked;
        _config.ScreenshotHotkeyCtrl = chkSsCtrl.Checked;
        _config.ScreenshotHotkeyAlt = chkSsAlt.Checked;
        _config.ScreenshotHotkeyShift = chkSsShift.Checked;
        _config.ScreenshotHotkeyTab = chkSsTab.Checked;
        _config.ScreenshotHotkeyWin = chkSsWin.Checked;
        _config.ScreenshotHotkeyKeys = txtSsKeys.Text;
        _config.ScreenshotHotkeyMouseLeft = chkSsMouseLeft.Checked;
        _config.ScreenshotHotkeyMouseMiddle = chkSsMouseMiddle.Checked;
        _config.ScreenshotHotkeyMouseRight = chkSsMouseRight.Checked;
        _config.ScreenshotHotkeyMouseX1 = chkSsMouseX1.Checked;
        _config.ScreenshotHotkeyMouseX2 = chkSsMouseX2.Checked;

        // 区域截图快捷键
        _config.EnableRegionScreenshotHotkey = chkRegionScreenshot.Checked;
        _config.RegionScreenshotHotkeyCtrl = chkRsCtrl.Checked;
        _config.RegionScreenshotHotkeyAlt = chkRsAlt.Checked;
        _config.RegionScreenshotHotkeyShift = chkRsShift.Checked;
        _config.RegionScreenshotHotkeyTab = chkRsTab.Checked;
        _config.RegionScreenshotHotkeyWin = chkRsWin.Checked;
        _config.RegionScreenshotHotkeyKeys = txtRsKeys.Text;
        _config.RegionScreenshotHotkeyMouseLeft = chkRsMouseLeft.Checked;
        _config.RegionScreenshotHotkeyMouseMiddle = chkRsMouseMiddle.Checked;
        _config.RegionScreenshotHotkeyMouseRight = chkRsMouseRight.Checked;
        _config.RegionScreenshotHotkeyMouseX1 = chkRsMouseX1.Checked;
        _config.RegionScreenshotHotkeyMouseX2 = chkRsMouseX2.Checked;

        _config.Language = cmbLanguage.Text;

        ConfigManager.Save(_config);
        if (autoStartChanged && !ConfigManager.SetAutoStart(_config.AutoStart))
        {
            ShowNotification("开机启动", "设置失败，请检查启动目录权限");
        }
        ApplyConfig();
    }

    private void btnSave_Click(object sender, EventArgs e)
    {
        SaveConfigFromUI();
    }

    private void ApplyVisualStyle()
    {
        SuspendLayout();
        Font = new Font("Microsoft YaHei UI", 9F);
        BackColor = PageColor;
        ForeColor = TextColor;
        DoubleBuffered = true;
        AutoScroll = false;
        MinimumSize = new Size(780, 680);
        Size = new Size(1180, 800);

        lblTitle.Font = new Font("Microsoft YaHei UI", 20F, FontStyle.Bold);
        lblTitle.ForeColor = TextColor;
        lblTitle.Text = AppBrand.DisplayName;

        foreach (GroupBox group in new[] { grpActions, grpHotkeys, grpScreenshot, grpRegionScreenshot })
        {
            group.BackColor = SurfaceColor;
            group.ForeColor = TextColor;
            group.Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold);
            group.Padding = new Padding(12);

            foreach (Control child in group.Controls)
            {
                child.Font = new Font("Microsoft YaHei UI", 9F);
                if (child is Label label) label.ForeColor = MutedTextColor;
                if (child is TextBox textBox)
                {
                    textBox.BorderStyle = BorderStyle.FixedSingle;
                    textBox.BackColor = Color.FromArgb(248, 250, 252);
                }
                if (child is ComboBox comboBox)
                {
                    comboBox.FlatStyle = FlatStyle.Flat;
                    comboBox.BackColor = Color.FromArgb(248, 250, 252);
                }
            }
        }

        cmbLanguage.FlatStyle = FlatStyle.Flat;
        cmbLanguage.BackColor = SurfaceColor;
        lblLanguage.ForeColor = MutedTextColor;

        btnSave.Visible = false;

        _chkHideTaskbar = new CheckBox
        {
            AutoSize = true,
            Text = "同时隐藏 Windows 任务栏",
            Font = new Font("Microsoft YaHei UI", 9F)
        };

        _chkFixedCornerColor = new CheckBox
        {
            AutoSize = true,
            Text = "使用固定遮罩颜色",
            Font = new Font("Microsoft YaHei UI", 9F)
        };
        _btnCornerColor = new Button
        {
            Tag = "ThemeColorPreview",
            Text = "选择颜色",
            Size = new Size(92, 30),
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand
        };
        _btnCornerColor.FlatAppearance.BorderColor = AppTheme.Border;
        _btnCornerColor.Click += (_, _) => SelectCornerColor();

        ConfigureResponsiveContent();

        ResumeLayout(false);
    }

    private void ConfigureResponsiveContent()
    {
        Controls.Remove(lblTitle);
        Controls.Remove(lblLanguage);
        Controls.Remove(cmbLanguage);
        Controls.Remove(grpActions);
        Controls.Remove(grpHotkeys);
        Controls.Remove(grpScreenshot);
        Controls.Remove(grpRegionScreenshot);

        _headerPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 82,
            Padding = new Padding(20, 12, 20, 8),
            BackColor = PageColor,
            ColumnCount = 3,
            RowCount = 1
        };
        _headerPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        _headerPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _headerPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 190));
        _headerPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        lblTitle.AutoSize = false;
        lblTitle.Dock = DockStyle.Fill;
        lblTitle.TextAlign = ContentAlignment.MiddleLeft;
        lblLanguage.Anchor = AnchorStyles.Right;
        cmbLanguage.Dock = DockStyle.Fill;
        cmbLanguage.Margin = new Padding(8, 12, 0, 12);
        var brand = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty };
        brand.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 48));
        brand.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        // An implicit AutoSize row can retain the table's initial preferred height
        // when translated title text triggers layout. Constrain both header rows
        // to their allocated space so the centered logo cannot drift or be clipped.
        brand.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        brand.Controls.Add(new PictureBox { Image = AppBrand.Logo, SizeMode = PictureBoxSizeMode.Zoom,
            Size = new Size(40, 40), Anchor = AnchorStyles.Left, Margin = Padding.Empty, AccessibleName = AppBrand.Name }, 0, 0);
        brand.Controls.Add(lblTitle, 1, 0);
        _headerPanel.Controls.Add(brand, 0, 0);
        _headerPanel.Controls.Add(lblLanguage, 1, 0);
        _headerPanel.Controls.Add(cmbLanguage, 2, 0);

        _contentPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            WrapContents = true,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(12, 4, 12, 18),
            BackColor = PageColor
        };

        BuildActionsLayout();
        BuildHotkeysLayout();
        BuildScreenshotLayout(grpScreenshot, chkScreenshotHotkey, lblScreenshotKeys,
            new[] { chkSsCtrl, chkSsAlt, chkSsShift, chkSsTab, chkSsWin }, txtSsKeys,
            lblScreenshotMouse, new[] { chkSsMouseLeft, chkSsMouseMiddle, chkSsMouseRight, chkSsMouseX1, chkSsMouseX2 });
        BuildScreenshotLayout(grpRegionScreenshot, chkRegionScreenshot, lblRegionKeys,
            new[] { chkRsCtrl, chkRsAlt, chkRsShift, chkRsTab, chkRsWin }, txtRsKeys,
            lblRegionMouse, new[] { chkRsMouseLeft, chkRsMouseMiddle, chkRsMouseRight, chkRsMouseX1, chkRsMouseX2 });

        _contentPanel.Controls.AddRange(new Control[] { grpActions, grpHotkeys, grpScreenshot, grpRegionScreenshot });

        _rootLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
            BackColor = PageColor
        };
        _rootLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        _rootLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 82));
        _rootLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _rootLayout.Controls.Add(_headerPanel, 0, 0);
        _rootLayout.Controls.Add(_contentPanel, 0, 1);
        Controls.Add(_rootLayout);

        Resize += (_, _) => LayoutResponsiveCards();
        _contentPanel.SizeChanged += (_, _) => LayoutResponsiveCards();
        LayoutResponsiveCards();
    }

    private void BuildActionsLayout()
    {
        var layout = CreateGroupLayout();
        AddFullRow(layout, chkAutoStart);
        AddFullRow(layout, chkOnlyDesktopTrigger);
        AddFullRow(layout, chkRightClickMenu);
        AddFullRow(layout, chkAutoMinimize);
        AddFullRow(layout, CreateLabeledRow(lblMinimizeDelay, numMinimizeDelay));
        AddFullRow(layout, lblProcessNames);
        AddFullRow(layout, txtProcessNames);
        AddFullRow(layout, chkMemoryOptimization);
        AddFullRow(layout, CreateLabeledRow(lblMemoryInterval, numMemoryInterval));
        AddFullRow(layout, chkRoundedCorner);
        AddFullRow(layout, CreateLabeledRow(lblCornerRadius, numCornerRadius));
        AddFullRow(layout, CreateFlowRow(_chkFixedCornerColor!, _btnCornerColor!));
        SetGroupLayout(grpActions, layout, 500);
    }

    private void BuildHotkeysLayout()
    {
        var layout = CreateGroupLayout();
        AddFullRow(layout, chkDesktopSwitch);
        AddFullRow(layout, _wallpaperOption);
        AddFullRow(layout, _chkHideTaskbar!);
        AddFullRow(layout, chkAutoClick);
        AddFullRow(layout, CreateFlowRow(lblAutoClickKey, cmbAutoClickKey, lblClickInterval, numClickInterval));
        AddFullRow(layout, chkWindowTopMost);
        SetGroupLayout(grpHotkeys, layout, 235);
    }

    private void BuildScreenshotLayout(GroupBox group, CheckBox enabled, Label modifierLabel,
        CheckBox[] modifiers, TextBox keys, Label mouseLabel, CheckBox[] mouseButtons)
    {
        var layout = CreateGroupLayout();
        keys.PlaceholderText = "A, 1";
        AddFullRow(layout, enabled);
        AddFullRow(layout, modifierLabel);
        AddFullRow(layout, CreateFlowRow(modifiers));
        AddFullRow(layout, keys);
        AddFullRow(layout, mouseLabel);
        AddFullRow(layout, CreateFlowRow(mouseButtons));
        SetGroupLayout(group, layout, 275);
    }

    private TableLayoutPanel CreateGroupLayout()
    {
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoScroll = false,
            ColumnCount = 1,
            Padding = new Padding(14, 10, 14, 12)
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        return layout;
    }

    private static void AddFullRow(TableLayoutPanel layout, Control control)
    {
        int row = layout.RowCount++;
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        control.Margin = new Padding(0, 4, 0, 4);
        control.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        if (control is TextBox) control.Dock = DockStyle.Top;
        layout.Controls.Add(control, 0, row);
    }

    private static TableLayoutPanel CreateLabeledRow(Control label, Control input)
    {
        var row = new TableLayoutPanel { AutoSize = true, Dock = DockStyle.Top, ColumnCount = 2, Margin = Padding.Empty };
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
        label.Anchor = AnchorStyles.Left;
        input.Dock = DockStyle.Fill;
        row.Controls.Add(label, 0, 0);
        row.Controls.Add(input, 1, 0);
        return row;
    }

    private static FlowLayoutPanel CreateFlowRow(params Control[] controls)
    {
        var row = new FlowLayoutPanel
        {
            AutoSize = true,
            Dock = DockStyle.Top,
            WrapContents = true,
            FlowDirection = FlowDirection.LeftToRight,
            Margin = Padding.Empty
        };
        foreach (Control control in controls)
        {
            control.Margin = new Padding(0, 2, 16, 2);
            row.Controls.Add(control);
        }
        return row;
    }

    private static void SetGroupLayout(GroupBox group, Control layout, int height)
    {
        group.Controls.Clear();
        group.Controls.Add(layout);
        group.Height = height;
        group.Margin = new Padding(8);
        group.Padding = new Padding(0);
    }

    private void LayoutResponsiveCards()
    {
        if (_contentPanel is null || _contentPanel.ClientSize.Width <= 0) return;
        int available = Math.Max(640, _contentPanel.ClientSize.Width - _contentPanel.Padding.Horizontal - 20);
        int columns = available >= 1500 ? 3 : available >= 900 ? 2 : 1;
        int cardWidth = Math.Max(420, (available - (columns * 16)) / columns);
        foreach (GroupBox group in new[] { grpActions, grpHotkeys, grpScreenshot, grpRegionScreenshot })
        {
            group.Width = cardWidth;
        }
        _contentPanel.PerformLayout();
    }

    private void WireImmediateApplyEvents()
    {
        _applyDebounceTimer = new System.Windows.Forms.Timer { Interval = 250 };
        _applyDebounceTimer.Tick += (_, _) =>
        {
            _applyDebounceTimer.Stop();
            ApplyUiChanges();
        };

        foreach (Control control in GetAllControls(this))
        {
            switch (control)
            {
                case CheckBox checkBox:
                    checkBox.CheckedChanged += (_, _) => ApplyUiChanges();
                    break;
                case NumericUpDown numeric:
                    numeric.ValueChanged += (_, _) => ApplyUiChanges();
                    break;
                case ComboBox comboBox:
                    comboBox.SelectedIndexChanged += (_, _) => ApplyUiChanges();
                    break;
                case TextBox textBox:
                    textBox.TextChanged += (_, _) =>
                    {
                        if (_loadingUi) return;
                        _applyDebounceTimer.Stop();
                        _applyDebounceTimer.Start();
                    };
                    break;
            }
        }

        _wallpaperOption.Enabled = chkDesktopSwitch.Checked;
        if (_chkHideTaskbar != null) _chkHideTaskbar.Enabled = chkDesktopSwitch.Checked;
        if (_chkFixedCornerColor != null) _btnCornerColor!.Enabled = _chkFixedCornerColor.Checked;
    }

    private void ApplyUiChanges()
    {
        if (_loadingUi) return;
        _wallpaperOption.Enabled = chkDesktopSwitch.Checked;
        if (_chkHideTaskbar != null) _chkHideTaskbar.Enabled = chkDesktopSwitch.Checked;
        if (_btnCornerColor != null) _btnCornerColor.Enabled = _chkFixedCornerColor?.Checked == true;
        SaveConfigFromUI();
        ApplyLanguage();
    }

    private static IEnumerable<Control> GetAllControls(Control parent)
    {
        foreach (Control control in parent.Controls)
        {
            yield return control;
            foreach (Control child in GetAllControls(control)) yield return child;
        }
    }

    private void SelectCornerColor()
    {
        using var dialog = new ColorDialog
        {
            Color = Color.FromArgb(_config.CornerFixedColorArgb),
            FullOpen = true
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        _config.CornerFixedColorArgb = dialog.Color.ToArgb();
        UpdateCornerColorButton();
        ConfigManager.Save(_config);
        ApplyRoundedCornerMask();
    }

    private void UpdateCornerColorButton()
    {
        if (_btnCornerColor is null) return;
        Color color = Color.FromArgb(_config.CornerFixedColorArgb);
        _btnCornerColor.BackColor = color;
        _btnCornerColor.ForeColor = color.GetBrightness() < 0.5f ? Color.White : Color.Black;
    }

    private void StartAutomationTimer()
    {
        _automationTimer = new System.Windows.Forms.Timer { Interval = 1500 };
        _automationTimer.Tick += (_, _) => RunAutomationTick();
        _automationTimer.Start();
    }

    private void RunAutomationTick()
    {
        try
        {
            if (!_wallpaperActive) { HandleIdleShowcase(); HandleAutomaticScenes(); }
            HandleFullscreenCornerMask();
        }
        catch
        {
            // Automation must never interrupt global hooks or the tray application.
        }
    }

    private void HandleIdleShowcase()
    {
        if (!_config.EnableIdleShowcase)
        {
            if (_idleShowcaseApplied)
            {
                _desktopVisibilityManager.SetHidden(false, false);
                _idleShowcaseApplied = false;
            }
            return;
        }

        var info = new NativeMethods.LASTINPUTINFO { cbSize = (uint)System.Runtime.InteropServices.Marshal.SizeOf<NativeMethods.LASTINPUTINFO>() };
        if (!NativeMethods.GetLastInputInfo(ref info)) return;
        uint idleMilliseconds = unchecked((uint)Environment.TickCount - info.dwTime);
        bool shouldHide = idleMilliseconds >= Math.Max(10, _config.IdleShowcaseSeconds) * 1000u;
        if (shouldHide == _idleShowcaseApplied) return;
        _desktopVisibilityManager.SetHidden(shouldHide, shouldHide && _config.HideTaskbarWithDesktop == true);
        _idleShowcaseApplied = shouldHide;
    }

    private void HandleAutomaticScenes()
    {
        IntPtr foreground = NativeMethods.GetForegroundWindow();
        NativeMethods.GetWindowThreadProcessId(foreground, out uint processId);
        string processName;
        try { processName = System.Diagnostics.Process.GetProcessById((int)processId).ProcessName; }
        catch { return; }

        AppSceneRule? rule = _config.AppSceneRules.FirstOrDefault(item =>
            string.Equals(Path.GetFileNameWithoutExtension(item.ProcessName), processName, StringComparison.OrdinalIgnoreCase));
        if (rule is null)
        {
            if (_lastAutoScene.Length == 0) return;
            _lastAutoScene = "";
            SceneConfig? fallback = _config.Scenes.FirstOrDefault(item => item.Name == "默认");
            if (fallback != null) ApplySceneAtRuntime(fallback);
            return;
        }
        if (rule.SceneName == _lastAutoScene) return;
        SceneConfig? scene = _config.Scenes.FirstOrDefault(item => item.Name == rule.SceneName);
        if (scene is null) return;

        _lastAutoScene = scene.Name;
        ApplySceneAtRuntime(scene);
    }

    private void ApplySceneAtRuntime(SceneConfig scene)
    {
        _appliedSceneName = scene.Name;
        _config.ActiveSceneName = scene.Name;
        _config.EnableRoundedCornerMask = scene.EnableCornerMask;
        _config.CornerRadius = scene.CornerRadius;
        _config.UseFixedCornerColor = scene.UseFixedCornerColor;
        _config.CornerFixedColorArgb = scene.CornerColorArgb;
        _config.EnableScreenshotHotkey = scene.EnableScreenshots;
        _config.EnableRegionScreenshotHotkey = scene.EnableScreenshots;
        _desktopVisibilityManager.SetHidden(scene.HideDesktopIcons, scene.HideTaskbar);
        ConfigManager.Save(_config);
        ApplyRoundedCornerMask();
        Volatile.Write(ref _inputSettings, InputHookSettings.FromConfig(_config));
    }

    private void HandleFullscreenCornerMask()
    {
        if (_roundedCornerOverlay is null || !_config.PauseCornerMaskForFullscreenApps) return;
        IntPtr foreground = NativeMethods.GetForegroundWindow();
        if (!NativeMethods.GetWindowRect(foreground, out NativeMethods.RECT rect)) return;
        Screen screen = Screen.FromHandle(foreground);
        bool fullscreen = rect.Left <= screen.Bounds.Left && rect.Top <= screen.Bounds.Top &&
                          rect.Right >= screen.Bounds.Right && rect.Bottom >= screen.Bounds.Bottom;
        if (foreground == Handle) fullscreen = false;
        if (fullscreen && _roundedCornerOverlay.Visible) _roundedCornerOverlay.Hide();
        else if (!fullscreen && !_roundedCornerOverlay.Visible) _roundedCornerOverlay.Show();
    }

    private void ApplyLanguage()
    {
        bool english = string.Equals(cmbLanguage.Text, "English", StringComparison.OrdinalIgnoreCase);
        Text = english ? "Orbit · Feature Center" : "星环 Orbit · 功能中心";
        lblTitle.Text = english ? AppBrand.Name : AppBrand.DisplayName;
        if (_notifyIcon != null) _notifyIcon.Text = english ? AppBrand.Name : AppBrand.DisplayName;
        lblLanguage.Text = english ? "Language" : "语言 / Language";
        _featureCenter?.UpdateConfiguration(_config);

        grpActions.Text = english ? "Behavior" : "行为";
        chkAutoStart.Text = english ? "Start with Windows" : "开机自启";
        chkOnlyDesktopTrigger.Text = english ? "Trigger only while pointer is on desktop" : "只在鼠标位于桌面时触发";
        chkRightClickMenu.Text = english ? "Open classic desktop menu on right-click" : "右键直接打开经典菜单";
        chkAutoMinimize.Text = english ? "Minimize selected apps after startup" : "开机自动最小化指定窗口";
        lblMinimizeDelay.Text = english ? "Delay (seconds):" : "持续时间(秒):";
        lblProcessNames.Text = english ? "Process names (comma-separated):" : "进程名(逗号分隔):";
        chkMemoryOptimization.Text = english ? "Trim memory working set" : "启用内存优化";
        lblMemoryInterval.Text = english ? "Trim interval (seconds):" : "优化间隔(秒):";
        chkRoundedCorner.Text = english ? "Enable desktop corner mask" : "启用桌面四角圆角遮罩";
        lblCornerRadius.Text = english ? "Corner radius:" : "桌面圆角半径:";
        if (_chkFixedCornerColor != null)
            _chkFixedCornerColor.Text = english ? "Use a fixed mask color" : "使用固定遮罩颜色";
        if (_btnCornerColor != null)
            _btnCornerColor.Text = english ? "Choose color" : "选择颜色";

        grpHotkeys.Text = english ? "Mouse and Hotkeys" : "快捷键功能";
        _wallpaperOption.Text = english ? "Wallpaper mode: also hide the session ball" : "壁纸模式：同时隐藏会话悬浮球";
        chkDesktopSwitch.Text = english ? "Middle-click desktop to hide icons" : "启用桌面中键切换";
        if (_chkHideTaskbar != null)
            _chkHideTaskbar.Text = english ? "Hide Windows taskbar at the same time" : "同时隐藏 Windows 任务栏";
        chkAutoClick.Text = english ? "Enable auto clicker" : "启用鼠标连点";
        lblAutoClickKey.Text = english ? "Toggle key:" : "连点开关键:";
        lblClickInterval.Text = english ? "Interval (ms):" : "点击间隔(ms):";
        chkWindowTopMost.Text = english ? "Middle-button double-click keeps window on top" : "启用窗口中键双击置顶";

        ApplyScreenshotLanguage(english, grpScreenshot, chkScreenshotHotkey, lblScreenshotKeys,
            txtSsKeys, lblScreenshotMouse, chkSsMouseLeft, chkSsMouseMiddle, chkSsMouseRight,
            chkSsMouseX1, chkSsMouseX2, true);
        ApplyScreenshotLanguage(english, grpRegionScreenshot, chkRegionScreenshot, lblRegionKeys,
            txtRsKeys, lblRegionMouse, chkRsMouseLeft, chkRsMouseMiddle, chkRsMouseRight,
            chkRsMouseX1, chkRsMouseX2, false);

        if (_memoryOptMenuItem != null) _memoryOptMenuItem.Text = english ? "Memory trim" : "内存优化";
        if (_roundedCornerMenuItem != null) _roundedCornerMenuItem.Text = english ? "Desktop corner mask" : "桌面圆角遮罩";
        if (_autoClickMenuItem != null) _autoClickMenuItem.Text = english ? "Auto clicker" : "鼠标连点";
        if (_autoStartMenuItem != null) _autoStartMenuItem.Text = english ? "Start with Windows" : "开机自启";
        if (_showWindowMenuItem != null) _showWindowMenuItem.Text = english ? "Show settings" : "显示主窗口";
        if (_exitMenuItem != null) _exitMenuItem.Text = english ? "Exit" : "退出";
        if (_sessionMonitorMenuItem != null) _sessionMonitorMenuItem.Text = english ? "Session monitor" : "会话监测";
        UpdateFloatingBarMenu();
        _floatingBar?.RefreshSettings();
    }

    private static void ApplyScreenshotLanguage(bool english, GroupBox group, CheckBox enabled,
        Label modifierLabel, TextBox keyBox, Label mouseLabel, CheckBox left, CheckBox middle,
        CheckBox right, CheckBox x1, CheckBox x2, bool fullScreen)
    {
        group.Text = english
            ? fullScreen ? "Full-screen Screenshot Hotkey" : "Region Screenshot Hotkey"
            : fullScreen ? "全屏截图快捷键" : "区域截图快捷键";
        enabled.Text = english
            ? fullScreen ? "Enable full-screen screenshots" : "Enable region screenshots"
            : fullScreen ? "启用全屏截图" : "启用区域截图";
        modifierLabel.Text = english ? "Modifiers:" : "修饰键：";
        keyBox.PlaceholderText = english ? "Optional letter/number keys, e.g. A, 1" : "可选字母/数字键，例如 A, 1";
        mouseLabel.Text = english ? "Mouse button:" : "鼠标按键：";
        left.Text = english ? "Left" : "左键";
        middle.Text = english ? "Middle" : "中键";
        right.Text = english ? "Right" : "右键";
        x1.Text = english ? "Side 1" : "侧键1";
        x2.Text = english ? "Side 2" : "侧键2";
    }
}
