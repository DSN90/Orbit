using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Reflection;
using Orbit;
using Orbit.SessionMonitoring;

// Documentation-only rendering. Never start MainForm's real services, install
// hooks, save settings, capture the desktop or inject keyboard/mouse input.
internal static class Program
{
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly Color Canvas = Color.FromArgb(24, 30, 43);
    private static readonly Color Text = Color.FromArgb(230, 237, 247);
    private static readonly Color Muted = Color.FromArgb(151, 170, 196);
    private static readonly Color Accent = Color.FromArgb(147, 197, 253);
    private static string _output = "";
    private static bool _english;

    [STAThread]
    private static void Main(string[] args)
    {
        Application.SetHighDpiMode(HighDpiMode.DpiUnaware);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        _output = Path.GetFullPath(args.Length > 0 ? args[0] : "docs/images");
        _english = args.Skip(1).Contains("--english", StringComparer.OrdinalIgnoreCase);
        Directory.CreateDirectory(_output);
        string empty = Path.Combine(Path.GetTempPath(), "Orbit-docs-no-logs-" + Guid.NewGuid().ToString("N"));
        var config = new Config
        {
            Language = _english ? "English" : "中文",
            CodexSessionLogDirectory = empty,
            ClaudeSessionLogDirectory = empty,
            ScreenshotHotkeyTab = false, ScreenshotHotkeyAlt = true,
            RegionScreenshotHotkeyTab = false, RegionScreenshotHotkeyAlt = true,
            HideTaskbarWithDesktop = false,
            SessionFloatingBar = new FloatingBarSettings
            {
                Fields = new() { FloatingMetric.TotalTokens, FloatingMetric.Context, FloatingMetric.ContextTokens,
                    FloatingMetric.LatestTokens, FloatingMetric.CacheHit, FloatingMetric.OutputSpeed,
                    FloatingMetric.AutoCompactions },
                FollowMode = FloatingSessionMode.Pinned,
                PinnedSessionPath = @"C:\OrbitDemo\sessions\demo-codex.jsonl"
            }
        };
        SessionSnapshot[] sessions = DemoSessions();

        var ctor = typeof(MainForm).GetConstructor(Private, null, new[] { typeof(bool) }, null)!;
        using var main = (MainForm)ctor.Invoke(new object[] { false });
        Set(main, "_config", config);
        Invoke(main, "LoadConfigToUI");
        Invoke(main, "InitializeFeatureCenter");
        Prepare(main, new Size(1280, 980));
        main.Show(); Application.DoEvents();
        var center = Field<FeatureCenterControl>(main, "_featureCenter");
        var root = Field<TableLayoutPanel>(main, "_rootLayout");
        root.Dock = DockStyle.None;
        root.Size = new Size(1280, 880);
        var tabs = Field<TabControl>(center, "_tabs");
        var monitor = tabs.TabPages[0].Controls.OfType<SessionMonitorControl>().Single();
        // Wait for the empty-source scan before installing the synthetic snapshot.
        var clock = System.Diagnostics.Stopwatch.StartNew();
        while (Field<Task?>(monitor, "_runningScan") is { IsCompleted: false } && clock.ElapsedMilliseconds < 5000)
        { Application.DoEvents(); Thread.Sleep(1); }
        if (Field<Task?>(monitor, "_runningScan") is { IsCompleted: false }) throw new TimeoutException("Empty-source scan did not finish.");
        Field<System.Windows.Forms.Timer>(monitor, "_timer").Stop();
        Set(monitor, "_sessions", sessions);
        Set(monitor, "_pendingStatus", T("Codex: 已连接 | Claude Code: 已连接  ·  会话: 4  ·  演示数据 / DEMO",
            "Codex: Connected | Claude Code: Connected  ·  Sessions: 4  ·  DEMO DATA"));
        Field<Label>(monitor, "_status").Text = Field<string>(monitor, "_pendingStatus");
        Invoke(monitor, "UpdateGrid");
        using (var image = Capture(root)) Save(image, "session-monitor.png");

        tabs.SelectedIndex = 1;
        root.Size = new Size(1280, 1000);
        Application.DoEvents();
        using (var image = Capture(root)) Save(image, "desktop-settings.png");
        main.Hide();

        using (var customize = new FloatingBarCustomizationForm(() => config, () => sessions, () => { }))
        {
            Prepare(customize, new Size(680, 780)); customize.Show(); Application.DoEvents();
            using var image = Capture(customize); Save(image, "ball-customization.png");
            customize.Hide();
        }

        using var ball = new FloatingSessionBar(() => config, () => { }, () => { });
        // Do not show the ball: its visible timer would observe the foreground
        // window. Draw the production control directly with the synthetic session.
        Set(ball, "_selected", sessions[0]); Set(ball, "_reason", "pinned");
        Invoke(ball, "RenderBar");
        using var ballImage = Capture(ball);
        using var details = new FloatingBallDetailsForm(() => { }, () => { });
        details.Render(T("Codex · OrbitDemo · 固定", "Codex · OrbitDemo · Pinned"), sessions[0], config.SessionFloatingBar.VisibleFields,
            _english, false, 10, T("演示会话，不读取真实日志", "Synthetic session; no private log content"), "");
        Prepare(details, details.ClientSize); details.Show(); Application.DoEvents();
        using var detailsImage = Capture(details);
        ComposeBall(ball, ballImage, detailsImage, sessions);
        details.Hide();
        Console.WriteLine("Rendered 4 documentation images from production controls with synthetic sessions.");
    }

    private static SessionSnapshot[] DemoSessions()
    {
        var first = new SessionSnapshot
        {
            Provider = AgentProvider.Codex, FilePath = @"C:\OrbitDemo\sessions\demo-codex.jsonl",
            SessionId = "demo-codex-orbit", ProjectDirectory = @"C:\OrbitDemo\Orbit", Model = "demo-model",
            UpdatedAt = new DateTimeOffset(2026, 11, 27, 14, 30, 0, TimeSpan.FromHours(8)),
            TotalUsage = new(1200000, 980000, 0, 48000, 1248000),
            LastUsage = new(46000, 41400, 0, 5200, 51200), LastUsageIsTurn = true,
            ContextUsed = 51200, ContextCapacity = 128000, OutputTokensPerSecond = 42.6,
            SpeedSource = "turn_average", Compactions = 1, AutomaticCompactions = 1
        };
        return new[] { first,
            first with { Provider = AgentProvider.ClaudeCode, FilePath = @"C:\OrbitDemo\sessions\demo-claude.jsonl",
                SessionId = "demo-claude-website", ProjectDirectory = @"C:\OrbitDemo\Website", Model = "demo-model",
                TotalUsage = new(780000, 600000, 0, 43000, 823000), LastUsage = new(140000, 110000, 0, 8000, 148000), ContextUsed = 148000, ContextCapacity = 200000,
                UpdatedAt = first.UpdatedAt?.AddMinutes(-3), AutomaticCompactions = 0, Compactions = 0 },
            first with { FilePath = @"C:\OrbitDemo\sessions\demo-review.jsonl", SessionId = "demo-codex-review",
                ProjectDirectory = @"C:\OrbitDemo\Review", TotalUsage = new(410000, 300000, 0, 26000, 436000),
                LastUsage = new(111000, 86000, 0, 6760, 117760), ContextUsed = 117760, UpdatedAt = first.UpdatedAt?.AddMinutes(-8), AutomaticCompactions = 2, Compactions = 2 },
            first with { Provider = AgentProvider.ClaudeCode, FilePath = @"C:\OrbitDemo\sessions\demo-notes.jsonl",
                SessionId = "demo-claude-notes", ProjectDirectory = @"C:\OrbitDemo\Notes", Model = "demo-model",
                TotalUsage = new(100000, 80000, 0, 14000, 114000), LastUsage = new(24000, 18000, 0, 4000, 28000), ContextUsed = 28000, ContextCapacity = null,
                UpdatedAt = first.UpdatedAt?.AddMinutes(-12), AutomaticCompactions = null, Compactions = 0 }
        };
    }

    private static void Prepare(Form form, Size clientSize)
    {
        form.ShowInTaskbar = false; form.StartPosition = FormStartPosition.Manual;
        form.Location = new Point(-30000, -30000); form.ClientSize = clientSize;
    }

    private static Bitmap Capture(Control control)
    {
        control.CreateControl(); control.PerformLayout(); control.Update();
        using var whole = new Bitmap(control.Width, control.Height);
        control.DrawToBitmap(whole, new Rectangle(Point.Empty, whole.Size));
        // Only the application's own client area; never the screen or other apps.
        Rectangle client = control is Form form
            ? new Rectangle(form.PointToScreen(Point.Empty).X - form.Left, form.PointToScreen(Point.Empty).Y - form.Top, form.ClientSize.Width, form.ClientSize.Height)
            : new Rectangle(Point.Empty, control.ClientSize);
        var image = whole.Clone(client, PixelFormat.Format32bppArgb);
        // DrawToBitmap uses WM_PRINT, but the production tab chrome is completed
        // in WM_PAINT. Apply the same real tab renderer to this capture surface.
        using (var g = Graphics.FromImage(image)) CompleteTabChrome(control, control, g);
        return image;
    }

    private static void CompleteTabChrome(Control root, Control child, Graphics graphics)
    {
        if (!child.Visible) return;
        if (child is TabControl tabs && tabs.GetType().GetMethod("DrawTab", Private) is { } draw)
        {
            Point origin = root.PointToClient(tabs.PointToScreen(Point.Empty));
            using var layer = new Bitmap(tabs.Width, tabs.Height, PixelFormat.Format32bppArgb);
            using var local = Graphics.FromImage(layer);
            using var fill = new SolidBrush(Canvas);
            local.FillRectangle(fill, 0, 0, tabs.Width, Math.Max(0, tabs.DisplayRectangle.Top - 2));
            for (int i = 0; i < tabs.TabCount; i++) draw.Invoke(tabs, new object[] { local, tabs.GetTabRect(i), i });
            using var border = new Pen(Canvas, 4);
            local.DrawRectangle(border, 1, tabs.DisplayRectangle.Top - 2, Math.Max(0, tabs.Width - 3), Math.Max(0, tabs.Height - tabs.DisplayRectangle.Top));
            graphics.DrawImageUnscaled(layer, origin);
        }
        foreach (Control next in child.Controls) CompleteTabChrome(root, next, graphics);
    }

    private static void ComposeBall(FloatingSessionBar ball, Bitmap ballImage, Bitmap detailsImage,
        SessionSnapshot[] sessions)
    {
        using var image = new Bitmap(1100, 700);
        using var g = Graphics.FromImage(image); g.Clear(Canvas); g.SmoothingMode = SmoothingMode.AntiAlias;
        Draw(g, T("轻轻一点，展开会话全貌", "Floating ball and session details"), 40, 34, 26, Text, true);
        Draw(g, T("真实悬浮球 / 详情控件 · 演示数据 · 小球按原始 88px 绘制",
            "Production controls · Synthetic data · Ball rendered at 88px"), 42, 84, 11, Muted);
        g.DrawImageUnscaled(ballImage, 78, 166);
        Draw(g, T("轮播显示", "Rotating metrics"), 200, 164, 15, Text, true);
        Draw(g, T("默认 5 秒 · 可设 1～30 秒", "Default 5s · Range 1–30s"), 200, 200, 11, Muted);
        Draw(g, T("左键展开 / 收起", "Click to expand / collapse"), 70, 300, 15, Accent, true);
        Draw(g, T("拖动移动 · 右键设置", "Drag to move · Right-click to configure"), 70, 340, 12, Muted);
        Draw(g, T("颜色提示上下文压力", "Context usage thresholds"), 70, 420, 15, Text, true);
        var states = new[] { (T("正常", "Normal"), 0.4), (T("黄线", "Warning"), 0.74), (T("红线", "Critical"), 0.92) };
        for (int i = 0; i < states.Length; i++)
        {
            Set(ball, "_selected", sessions[0] with { ContextUsed = (long)(128000 * states[i].Item2) });
            Invoke(ball, "RenderBar");
            using var sample = Capture(ball);
            g.DrawImageUnscaled(sample, 70 + i * 136, 474);
            Draw(g, states[i].Item1, 95 + i * 136, 578, 11, Muted);
        }
        Draw(g, T("点击后展开的完整指标", "Expanded selected metrics"), 590, 112, 11, Accent);
        using (var border = new Pen(Color.FromArgb(62, 79, 100)))
            g.DrawRectangle(border, 582, 137, detailsImage.Width + 16, detailsImage.Height + 16);
        g.DrawImageUnscaled(detailsImage, 590, 145);
        Draw(g, T("显示内容、顺序、大小与间隔均可自定义", "Custom fields, order, size and rotation interval"), 70, 636, 11, Muted);
        Save(image, "floating-ball.png");
    }

    private static void Draw(Graphics g, string text, float x, float y, float size, Color color, bool bold = false)
    {
        using var font = new Font("Microsoft YaHei UI", size, bold ? FontStyle.Bold : FontStyle.Regular);
        using var brush = new SolidBrush(color); g.DrawString(text, font, brush, x, y);
    }

    private static string T(string chinese, string english) => _english ? english : chinese;
    private static void Save(Bitmap image, string name) => image.Save(Path.Combine(_output,
        _english ? Path.GetFileNameWithoutExtension(name) + ".en.png" : name), ImageFormat.Png);
    private static T Field<T>(object owner, string name) => (T)owner.GetType().GetField(name, Private)!.GetValue(owner)!;
    private static void Set(object owner, string name, object value) => owner.GetType().GetField(name, Private)!.SetValue(owner, value);
    private static object? Invoke(object owner, string name) => owner.GetType().GetMethod(name, Private)!.Invoke(owner, null);
}
