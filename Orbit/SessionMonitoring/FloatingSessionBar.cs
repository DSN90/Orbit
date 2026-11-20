using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Text;

namespace Orbit.SessionMonitoring;

/// <summary>A small non-modal monitor. Its own reader keeps working while the main window is hidden.</summary>
public sealed class FloatingSessionBar : Form
{
    private readonly Func<Config> _getConfig;
    private readonly Action _save, _openMonitor;
    private readonly SessionMonitorService _service = new();
    private readonly CancellationTokenSource _lifetime = new();
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 500 };
    private readonly FloatingMetricRotation _rotation = new();
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly System.Windows.Forms.Timer _animationTimer = new() { Interval = 25 };
    private FloatingBallDetailsForm? _details;
    private readonly SessionAlertTracker _alerts = new();
    private readonly Queue<SessionNotice> _pending = new();
    private readonly Queue<SessionNotice> _recent = new();
    private SessionNotice? _notice;
    private TimeSpan _until;
    private int _noticeRevision;
    private FloatingMetric? _previousMetric;
    private TimeSpan _animationStart;
    private bool _dragged;
    private string _identity = "";
    private readonly ToolTip _tips = new() { AutoPopDelay = 20000 };
    private readonly ContextMenuStrip _menu = new();
    private readonly Dictionary<(IntPtr, uint), string> _windowBindings = new();
    private IReadOnlyList<SessionSnapshot> _sessions = Array.Empty<SessionSnapshot>();
    private SessionSnapshot? _selected;
    private FloatingBarCustomizationForm? _customization;
    private Config? _customizationConfig;
    private string _customizationLanguage = "";
    private Task? _scan;
    private DateTime _nextScan;
    private bool _reading;
    private string _readError = "", _reason = "selected", _renderKey = "";
    private IntPtr _externalWindow;
    private uint _externalProcessId;
    private string _externalProcess = "", _externalTitle = "";
    private Point? _dragOrigin;
    private Point _dragLocation;

    public FloatingSessionBar(Func<Config> getConfig, Action save, Action openMonitor)
    {
        _getConfig = getConfig; _save = save; _openMonitor = openMonitor;
        Text = "星环 Orbit · 会话悬浮球";
        Icon = AppBrand.Icon;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.Dpi;
        DoubleBuffered = true;
        Cursor = Cursors.Hand;
        _animationTimer.Tick += (_, _) =>
        {
            if ((_clock.Elapsed - _animationStart).TotalMilliseconds >= 220) _animationTimer.Stop();
            Invalidate();
        };
        ContextMenuStrip = _menu;
        _menu.Opening += (_, _) => BuildMenu();
        _timer.Tick += (_, _) => TickMonitor();
        VisibleChanged += (_, _) =>
        {
            if (Visible) { _timer.Start(); TickMonitor(); }
            else { ResetAlerts(); _timer.Stop(); _animationTimer.Stop(); _details?.Hide(); }
        };
        Shown += (_, _) =>
        {
            var settings = Settings;
            Rectangle area = Screen.FromPoint(Cursor.Position).WorkingArea;
            Location = settings.Left.HasValue && settings.Top.HasValue
                ? new Point(settings.Left.Value, settings.Top.Value)
                : new Point(area.Right - Width - 24, area.Top + 24);
            KeepOnScreen();
        };
        SizeChanged += (_, _) => UpdateRoundRegion();
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged += DisplaySettingsChanged;
        RefreshSettings();
    }

    private Config Config => _getConfig();
    private FloatingBarSettings Settings => Config.SessionFloatingBar ??= new();
    private bool English => Config.Language == "English";
    private string T(string zh, string en) => English ? en : zh;
    protected override bool ShowWithoutActivation => true;
    protected override CreateParams CreateParams
    {
        get { CreateParams cp = base.CreateParams; cp.ExStyle |= 0x80; return cp; } // Tool window, no taskbar/Alt-Tab entry.
    }

    public void RefreshSettings()
    {
        if (_customization is { IsDisposed: false } &&
            (!ReferenceEquals(_customizationConfig, Config) || _customizationLanguage != Config.Language)) _customization.Close();
        if (!Settings.SessionAlerts) ResetAlerts();
        Text = T("星环 Orbit · 会话悬浮球", "Orbit · Session Ball");
        TopMost = Settings.TopMost;
        if (_details is { IsDisposed: false }) { _details.TopMost = TopMost; _details.Opacity = Math.Clamp(Settings.OpacityPercent, 50, 100) / 100d; }
        Opacity = Math.Clamp(Settings.OpacityPercent, 50, 100) / 100d;
        _rotation.Configure(Settings.VisibleFields, Settings.RotationIntervalSeconds, _clock.Elapsed);
        _renderKey = "";
        RenderBar();
    }

    public void ShowCustomization()
    {
        if (_customization is null || _customization.IsDisposed)
        {
            _customization = new FloatingBarCustomizationForm(_getConfig, () => _sessions, () => { _save(); RefreshSettings(); TickMonitor(); });
            _customizationConfig = Config;
            _customizationLanguage = Config.Language;
        }
        _customization.Show();
        _customization.Activate();
    }

    private void TickMonitor()
    {
        if (_lifetime.IsCancellationRequested) return;
        if (!Visible) return;
        AdvanceNotice();
        CaptureForegroundWindow();
        SelectSession();
        _rotation.Configure(Settings.VisibleFields, Settings.RotationIntervalSeconds, _clock.Elapsed);
        FloatingMetric? previous = _rotation.Current;
        if (_rotation.Advance(_clock.Elapsed, _details?.Visible == true || _menu.Visible || _dragOrigin != null))
        {
            _previousMetric = previous; _animationStart = _clock.Elapsed; _animationTimer.Start();
        }
        RenderBar();
        if (!_reading && DateTime.UtcNow >= _nextScan) _scan = RefreshDataAsync();
    }

    private void CaptureForegroundWindow()
    {
        IntPtr window = NativeMethods.GetForegroundWindow();
        if (window == IntPtr.Zero) return;
        NativeMethods.GetWindowThreadProcessId(window, out uint processId);
        if (processId == Environment.ProcessId) return;
        var title = new StringBuilder(1024);
        NativeMethods.GetWindowText(window, title, title.Capacity);
        try
        {
            using Process process = Process.GetProcessById((int)processId);
            _externalWindow = window; _externalProcessId = processId;
            _externalProcess = process.ProcessName; _externalTitle = title.ToString();
        }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception) { }
    }

    private async Task RefreshDataAsync()
    {
        _reading = true;
        try
        {
            SessionScanResult result = await _service.ScanAsync(SessionMonitorPaths.Options(Config), _lifetime.Token);
            if (_lifetime.IsCancellationRequested || IsDisposed) return;
            _sessions = result.Sessions;
            if (Visible && Settings.SessionAlerts)
            {
                foreach (var notice in _alerts.Observe(_sessions, Config.SessionMonitorWarningPercent, Config.SessionMonitorCriticalPercent))
                {
                    if (_pending.Count >= 8) _pending.Dequeue();
                    if (_recent.Count >= 8) _recent.Dequeue();
                    _pending.Enqueue(notice); _recent.Enqueue(notice); _noticeRevision++;
                }
                AdvanceNotice();
            }
            _readError = string.Join("; ", result.Sources.Where(s => s.Error != null).Select(s => s.Error));
            SelectSession(); RenderBar();
        }
        catch (OperationCanceledException) { }
        catch (Exception e) { _readError = e.Message; if (!IsDisposed && !_lifetime.IsCancellationRequested) { _selected = null; RenderBar(); } }
        finally { _reading = false; _nextScan = DateTime.UtcNow.AddSeconds(2); }
    }

    private void ResetAlerts()
    {
        _alerts.Reset(); _pending.Clear(); _recent.Clear(); _notice = null; _noticeRevision++;
    }

    private void AdvanceNotice()
    {
        if (_notice != null && _clock.Elapsed < _until) return;
        if (_pending.TryDequeue(out var next))
        { _notice = next; _until = _clock.Elapsed + TimeSpan.FromSeconds(3); _noticeRevision++; }
        else if (_notice != null) { _notice = null; _noticeRevision++; }
    }

    private string NoticeText(SessionNotice n) => (n.Kind switch {
        NoticeKind.Critical => T("上下文红线", "Critical"), NoticeKind.Warning => T("上下文黄线", "Warning"),
        NoticeKind.Compact => T("已压缩", "Compacted"), _ => T("本轮完成", "Turn done")
    }) + (n.Count > 1 ? $" ×{n.Count}" : "");

    private string RecentNotices() => string.Join(Environment.NewLine, _recent.Reverse().Select(n =>
        $"{NoticeText(n)} · {n.Project} · {n.Provider} · {n.SessionId[..Math.Min(8, n.SessionId.Length)]}"));

    private void SelectSession()
    {
        string path;
        switch (Settings.FollowMode)
        {
            case FloatingSessionMode.Foreground:
                if (_windowBindings.TryGetValue((_externalWindow, _externalProcessId), out path!))
                {
                    _selected = _sessions.FirstOrDefault(s => s.FilePath.Equals(path, StringComparison.OrdinalIgnoreCase));
                    _reason = _selected == null ? "missing" : "bound";
                }
                else
                {
                    ForegroundSessionMatch match = ForegroundSessionMatcher.Match(_sessions, _externalProcess, _externalTitle);
                    _selected = match.Session; _reason = match.Reason;
                }
                break;
            default:
                path = Settings.FollowMode == FloatingSessionMode.Pinned || SessionSelectionState.CurrentFilePath.Length == 0
                    ? Settings.PinnedSessionPath : SessionSelectionState.CurrentFilePath;
                _selected = _sessions.FirstOrDefault(s => s.FilePath.Equals(path, StringComparison.OrdinalIgnoreCase));
                _reason = Settings.FollowMode == FloatingSessionMode.Pinned ? "pinned" : "selected";
                if (path.Length == 0 && Settings.FollowMode == FloatingSessionMode.Selected)
                { _selected = _sessions.FirstOrDefault(s => !s.IsSubagent); _reason = "latest"; }
                break;
        }
    }

    private void RenderBar()
    {
        string mode = _reason switch
        {
            "latest" => T("最近更新", "Latest update"), "pinned" => T("固定", "Pinned"), "bound" => T("窗口绑定", "Bound"),
            "id" or "project" => T("前台匹配", "Window match"), _ => T("所选", "Selected")
        };
        _identity = _selected == null ? _reason switch
        {
            "ambiguous" => T("多个会话，请选择或绑定", "Multiple sessions; choose or bind"),
            "unsupported" => T("当前窗口未匹配会话", "No session matched"),
            _ => T("等待所选会话", "Waiting for session")
        } : $"{(_selected.Provider == AgentProvider.Codex ? "Codex" : "Claude")} · {ShortProject(_selected)} · {mode}";
        var fields = Settings.VisibleFields;
        string signature = $"{_noticeRevision}|{English}|{Settings.LightTheme}|{Settings.FontSize}|{Settings.Diameter}|{_identity}|{_selected?.FilePath}|{_selected?.UpdatedAt}|{_readError}|{_rotation.Index}|{_selected?.GetAlert(Config.SessionMonitorWarningPercent, Config.SessionMonitorCriticalPercent)}|" +
            string.Join('|', fields.Select(f => $"{f}:{FloatingMetricText.Value(f, _selected, English)}"));
        if (_renderKey == signature) return;
        _renderKey = signature;
        BackColor = Settings.LightTheme ? Color.FromArgb(245, 248, 252) : Color.FromArgb(24, 30, 43);
        ForeColor = Settings.LightTheme ? Color.FromArgb(30, 41, 59) : Color.FromArgb(230, 237, 247);
        int diameter = Scale(Settings.Diameter);
        if (ClientSize != new Size(diameter, diameter)) ClientSize = new Size(diameter, diameter);
        AccessibleName = T("会话悬浮球", "Session ball");
        AccessibleDescription = _identity + " · " + (_rotation.Current is FloatingMetric metric
            ? FloatingMetricText.Title(metric, English) + " " + FloatingMetricText.Value(metric, _selected, English) : T("未勾选指标", "No fields selected"));
        _tips.SetToolTip(this, _identity + "\n" + SessionDetails());
        Invalidate();
        if (_dragOrigin == null) KeepOnScreen();
        if (_details?.Visible == true)
        {
            _details.Render(_identity, _selected, fields, English, Settings.LightTheme, Settings.FontSize, SessionDetails(), RecentNotices());
            PositionDetails();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float inset = BallScale(3);
        var circle = new RectangleF(inset, inset, ClientSize.Width - inset * 2 - 1, ClientSize.Height - inset * 2 - 1);
        Color gradientTop = Settings.LightTheme ? Color.White : Color.FromArgb(43, 54, 76);
        using (var fill = new LinearGradientBrush(circle, gradientTop, BackColor, 90f)) g.FillEllipse(fill, circle);
        Color accent = ContextColor(_selected?.GetAlert(Config.SessionMonitorWarningPercent, Config.SessionMonitorCriticalPercent) ?? ContextAlert.Unknown);
        if (_notice != null) accent = _notice.Kind switch { NoticeKind.Critical => AppTheme.Red, NoticeKind.Warning => AppTheme.Yellow, _ => AppTheme.Green };
        using (var track = new Pen(Settings.LightTheme ? Color.FromArgb(220, 228, 239) : Color.FromArgb(66, 79, 100), BallScale(3))) g.DrawEllipse(track, circle);
        using (var ring = new Pen(accent, BallScale(3)) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            g.DrawArc(ring, circle, -90, _notice != null ? 360 : (float)(360 * Math.Clamp(_selected?.ContextRatio ?? 0, 0, 1)));
        using var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        using var smallFont = new Font("Microsoft YaHei UI", Math.Max(7.5f, 8F * Settings.Diameter / 112f));
        using var muted = new SolidBrush(Settings.LightTheme ? Color.FromArgb(100, 116, 139) : Color.FromArgb(151, 170, 196));
        string provider = _selected == null ? AppBrand.Name : _selected.Provider == AgentProvider.Codex ? "Codex" : "Claude";
        if (_notice != null) provider = _notice.Provider == AgentProvider.Codex ? "Codex" : "Claude";
        g.DrawString(provider, smallFont, muted, new RectangleF(BallScale(14), BallScale(15), Width - BallScale(28), BallScale(17)), center);
        if (_notice != null)
        {
            using var brush = new SolidBrush(accent);
            using var noticeFont = new Font(smallFont, FontStyle.Bold);
            g.DrawString(NoticeText(_notice), noticeFont, brush, new RectangleF(BallScale(4), BallScale(32), Width - BallScale(8), BallScale(25)), center);
            g.DrawString(_notice.Project.Length == 0 ? _notice.SessionId : _notice.Project, smallFont, muted, new RectangleF(BallScale(9), BallScale(56), Width - BallScale(18), BallScale(23)), center);
            g.DrawString("+", smallFont, muted, new RectangleF(0, BallScale(84), Width, BallScale(15)), center);
            return;
        }
        GraphicsState clip = g.Save();
        g.SetClip(new Rectangle(BallScale(10), BallScale(34), Width - BallScale(20), BallScale(48)));
        double progress = _animationTimer.Enabled ? Math.Clamp((_clock.Elapsed - _animationStart).TotalMilliseconds / 220d, 0, 1) : 1;
        if (progress < 1) DrawMetric(g, _previousMetric, (float)(-progress * BallScale(48)), center);
        DrawMetric(g, _rotation.Current, (float)((1 - progress) * BallScale(48)), center);
        g.Restore(clip);
        string footer = Settings.VisibleFields.Count == 0 ? "≡" : $"{_rotation.Index + 1}/{Settings.VisibleFields.Count}  ·  {(_details?.Visible == true ? "−" : "+")}";
        g.DrawString(footer, smallFont, muted, new RectangleF(BallScale(15), BallScale(86), Width - BallScale(30), BallScale(15)), center);
    }

    private void DrawMetric(Graphics g, FloatingMetric? field, float offset, StringFormat format)
    {
        string title = field.HasValue ? FloatingMetricText.Title(field.Value, English) : T("右键设置", "Right-click settings");
        string value = field.HasValue ? FloatingMetricText.Value(field.Value, _selected, English) : "—";
        using var titleFont = new Font("Microsoft YaHei UI", Math.Max(7.5f, 8F * Settings.Diameter / 112f));
        using var titleBrush = new SolidBrush(Settings.LightTheme ? Color.FromArgb(100, 116, 139) : Color.FromArgb(151, 170, 196));
        Color color = field is FloatingMetric.Context or FloatingMetric.ContextTokens
            ? ContextColor(_selected?.GetAlert(Config.SessionMonitorWarningPercent, Config.SessionMonitorCriticalPercent) ?? ContextAlert.Unknown) : ForeColor;
        using var brush = new SolidBrush(color);
        g.DrawString(title, titleFont, titleBrush, new RectangleF(BallScale(12), BallScale(34) + offset, Width - BallScale(24), BallScale(19)), format);
        float fontSize = Math.Clamp((Settings.FontSize + 2) * Settings.Diameter / 112f, 8.5f, 16);
        float available = Width - BallScale(24);
        while (fontSize > 8)
        {
            using var candidate = new Font("Microsoft YaHei UI", fontSize, FontStyle.Bold);
            if (g.MeasureString(value, candidate).Width <= available) break;
            fontSize -= .5f;
        }
        using var valueFont = new Font("Microsoft YaHei UI", Math.Max(8, fontSize), FontStyle.Bold);
        g.DrawString(value, valueFont, brush, new RectangleF(BallScale(12), BallScale(53) + offset, Width - BallScale(24), BallScale(27)), format);
    }

    private int BallScale(int value) => (int)Math.Round(value * ClientSize.Width / 112d);

    private int Scale(int value) => (int)Math.Round(value * DeviceDpi / 96d);

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        _dragOrigin = Cursor.Position; _dragLocation = Location; _dragged = false; Capture = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_dragOrigin is not Point origin) return;
        Point current = Cursor.Position;
        if (Math.Abs(current.X - origin.X) >= SystemInformation.DragSize.Width / 2 ||
            Math.Abs(current.Y - origin.Y) >= SystemInformation.DragSize.Height / 2) _dragged = true;
        if (!_dragged) return;
        Location = new Point(_dragLocation.X + current.X - origin.X, _dragLocation.Y + current.Y - origin.Y);
        PositionDetails();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left || _dragOrigin == null) return;
        bool dragged = _dragged;
        _dragOrigin = null; Capture = false;
        if (dragged)
        {
            KeepOnScreen(); Settings.Left = Left; Settings.Top = Top; _save(); PositionDetails();
        }
        else ToggleDetails();
    }

    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        base.OnMouseCaptureChanged(e);
        if (!Capture) _dragOrigin = null;
    }

    private void ToggleDetails()
    {
        if (_details?.Visible == true) { _details.Hide(); Invalidate(); return; }
        if (_details == null || _details.IsDisposed)
        {
            _details = new FloatingBallDetailsForm(ShowCustomization, _openMonitor);
            _details.VisibleChanged += (_, _) => Invalidate();
        }
        _details.TopMost = TopMost;
        _details.Opacity = Opacity;
        _details.Render(_identity, _selected, Settings.VisibleFields, English, Settings.LightTheme, Settings.FontSize, SessionDetails(), RecentNotices());
        PositionDetails();
        _details.Show(this);
        Invalidate();
    }

    private void PositionDetails()
    {
        if (_details == null || _details.IsDisposed) return;
        Rectangle area = Screen.FromRectangle(Bounds).WorkingArea;
        int x = Right + Scale(8);
        if (x + _details.Width > area.Right) x = Left - _details.Width - Scale(8);
        _details.Location = new Point(Math.Clamp(x, area.Left, Math.Max(area.Left, area.Right - _details.Width)),
            Math.Clamp(Top, area.Top, Math.Max(area.Top, area.Bottom - _details.Height)));
    }

    private void BuildMenu()
    {
        foreach (ToolStripItem item in _menu.Items.Cast<ToolStripItem>().ToArray()) item.Dispose();
        _menu.Items.Clear();
        _menu.Items.Add(T("打开会话监测", "Open session monitor"), null, (_, _) => _openMonitor());
        _menu.Items.Add(T("自定义悬浮球…", "Customize ball…"), null, (_, _) => ShowCustomization());
        var follow = new ToolStripMenuItem(T("会话跟随方式", "Follow mode"));
        foreach (FloatingSessionMode mode in Enum.GetValues<FloatingSessionMode>())
        {
            string title = mode switch { FloatingSessionMode.Selected => T("跟随主窗口所选会话", "Main window selection"), FloatingSessionMode.Foreground => T("跟随前台窗口", "Foreground window"), _ => T("固定会话", "Pinned session") };
            var item = new ToolStripMenuItem(title) { Checked = Settings.FollowMode == mode };
            item.Click += (_, _) => { if (mode == FloatingSessionMode.Pinned && _selected != null) Settings.PinnedSessionPath = _selected.FilePath; Settings.FollowMode = mode; _save(); TickMonitor(); };
            follow.DropDownItems.Add(item);
        }
        _menu.Items.Add(follow);
        var sessions = new ToolStripMenuItem(T("选择并固定会话", "Choose and pin session"));
        foreach (SessionSnapshot session in _sessions.Where(s => !s.IsSubagent))
        {
            string id = session.SessionId.Length > 8 ? session.SessionId[..8] : session.SessionId;
            var item = new ToolStripMenuItem($"{session.Provider} · {ShortProject(session)} · {id} · {session.UpdatedAt?.ToLocalTime():MM-dd HH:mm}") { Checked = session.FilePath == _selected?.FilePath, ToolTipText = session.ProjectDirectory + Environment.NewLine + session.SessionId };
            item.Click += (_, _) => { Settings.PinnedSessionPath = session.FilePath; Settings.FollowMode = FloatingSessionMode.Pinned; _save(); TickMonitor(); };
            sessions.DropDownItems.Add(item);
        }
        _menu.Items.Add(sessions);
        string selectedPath = SessionSelectionState.CurrentFilePath;
        IntPtr bindWindow = _externalWindow; uint bindProcess = _externalProcessId;
        var bind = new ToolStripMenuItem(T("将所选会话绑定到上一个前台窗口", "Bind selected session to last foreground window"))
        { Enabled = selectedPath.Length > 0 && bindWindow != IntPtr.Zero, ToolTipText = _externalTitle };
        bind.Click += (_, _) => { _windowBindings[(bindWindow, bindProcess)] = selectedPath; Settings.FollowMode = FloatingSessionMode.Foreground; _save(); TickMonitor(); };
        _menu.Items.Add(bind);
        var top = new ToolStripMenuItem(T("保持置顶", "Always on top")) { Checked = Settings.TopMost };
        top.Click += (_, _) => { Settings.TopMost = !Settings.TopMost; _save(); RefreshSettings(); };
        _menu.Items.Add(top);
        _menu.Items.Add(T("重置位置", "Reset position"), null, (_, _) =>
        {
            Rectangle area = Screen.FromPoint(Cursor.Position).WorkingArea;
            Location = new Point(area.Right - Width - 24, area.Top + 24); KeepOnScreen();
            Settings.Left = Left; Settings.Top = Top; _save();
        });
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add(T("隐藏悬浮球", "Hide ball"), null, (_, _) => Hide());
        AppTheme.Apply(_menu, Settings.LightTheme);
    }

    private string SessionDetails()
    {
        if (_selected == null) return T("未找到唯一会话。可在主窗口选中会话，或在菜单中固定/绑定；不会用最近日志冒充当前窗口。", "No unique match. Select a session in the main window, or pin/bind one in the menu.") + Environment.NewLine + _readError;
        var s = _selected;
        return $"{s.Provider} · {s.SessionId}\n{s.ProjectDirectory}\n" +
            T("累计：", "Total: ") + $"{s.TotalUsage?.Total:N0}\n" +
            T("上下文：", "Context: ") + $"{s.ContextUsed:N0} / {s.ContextCapacity:N0}" + (s.CapacityIsOverride ? T("（手动容量）", " (manual capacity)") : "") + "\n" +
            T("最近更新：", "Last usage: ") + s.UpdatedAt?.ToLocalTime().ToString("MM-dd HH:mm:ss") + "\n" +
            (s.SpeedSource == "turn_average" ? T("≈ 速度为整轮平均，含工具和推理等待。\n", "≈ Speed is a whole-turn average including waits.\n") : "") +
            (!s.OutputTokensPerSecond.HasValue ? T("缺少可靠计时，速度显示为 —。\n", "No reliable timing; speed is shown as —.\n") : "") +
            (!s.AutomaticCompactions.HasValue ? T("? 日志未区分自动/手动压缩。\n", "? Logs do not classify compaction triggers.\n") : "") +
            (s.IsReadingHistory ? T("… 历史读取中，数值尚不完整。\n", "… Loading history; values incomplete.\n") : "") +
            (s.ContextIsStale ? T("压缩后等待新的上下文记录。\n", "Waiting for fresh context after compaction.\n") : "") +
            (s.ReadError ?? "") + "\n" + T("左键展开/收起 · 拖动移动 · 右键设置", "Click to expand/collapse · Drag to move · Right-click settings");
    }

    private static string ShortProject(SessionSnapshot session)
    {
        string project = Path.GetFileName(session.ProjectDirectory.TrimEnd('/', '\\'));
        return project.Length > 0 ? project : session.SessionId.Length > 8 ? session.SessionId[..8] : session.SessionId;
    }

    private static Color ContextColor(ContextAlert alert) => alert switch
    {
        ContextAlert.Green => AppTheme.Green, ContextAlert.Yellow => AppTheme.Yellow,
        ContextAlert.Red => AppTheme.Red, _ => Color.FromArgb(130, 147, 167)
    };

    private void KeepOnScreen()
    {
        Rectangle area = Screen.FromRectangle(Bounds).WorkingArea;
        Location = new Point(Math.Clamp(Left, area.Left, Math.Max(area.Left, area.Right - Width)), Math.Clamp(Top, area.Top, Math.Max(area.Top, area.Bottom - Height)));
    }

    private void UpdateRoundRegion()
    {
        if (Width < 24 || Height < 24) return;
        using var path = new GraphicsPath();
        path.AddEllipse(0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
        Region? old = Region; Region = new Region(path); old?.Dispose();
    }

    private void DisplaySettingsChanged(object? sender, EventArgs e)
    {
        if (!IsDisposed && IsHandleCreated) BeginInvoke((Action)(() => { if (!IsDisposed) { _renderKey = ""; RenderBar(); } }));
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && !_lifetime.IsCancellationRequested)
        {
            Microsoft.Win32.SystemEvents.DisplaySettingsChanged -= DisplaySettingsChanged;
            _timer.Stop(); _timer.Dispose(); _lifetime.Cancel();
            _customization?.Dispose(); _menu.Dispose(); _tips.Dispose();
            _animationTimer.Stop(); _animationTimer.Dispose(); _details?.Dispose();
            if (_scan is { IsCompleted: false }) _ = _scan.ContinueWith(_ => _service.Dispose(), TaskScheduler.Default);
            else _service.Dispose();
        }
        base.Dispose(disposing);
    }
}

internal static class SessionMonitorPaths
{
    public static string CodexDirectory()
    {
        string? root = Environment.GetEnvironmentVariable("CODEX_HOME");
        return Path.Combine(string.IsNullOrWhiteSpace(root) ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".codex") : root, "sessions");
    }
    public static string ClaudeDirectory()
    {
        string? root = Environment.GetEnvironmentVariable("CLAUDE_CONFIG_DIR");
        return Path.Combine(string.IsNullOrWhiteSpace(root) ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude") : root, "projects");
    }
    public static SessionMonitorOptions Options(Config config) => new(
        string.IsNullOrWhiteSpace(config.CodexSessionLogDirectory) ? CodexDirectory() : config.CodexSessionLogDirectory,
        string.IsNullOrWhiteSpace(config.ClaudeSessionLogDirectory) ? ClaudeDirectory() : config.ClaudeSessionLogDirectory,
        config.CodexContextCapacityOverride, config.ClaudeContextCapacityOverride);
}
