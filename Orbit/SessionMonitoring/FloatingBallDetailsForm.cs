using System.Globalization;

namespace Orbit.SessionMonitoring;

/// <summary>Non-modal detail card showing exactly the checked metrics.</summary>
public sealed class FloatingBallDetailsForm : Form
{
    private readonly Label _heading = new() { Dock = DockStyle.Top, Height = 70, Padding = new Padding(14, 12, 14, 8), AutoEllipsis = true };
    private readonly Panel _scroll = new() { Dock = DockStyle.Fill, AutoScroll = true };
    private readonly TableLayoutPanel _rows = new() { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2, Padding = new Padding(10) };
    private readonly FlowLayoutPanel _buttons = new() { Dock = DockStyle.Bottom, Height = 46, Padding = new Padding(8), FlowDirection = FlowDirection.RightToLeft };
    private readonly Button _close = new() { AutoSize = true };
    private readonly Button _settings = new() { AutoSize = true };
    private readonly Button _monitor = new() { AutoSize = true };
    private readonly ToolTip _tips = new() { AutoPopDelay = 20000 };
    private readonly Dictionary<FloatingMetric, Label> _values = new();
    private Label? _notices;
    private string _layoutKey = "";

    public FloatingBallDetailsForm(Action customize, Action openMonitor)
    {
        FormBorderStyle = FormBorderStyle.FixedToolWindow;
        ControlBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.Dpi;
        _rows.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
        _rows.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));
        _scroll.Controls.Add(_rows);
        _buttons.Controls.AddRange(new Control[] { _close, _settings, _monitor });
        Controls.Add(_scroll); Controls.Add(_heading); Controls.Add(_buttons);
        _close.Click += (_, _) => Hide();
        _settings.Click += (_, _) => customize();
        _monitor.Click += (_, _) => openMonitor();
        KeyPreview = true;
        KeyDown += (_, e) => { if (e.KeyCode == Keys.Escape) { Hide(); e.Handled = true; } };
    }

    protected override bool ShowWithoutActivation => true;

    public void Render(string identity, SessionSnapshot? session, IReadOnlyList<FloatingMetric> fields, bool english, bool light, int fontSize, string detail, string notices)
    {
        Text = english ? "Session details" : "会话详情";
        _heading.Text = identity + Environment.NewLine + (session?.SessionId ?? (english ? "Choose a session from the ball's right-click menu" : "右键小球选择会话"));
        _close.Text = english ? "Collapse" : "收起";
        _settings.Text = english ? "Customize" : "自定义";
        _monitor.Text = english ? "Monitor" : "监测页";
        _tips.SetToolTip(_heading, detail);
        string key = $"{english}|{light}|{fontSize}|" + string.Join(',', fields);
        if (_layoutKey != key)
        {
            _layoutKey = key;
            SuspendLayout(); _rows.SuspendLayout();
            foreach (Control control in _rows.Controls.Cast<Control>().ToArray()) control.Dispose();
            _values.Clear(); _rows.RowStyles.Clear(); _rows.RowCount = 0;
            Font = new Font("Microsoft YaHei UI", Math.Clamp(fontSize, 8, 14));
            // The first Font may be a shared system font; only dispose fonts created here on replacement.
            if (_ownedFont != null) _ownedFont.Dispose();
            _ownedFont = Font;
            BackColor = light ? Color.FromArgb(245, 248, 252) : Color.FromArgb(24, 30, 43);
            ForeColor = light ? Color.FromArgb(30, 41, 59) : Color.FromArgb(230, 237, 247);
            int width = (int)Math.Round(390 * DeviceDpi / 96d);
            _notices = new Label { AutoSize = true, Dock = DockStyle.Fill, MaximumSize = new Size(width - 40, 0), Padding = new Padding(4, 6, 4, 6) };
            _rows.RowCount++; _rows.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            _rows.Controls.Add(_notices, 0, 0); _rows.SetColumnSpan(_notices, 2);
            foreach (FloatingMetric field in fields)
            {
                int row = _rows.RowCount++;
                _rows.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                _rows.Controls.Add(new Label { Text = FloatingMetricText.Title(field, english), AutoSize = true, Dock = DockStyle.Fill, Padding = new Padding(4, 9, 4, 9) }, 0, row);
                var value = new Label { AutoSize = true, Dock = DockStyle.Fill, MaximumSize = new Size((int)(width * .56), 0), Padding = new Padding(4, 9, 4, 9) };
                _values[field] = value;
                _rows.Controls.Add(value, 1, row);
            }
            if (fields.Count == 0)
            {
                var empty = new Label { Text = english ? "No metrics checked. Open Customize to choose." : "尚未勾选指标，请点“自定义”选择。", AutoSize = true, Padding = new Padding(8) };
                _rows.Controls.Add(empty); _rows.SetColumnSpan(empty, 2);
            }
            Rectangle area = Screen.FromRectangle(Bounds).WorkingArea;
            ClientSize = new Size(Math.Min(width, Math.Max(240, area.Width - 20)),
                Math.Min((int)((150 + Math.Max(1, fields.Count) * 43) * DeviceDpi / 96d), Math.Max(200, area.Height - 30)));
            _rows.ResumeLayout(true); ResumeLayout(true);
            AppTheme.Apply(this, light);
        }
        if (_notices != null)
        {
            _notices.Text = notices.Length == 0 ? "" : (english ? "Recent alerts" : "最近提醒") + Environment.NewLine + notices;
            _notices.Visible = notices.Length > 0;
        }
        foreach (var (field, label) in _values)
        {
            label.Text = FullValue(field, session, english);
            _tips.SetToolTip(label, detail);
        }
    }

    private Font? _ownedFont;

    private static string FullValue(FloatingMetric field, SessionSnapshot? s, bool english)
    {
        if (s == null) return "—";
        string Number(long? n) => n?.ToString("N0", CultureInfo.InvariantCulture) ?? "—";
        string value = field switch
        {
            FloatingMetric.TotalTokens => Number(s.TotalUsage?.Total),
            FloatingMetric.LatestTokens => Number(s.LastUsage?.Total) + (s.LastUsage == null ? "" : s.LastUsageIsTurn ? english ? " / turn" : " / 本轮" : english ? " / request" : " / 请求"),
            FloatingMetric.ContextTokens => !s.ContextIsStale && !s.IsReadingHistory && s.ReadError == null ? Number(s.ContextUsed) + " / " + Number(s.ContextCapacity) + (s.CapacityIsOverride ? " *" : "") : "—",
            _ => FloatingMetricText.Value(field, s, english)
        };
        return (s.IsReadingHistory || s.ReadError != null) && field is FloatingMetric.TotalTokens or FloatingMetric.LatestTokens ? value + "…" : value;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { _tips.Dispose(); _ownedFont?.Dispose(); }
        base.Dispose(disposing);
    }
}
