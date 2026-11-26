using System.Globalization;

namespace Orbit.SessionMonitoring;

public sealed class SessionMonitorControl : UserControl
{
    private readonly Config _config;
    private readonly Action _save;
    private readonly bool _english;
    private readonly Action? _openFloatingBar;
    private readonly bool _publishSelection;
    private readonly SessionMonitorService _service = new();
    private readonly CancellationTokenSource _lifetime = new();
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 2000 };
    private readonly System.Windows.Forms.Timer _settingsTimer = new() { Interval = 600 };
    private readonly DataGridView _grid = new BufferedSessionGrid();
    private readonly Label _status = new() { AutoSize = true, Dock = DockStyle.Fill };
    private readonly Label _selected = new() { AutoSize = true, Dock = DockStyle.Fill };
    private readonly Label _context = new() { AutoSize = true, Dock = DockStyle.Fill };
    private readonly Panel _contextTrack = new() { Tag = "ThemeStatus", Height = 8, Dock = DockStyle.Top, BackColor = AppTheme.Raised };
    private readonly Panel _contextFill = new() { Tag = "ThemeStatus", Dock = DockStyle.Left, Width = 0 };
    private readonly FlowLayoutPanel _metrics = new() { Dock = DockStyle.Top, AutoSize = true, WrapContents = true };
    private readonly TextBox _notes = new() { Multiline = true, ReadOnly = true, Dock = DockStyle.Fill, ScrollBars = ScrollBars.Vertical, BorderStyle = BorderStyle.None };
    private readonly Dictionary<string, Label> _values = new();
    private readonly CheckBox _followLatest;
    private readonly TextBox _codexPath = new() { Dock = DockStyle.Fill };
    private readonly TextBox _claudePath = new() { Dock = DockStyle.Fill };
    private readonly NumericUpDown _codexCapacity = new() { Minimum = 0, Maximum = 10_000_000, Increment = 1000, Width = 140, ThousandsSeparator = true };
    private readonly NumericUpDown _claudeCapacity = new() { Minimum = 0, Maximum = 10_000_000, Increment = 1000, Width = 140, ThousandsSeparator = true };
    private readonly TableLayoutPanel _sourceSettings = new() { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 4, Visible = false };
    private IReadOnlyList<SessionSnapshot> _sessions = Array.Empty<SessionSnapshot>();
    private Task? _runningScan;
    private bool _refreshing, _updatingGrid;
    private SessionSnapshot? _renderedSession;
    private bool _detailsRendered;
    private int _renderedWarning, _renderedCritical;
    private string _pendingStatus = "";

    public SessionMonitorControl(Config config, Action save, Action? openFloatingBar = null, bool publishSelection = true)
    {
        _config = config; _save = save; _english = config.Language == "English";
        _openFloatingBar = openFloatingBar; _publishSelection = publishSelection;
        Dock = DockStyle.Fill;
        Font = new Font("Microsoft YaHei UI", 9F);
        BackColor = AppTheme.Canvas;

        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true };
        var refresh = Button(T("立即刷新", "Refresh"));
        var sources = Button(T("数据源与容量", "Sources & Capacity"));
        var floating = Button(T("打开置顶监测窗口", "Open Topmost Monitor"));
        var bar = Button(T("打开悬浮球", "Open Session Ball"));
        bar.Visible = _openFloatingBar != null;
        bar.Click += (_, _) => _openFloatingBar?.Invoke();
        _followLatest = new CheckBox { Text = T("跟随最近更新的会话", "Follow latest updated session"), Checked = true, AutoSize = true, Margin = new Padding(8) };
        refresh.Click += (_, _) => { _service.RequestDiscovery(); BeginRefresh(); };
        sources.Click += (_, _) => _sourceSettings.Visible = !_sourceSettings.Visible;
        floating.Click += (_, _) => new SessionMonitorForm(_config, _save, _openFloatingBar) { TopMost = true }.Show();
        _followLatest.CheckedChanged += (_, _) => UpdateGrid();
        toolbar.Controls.AddRange(new Control[] { refresh, sources, bar, floating, _followLatest });

        BuildSourceSettings();
        ConfigureGrid();
        BuildMetrics();
        _contextTrack.Controls.Add(_contextFill);
        _contextTrack.SizeChanged += (_, _) => ResizeContextFill();
        var details = new TableLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, ColumnCount = 1, RowCount = 5, Padding = new Padding(8) };
        details.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int i = 0; i < 4; i++) details.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        details.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _selected.Font = new Font(Font, FontStyle.Bold);
        _notes.BackColor = BackColor;
        details.Controls.Add(_selected, 0, 0);
        details.Controls.Add(_context, 0, 1);
        details.Controls.Add(_contextTrack, 0, 2);
        details.Controls.Add(_metrics, 0, 3);
        details.Controls.Add(_notes, 0, 4);

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, Padding = new Padding(8) };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 42));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 58));
        root.Controls.Add(toolbar, 0, 0);
        root.Controls.Add(_sourceSettings, 0, 1);
        root.Controls.Add(_status, 0, 2);
        root.Controls.Add(_grid, 0, 3);
        root.Controls.Add(details, 0, 4);
        Controls.Add(root);
        _timer.Tick += (_, _) => { if (Visible) BeginRefresh(); };
        Load += (_, _) => UpdateRefreshState();
        VisibleChanged += (_, _) => UpdateRefreshState();
        RenderSelected();
        AppTheme.Apply(this);
    }

    private string T(string zh, string en) => _english ? en : zh;
    private static Button Button(string text) => new() { Text = text, AutoSize = true, Margin = new Padding(4), Padding = new Padding(4, 1, 4, 1) };

    private void ConfigureGrid()
    {
        _grid.Dock = DockStyle.Fill;
        _grid.ReadOnly = true;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.RowHeadersVisible = false;
        _grid.MultiSelect = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _grid.BackgroundColor = AppTheme.Surface;
        _grid.BorderStyle = BorderStyle.None;
        foreach (string heading in new[] { T("工具", "Agent"), T("会话 / 项目", "Session / Project"), T("模型", "Model"), T("累计 token", "Total tokens"), T("上下文", "Context"), T("最后用量", "Last usage") })
            _grid.Columns.Add("col" + _grid.Columns.Count, heading);
        _grid.RowTemplate.Height = 30;
        _grid.Columns[0].FillWeight = 60;
        _grid.Columns[1].FillWeight = 180;
        _grid.CurrentCellChanged += (_, _) => { if (!_updatingGrid) RenderSelected(); };
        _grid.CellClick += (_, e) => { if (e.RowIndex >= 0) _followLatest.Checked = false; };
    }

    private void BuildMetrics()
    {
        AddMetric("total", T("会话累计 token（含缓存输入）", "Session tokens (incl. cached input)"));
        AddMetric("last", T("最近一轮 / 最近请求", "Latest turn / request"));
        AddMetric("cache", T("最近一轮缓存命中率", "Latest turn cache hit rate"));
        AddMetric("speed", T("输出速度 / 轮次平均", "Output speed / turn average"));
        AddMetric("compact", T("自动压缩次数", "Automatic compactions"));
        AddMetric("allcompact", T("日志中的压缩总次数", "Recorded compactions"));
    }

    private void AddMetric(string key, string title)
    {
        var box = new TableLayoutPanel { AutoSize = true, Width = 250, Height = 60, ColumnCount = 1, Margin = new Padding(0, 6, 16, 6) };
        box.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        box.Controls.Add(new Label { Text = title, AutoSize = true, ForeColor = Color.FromArgb(90, 105, 125) }, 0, 0);
        var value = new Label { Text = "—", AutoSize = true, Font = new Font(Font.FontFamily, 12F, FontStyle.Bold) };
        box.Controls.Add(value, 0, 1);
        _values[key] = value;
        _metrics.Controls.Add(box);
    }

    private void BuildSourceSettings()
    {
        _sourceSettings.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _sourceSettings.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        _sourceSettings.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _sourceSettings.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _codexPath.Text = _config.CodexSessionLogDirectory;
        _claudePath.Text = _config.ClaudeSessionLogDirectory;
        _codexPath.PlaceholderText = DefaultCodexDirectory();
        _claudePath.PlaceholderText = DefaultClaudeDirectory();
        _codexCapacity.Value = Math.Clamp(_config.CodexContextCapacityOverride, 0, 10_000_000);
        _claudeCapacity.Value = Math.Clamp(_config.ClaudeContextCapacityOverride, 0, 10_000_000);
        AddSourceRow(0, "Codex", _codexPath, _codexCapacity);
        AddSourceRow(1, "Claude Code", _claudePath, _claudeCapacity);
        var hint = new Label { Text = T("路径留空自动检测；容量 0 表示只信任日志。填写容量仅在日志缺失时使用，并标记为手动值。", "Empty paths use defaults; capacity 0 trusts logs only. Overrides apply only when logs omit capacity."), AutoSize = true, Dock = DockStyle.Fill };
        _sourceSettings.Controls.Add(hint, 0, 2);
        _sourceSettings.SetColumnSpan(hint, 4);
        _settingsTimer.Tick += (_, _) =>
        {
            _settingsTimer.Stop();
            _config.CodexSessionLogDirectory = _codexPath.Text.Trim();
            _config.ClaudeSessionLogDirectory = _claudePath.Text.Trim();
            _config.CodexContextCapacityOverride = (int)_codexCapacity.Value;
            _config.ClaudeContextCapacityOverride = (int)_claudeCapacity.Value;
            _save();
            _service.RequestDiscovery();
            BeginRefresh();
        };
        void ScheduleSave(object? sender, EventArgs e) { _settingsTimer.Stop(); _settingsTimer.Start(); }
        _codexPath.TextChanged += ScheduleSave;
        _claudePath.TextChanged += ScheduleSave;
        _codexCapacity.ValueChanged += ScheduleSave;
        _claudeCapacity.ValueChanged += ScheduleSave;
    }

    private void AddSourceRow(int row, string name, TextBox path, NumericUpDown capacity)
    {
        _sourceSettings.Controls.Add(new Label { Text = name, AutoSize = true, Anchor = AnchorStyles.Left }, 0, row);
        _sourceSettings.Controls.Add(path, 1, row);
        _sourceSettings.Controls.Add(new Label { Text = T("容量（token）", "Capacity (tokens)"), AutoSize = true, Anchor = AnchorStyles.Left }, 2, row);
        _sourceSettings.Controls.Add(capacity, 3, row);
    }

    private static string DefaultCodexDirectory()
    {
        string? home = Environment.GetEnvironmentVariable("CODEX_HOME");
        return Path.Combine(string.IsNullOrWhiteSpace(home) ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".codex") : home, "sessions");
    }

    private static string DefaultClaudeDirectory()
    {
        string? home = Environment.GetEnvironmentVariable("CLAUDE_CONFIG_DIR");
        return Path.Combine(string.IsNullOrWhiteSpace(home) ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude") : home, "projects");
    }

    private void UpdateRefreshState()
    {
        if (!IsHandleCreated || _lifetime.IsCancellationRequested) return;
        _timer.Enabled = Visible;
        if (!Visible) return;
        _status.Text = _pendingStatus;
        UpdateGrid();
        BeginRefresh();
    }

    private void BeginRefresh()
    {
        if (!Visible || _refreshing || _lifetime.IsCancellationRequested) return;
        _runningScan = RefreshAsync();
    }

    private async Task RefreshAsync()
    {
        _refreshing = true;
        try
        {
            var options = new SessionMonitorOptions(
                string.IsNullOrWhiteSpace(_config.CodexSessionLogDirectory) ? DefaultCodexDirectory() : _config.CodexSessionLogDirectory,
                string.IsNullOrWhiteSpace(_config.ClaudeSessionLogDirectory) ? DefaultClaudeDirectory() : _config.ClaudeSessionLogDirectory,
                _config.CodexContextCapacityOverride, _config.ClaudeContextCapacityOverride);
            SessionScanResult result = await _service.ScanAsync(options, _lifetime.Token);
            if (_lifetime.IsCancellationRequested || IsDisposed) return;
            _sessions = result.Sessions;
            string sources = string.Join(" | ", result.Sources.Select(source =>
                $"{(source.Provider == AgentProvider.Codex ? "Codex" : "Claude Code")}: {(source.Error ?? T("已连接", "Connected"))}"));
            _pendingStatus = $"{sources}  ·  {T("会话", "Sessions")}: {_sessions.Count}  ·  {DateTime.Now:HH:mm:ss}";
            // A scan can finish after switching pages. Keep the data, not hidden UI work.
            if (Visible) { _status.Text = _pendingStatus; UpdateGrid(); }
        }
        catch (OperationCanceledException) { }
        catch (Exception e)
        {
            if (!IsDisposed)
            {
                _pendingStatus = T("监测读取失败：", "Monitor read failed: ") + e.Message;
                if (Visible) _status.Text = _pendingStatus;
            }
        }
        finally { _refreshing = false; }
    }

    private void UpdateGrid()
    {
        string? selectedPath = SelectedSnapshot()?.FilePath;
        if (_followLatest.Checked) selectedPath = _sessions.FirstOrDefault(session => !session.IsSubagent)?.FilePath;
        int scrollRow = _grid.FirstDisplayedScrollingRowIndex;
        string? scrollPath = scrollRow >= 0 ? (_grid.Rows[scrollRow].Tag as SessionSnapshot)?.FilePath : null;
        int column = _grid.CurrentCell?.ColumnIndex ?? 0;
        bool changed = false;
        _updatingGrid = true;
        _grid.SuspendLayout();
        try
        {
            var rows = _grid.Rows.Cast<DataGridViewRow>().ToDictionary(
                row => ((SessionSnapshot)row.Tag!).FilePath, StringComparer.OrdinalIgnoreCase);
            var paths = _sessions.Select(session => session.FilePath).ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var pair in rows)
                if (!paths.Contains(pair.Key)) { _grid.Rows.Remove(pair.Value); changed = true; }

            var ordered = new List<DataGridViewRow>(_sessions.Count);
            foreach (SessionSnapshot session in _sessions)
            {
                if (!rows.TryGetValue(session.FilePath, out DataGridViewRow? row))
                {
                    row = _grid.Rows[_grid.Rows.Add()];
                    changed = true;
                }
                ordered.Add(row);
                string project = session.ProjectDirectory.Length > 0 ? session.ProjectDirectory : session.SessionId;
                string[] values = { session.Provider == AgentProvider.Codex ? "Codex" : "Claude Code", project,
                    session.Model, FormatTokens(session.TotalUsage?.Total), ContextText(session),
                    session.UpdatedAt?.ToLocalTime().ToString("MM-dd HH:mm:ss") ?? "—" };
                for (int i = 0; i < values.Length; i++)
                    if (!Equals(row.Cells[i].Value, values[i])) { row.Cells[i].Value = values[i]; changed = true; }
                row.Tag = session;
                string tooltip = session.SessionId + Environment.NewLine + session.FilePath;
                if (row.Cells[1].ToolTipText != tooltip) row.Cells[1].ToolTipText = tooltip;
                Color color = AlertColor(session.GetAlert(_config.SessionMonitorWarningPercent, _config.SessionMonitorCriticalPercent));
                if (row.Cells[4].Style.ForeColor != color) row.Cells[4].Style.ForeColor = color;
            }
            if (_grid.SortedColumn is { } sorted)
            {
                if (changed) _grid.Sort(sorted, _grid.SortOrder == SortOrder.Descending
                    ? System.ComponentModel.ListSortDirection.Descending : System.ComponentModel.ListSortDirection.Ascending);
            }
            else
            {
                // Follow service order without destroying rows or resetting the grid.
                for (int i = 0; i < ordered.Count; i++)
                    if (_grid.Rows[i] != ordered[i]) { _grid.Rows.Remove(ordered[i]); _grid.Rows.Insert(i, ordered[i]); }
            }
            DataGridViewRow? selected = ordered.FirstOrDefault(row =>
                string.Equals(((SessionSnapshot)row.Tag!).FilePath, selectedPath, StringComparison.OrdinalIgnoreCase));
            selected ??= _grid.Rows.Count > 0 ? _grid.Rows[0] : null;
            if (selected != null)
            {
                if (_grid.CurrentCell != selected.Cells[column]) _grid.CurrentCell = selected.Cells[column];
                if (!selected.Selected) selected.Selected = true;
            }
            if (!_followLatest.Checked && scrollRow >= 0 && _grid.Rows.Count > 0)
            {
                DataGridViewRow? anchor = ordered.FirstOrDefault(row =>
                    string.Equals(((SessionSnapshot)row.Tag!).FilePath, scrollPath, StringComparison.OrdinalIgnoreCase));
                int target = anchor?.Index ?? Math.Min(scrollRow, _grid.Rows.Count - 1);
                if (_grid.FirstDisplayedScrollingRowIndex != target) _grid.FirstDisplayedScrollingRowIndex = target;
            }
        }
        finally { _grid.ResumeLayout(); _updatingGrid = false; }
        RenderSelected();
    }

    private sealed class BufferedSessionGrid : DataGridView
    {
        public BufferedSessionGrid() => DoubleBuffered = true;
    }

    private SessionSnapshot? SelectedSnapshot() => _grid.CurrentRow?.Tag as SessionSnapshot;

    private void RenderSelected()
    {
        SessionSnapshot? session = SelectedSnapshot();
        ResizeContextFill();
        if (_detailsRendered && Equals(_renderedSession, session) &&
            _renderedWarning == _config.SessionMonitorWarningPercent &&
            _renderedCritical == _config.SessionMonitorCriticalPercent) return;
        _renderedSession = session;
        _detailsRendered = true;
        _renderedWarning = _config.SessionMonitorWarningPercent;
        _renderedCritical = _config.SessionMonitorCriticalPercent;
        if (session is null)
        {
            _selected.Text = T("等待会话日志；可在“数据源与容量”选择目录。", "Waiting for session logs. Configure directories under Sources & Capacity.");
            _context.Text = "—"; _contextFill.Width = 0;
            foreach (Label value in _values.Values) value.Text = "—";
            _notes.Clear();
            return;
        }
        _selected.Text = (session.Provider == AgentProvider.Codex ? "Codex" : "Claude Code") + " · " + session.SessionId;
        if (_publishSelection) SessionSelectionState.CurrentFilePath = session.FilePath;
        _context.Text = T("上下文快照（最近请求输入＋输出）：", "Context snapshot (latest request input + output): ") + ContextText(session);
        _contextFill.BackColor = AlertColor(session.GetAlert(_config.SessionMonitorWarningPercent, _config.SessionMonitorCriticalPercent));

        _values["total"].Text = FormatTokens(session.TotalUsage?.Total) + (session.IsReadingHistory ? T("（读取中）", " (loading)") : "");
        _values["last"].Text = FormatTokens(session.LastUsage?.Total) + (session.LastUsage is null ? "" : session.LastUsageIsTurn ? T(" / 本轮", " / turn") : T(" / 请求", " / request"));
        _values["cache"].Text = session.LastUsage?.CacheHitRate is double hit ? hit.ToString("P1", CultureInfo.InvariantCulture) : "—";
        _values["speed"].Text = session.OutputTokensPerSecond is double speed ? $"{speed:F1} token/s" : T("暂无计时数据", "Timing unavailable");
        _values["compact"].Text = session.AutomaticCompactions?.ToString(CultureInfo.InvariantCulture) ?? T("日志未区分", "Trigger unknown");
        _values["allcompact"].Text = session.Compactions.ToString(CultureInfo.InvariantCulture);

        var notes = new List<string>
        {
            T("项目：", "Project: ") + session.ProjectDirectory,
            T("来源：", "Source: ") + session.FilePath,
            T("累计含重复发送的上下文和缓存输入，表示处理量，不代表账单费用。", "Totals include resent context and cached input; they measure processing volume, not billing."),
            T("上下文是最近请求的用量快照，不是实时 tokenizer 计数；下一次请求前新增的内容尚未计入。", "Context is a usage snapshot, not a live tokenizer count; content added since the latest request is not included."),
            T("缓存命中率 = 缓存读取 token ÷ 输入 token（含缓存读取和写入）。", "Cache hit rate = cache-read tokens / all input tokens (including cache reads and writes).")
        };
        if (session.CapacityIsOverride) notes.Add(T("上下文容量使用手动值；日志容量优先。", "Context capacity uses a manual fallback; logged capacity takes priority."));
        else if (!session.ContextCapacity.HasValue) notes.Add(T("日志未提供上下文容量。可填写实际容量；未填写时不显示百分比或绿黄红判断。", "Logs omit context capacity. Enter the actual capacity to enable percentages and alerts."));
        if (session.ContextIsStale) notes.Add(T("刚发生压缩，等待新的用量记录刷新上下文。", "Compaction occurred; waiting for fresh context usage."));
        if (session.SpeedSource == "turn_average") notes.Add(T("速度为本轮平均输出速率，包含推理、工具等待；不是纯生成速度。", "Speed is a turn average including reasoning and tool waits, not pure generation throughput."));
        if (session.SpeedSource == "generation_duration") notes.Add(T("速度使用日志中的 generation_duration_ms。", "Speed uses logged generation_duration_ms."));
        if (!session.OutputTokensPerSecond.HasValue) notes.Add(T("日志缺少可靠生成计时，输出速度不作估算。", "No reliable generation timing; speed is left unavailable."));
        if (!session.AutomaticCompactions.HasValue) notes.Add(T("存在未标明 auto/manual 的压缩事件；仅报告可确认的总次数。", "Some compaction events omit auto/manual; only the total count is confirmed."));
        if (session.ParseErrors > 0) notes.Add(T("跳过损坏/超大/缺 ID 的记录：", "Skipped malformed/oversized/unidentified records: ") + session.ParseErrors);
        if (session.IsReadingHistory) notes.Add(T("正在分批读取历史，当前累计数尚未完整。", "History is loading in batches; totals are incomplete."));
        if (session.ReadError != null) notes.Add(T("本次读取失败，显示上次数据：", "Read failed; showing previous data: ") + session.ReadError);
        notes.Add(T("每 2 秒增量读取，每 10 秒发现新会话；每种工具显示最近 40 份日志。窗口不等于会话，列表支持手动选择并固定。", "Incremental refresh: 2s; discovery: 10s; latest 40 logs per provider. Windows do not uniquely identify sessions; choose and pin a session manually."));
        string text = string.Join(Environment.NewLine, notes);
        if (_notes.Text != text) _notes.Text = text;
    }

    private void ResizeContextFill()
    {
        int width = (int)(_contextTrack.ClientSize.Width * Math.Clamp(SelectedSnapshot()?.ContextRatio ?? 0, 0, 1));
        if (_contextFill.Width != width) _contextFill.Width = width;
    }

    private string ContextText(SessionSnapshot session)
    {
        if (session.ReadError != null) return T("读取失败", "Read failed");
        if (session.IsReadingHistory) return T("历史读取中", "Loading history");
        if (session.ContextIsStale) return T("压缩后等待更新", "Waiting after compaction");
        string usage = FormatTokens(session.ContextUsed), capacity = FormatTokens(session.ContextCapacity);
        return $"{usage} / {capacity}" + (session.ContextRatio is double ratio ? $"  ({ratio:P1})" : "") +
            (session.CapacityIsOverride ? T(" [手动容量]", " [manual capacity]") : "");
    }

    private static string FormatTokens(long? value) => value?.ToString("N0", CultureInfo.InvariantCulture) ?? "—";
    private static Color AlertColor(ContextAlert alert) => alert switch
    {
        ContextAlert.Green => AppTheme.Green, ContextAlert.Yellow => AppTheme.Yellow,
        ContextAlert.Red => AppTheme.Red, _ => AppTheme.Muted
    };

    protected override void Dispose(bool disposing)
    {
        if (disposing && !_lifetime.IsCancellationRequested)
        {
            _timer.Stop(); _timer.Dispose(); _lifetime.Cancel();
            if (_settingsTimer.Enabled)
            {
                _config.CodexSessionLogDirectory = _codexPath.Text.Trim();
                _config.ClaudeSessionLogDirectory = _claudePath.Text.Trim();
                _config.CodexContextCapacityOverride = (int)_codexCapacity.Value;
                _config.ClaudeContextCapacityOverride = (int)_claudeCapacity.Value;
                _save();
            }
            _settingsTimer.Stop(); _settingsTimer.Dispose();
            if (_runningScan is { IsCompleted: false }) _ = _runningScan.ContinueWith(_ => _service.Dispose(), TaskScheduler.Default);
            else _service.Dispose();
        }
        base.Dispose(disposing);
    }
}

public sealed class SessionMonitorForm : Form
{
    public SessionMonitorForm(Config config, Action save, Action? openFloatingBar = null)
    {
        Text = config.Language == "English" ? "Orbit · Session Monitor" : "星环 Orbit · 会话监测";
        Size = new Size(1080, 800);
        MinimumSize = new Size(760, 620);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(new SessionMonitorControl(config, save, openFloatingBar, publishSelection: false));
        AppTheme.Apply(this);
    }
}
