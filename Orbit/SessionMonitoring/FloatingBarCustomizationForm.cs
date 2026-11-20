namespace Orbit.SessionMonitoring;

public sealed class FloatingBarCustomizationForm : Form
{
    private readonly Func<Config> _getConfig;
    private readonly Func<IReadOnlyList<SessionSnapshot>> _getSessions;
    private readonly Action _changed;
    private readonly CheckedListBox _fields = new() { Dock = DockStyle.Fill, CheckOnClick = true, IntegralHeight = false };
    private readonly ComboBox _mode = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
    private readonly ComboBox _session = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
    private readonly Label _preview = new() { AutoSize = true, Dock = DockStyle.Fill, Padding = new Padding(8), BackColor = Color.FromArgb(237, 243, 250) };
    private bool _loading = true;
    private FloatingBarSettings Settings => _getConfig().SessionFloatingBar ??= new();
    private bool English => _getConfig().Language == "English";
    private string T(string zh, string en) => English ? en : zh;

    public FloatingBarCustomizationForm(Func<Config> getConfig, Func<IReadOnlyList<SessionSnapshot>> getSessions, Action changed)
    {
        _getConfig = getConfig; _getSessions = getSessions; _changed = changed;
        Text = T("自定义会话悬浮球", "Customize Session Ball");
        Font = new Font("Microsoft YaHei UI", 9F);
        Size = new Size(640, 740);
        MinimumSize = new Size(540, 600);
        StartPosition = FormStartPosition.CenterScreen;
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(18), ColumnCount = 2, RowCount = 8, AutoScroll = true };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int i = 0; i < 8; i++) layout.RowStyles.Add(new RowStyle(i == 3 ? SizeType.Percent : SizeType.AutoSize, i == 3 ? 100 : 0));
        layout.Controls.Add(new Label { Text = T("会话来源", "Session source"), AutoSize = true, Anchor = AnchorStyles.Left }, 0, 0);
        _mode.Items.AddRange(new object[] { T("跟随主窗口所选会话", "Main window selection"), T("跟随前台窗口（无法区分时提示选择）", "Foreground window (asks when ambiguous)"), T("固定指定会话", "Pin a session") });
        _mode.SelectedIndex = Enum.IsDefined(Settings.FollowMode) ? (int)Settings.FollowMode : 0;
        layout.Controls.Add(_mode, 1, 0);
        layout.Controls.Add(new Label { Text = T("固定会话", "Pinned session"), AutoSize = true, Anchor = AnchorStyles.Left }, 0, 1);
        layout.Controls.Add(_session, 1, 1);
        _session.DropDown += (_, _) => PopulateSessions();
        PopulateSessions();

        var hint = new Label { Text = T("勾选要显示的内容，使用上移/下移调整顺序；所有修改立即生效。", "Check fields to display and use Up/Down to reorder. Changes apply immediately."), Dock = DockStyle.Fill, AutoSize = true, Padding = new Padding(0, 12, 0, 6) };
        layout.Controls.Add(hint, 0, 2); layout.SetColumnSpan(hint, 2);
        var fieldsPanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, MinimumSize = new Size(0, 190) };
        fieldsPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); fieldsPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        var order = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, Dock = DockStyle.Top };
        var up = new Button { Text = T("上移 ↑", "Up ↑"), AutoSize = true };
        var down = new Button { Text = T("下移 ↓", "Down ↓"), AutoSize = true };
        up.Click += (_, _) => MoveField(-1); down.Click += (_, _) => MoveField(1);
        order.Controls.AddRange(new Control[] { up, down });
        fieldsPanel.Controls.Add(_fields, 0, 0); fieldsPanel.Controls.Add(order, 1, 0);
        layout.Controls.Add(fieldsPanel, 0, 3); layout.SetColumnSpan(fieldsPanel, 2);
        IReadOnlyList<FloatingMetric> visible = Settings.VisibleFields;
        foreach (FloatingMetric field in visible.Concat(Enum.GetValues<FloatingMetric>().Except(visible)))
            _fields.Items.Add(new FieldChoice(field, FloatingMetricText.Title(field, English)), visible.Contains(field));
        _fields.ItemCheck += (_, e) =>
        {
            if (_loading) return;
            Settings.Fields = Enumerable.Range(0, _fields.Items.Count)
                .Where(i => (i == e.Index ? e.NewValue : _fields.GetItemCheckState(i)) == CheckState.Checked)
                .Select(i => ((FieldChoice)_fields.Items[i]).Field).ToList();
            Apply();
        };

        var appearance = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, Padding = new Padding(0, 8, 0, 8) };
        var font = new NumericUpDown { Minimum = 8, Maximum = 14, Value = Math.Clamp(Settings.FontSize, 8, 14), Width = 58 };
        var opacity = new NumericUpDown { Minimum = 50, Maximum = 100, Value = Math.Clamp(Settings.OpacityPercent, 50, 100), Increment = 5, Width = 62 };
        var light = new CheckBox { Text = T("浅色", "Light theme"), AutoSize = true, Checked = Settings.LightTheme };
        var top = new CheckBox { Text = T("置顶", "Topmost"), AutoSize = true, Checked = Settings.TopMost };
        var startup = new CheckBox { Text = T("启动时显示", "Show at startup"), AutoSize = true, Checked = Settings.ShowOnStartup };
        var interval = new NumericUpDown { Minimum = 1, Maximum = 30, Value = Settings.RotationIntervalSeconds, Width = 62 };
        var diameter = new NumericUpDown { Minimum = 72, Maximum = 112, Increment = 4, Value = Settings.Diameter, Width = 62 };
        appearance.Controls.AddRange(new Control[] { new Label { Text = T("字号", "Font"), AutoSize = true, Margin = new Padding(0, 5, 4, 0) }, font,
            new Label { Text = T("不透明度 %", "Opacity %"), AutoSize = true, Margin = new Padding(8, 5, 4, 0) }, opacity, light, top, startup,
            new Label { Text = T("轮播间隔（秒，1～30）", "Rotate every (seconds, 1–30)"), AutoSize = true, Margin = new Padding(0, 5, 4, 0) }, interval,
            new Label { Text = T("小球大小（72～112）", "Ball size (72–112)"), AutoSize = true, Margin = new Padding(8, 5, 4, 0) }, diameter });
        diameter.ValueChanged += (_, _) => { Settings.Diameter = (int)diameter.Value; Apply(); };
        interval.ValueChanged += (_, _) => { Settings.RotationIntervalSeconds = (int)interval.Value; Apply(); };
        font.ValueChanged += (_, _) => { Settings.FontSize = (int)font.Value; Apply(); };
        opacity.ValueChanged += (_, _) => { Settings.OpacityPercent = (int)opacity.Value; Apply(); };
        light.CheckedChanged += (_, _) => { Settings.LightTheme = light.Checked; Apply(); };
        top.CheckedChanged += (_, _) => { Settings.TopMost = top.Checked; Apply(); };
        startup.CheckedChanged += (_, _) => { Settings.ShowOnStartup = startup.Checked; Apply(); };
        var alerts = new CheckBox { AutoSize = true, Text = T("跨会话静默提醒", "Silent session alerts"), Checked = Settings.SessionAlerts };
        var warn = new NumericUpDown { Minimum = 1, Maximum = _getConfig().SessionMonitorCriticalPercent - 1, Value = _getConfig().SessionMonitorWarningPercent, Width = 55 };
        var critical = new NumericUpDown { Minimum = warn.Value + 1, Maximum = 100, Value = _getConfig().SessionMonitorCriticalPercent, Width = 55 };
        appearance.SetFlowBreak(diameter, true);
        appearance.Controls.AddRange(new Control[] { alerts, new Label { AutoSize = true, Text = T("黄线 %", "Warn %") }, warn, new Label { AutoSize = true, Text = T("红线 %", "Critical %") }, critical });
        alerts.CheckedChanged += (_, _) => { Settings.SessionAlerts = alerts.Checked; Apply(); };
        warn.ValueChanged += (_, _) => { _getConfig().SessionMonitorWarningPercent = (int)warn.Value; critical.Minimum = warn.Value + 1; Apply(); };
        critical.ValueChanged += (_, _) => { _getConfig().SessionMonitorCriticalPercent = (int)critical.Value; warn.Maximum = critical.Value - 1; Apply(); };
        layout.Controls.Add(appearance, 0, 4); layout.SetColumnSpan(appearance, 2);
        layout.Controls.Add(_preview, 0, 5); layout.SetColumnSpan(_preview, 2);
        var notes = new Label { Text = T("小球按勾选顺序轮播，默认每 5 秒切换。左键点击展开全部已勾选指标，再点收起；拖动移动，右键设置。展开时暂停轮播，数据仍刷新。多个聊天共用同一窗口时请重新选择会话。* 为手动容量，≈ 为整轮平均，? 为未知压缩类型，… 为历史读取中。", "The ball cycles checked fields (default 5 seconds). Left-click to expand all checked metrics; click again to collapse. Drag to move; right-click for settings. Rotation pauses while expanded; data keeps refreshing. Re-select chats sharing a window. * = manual capacity; ≈ = turn average; ? = unknown trigger; … = loading."), AutoSize = true, Dock = DockStyle.Fill, Padding = new Padding(0, 10, 0, 10) };
        layout.Controls.Add(notes, 0, 6); layout.SetColumnSpan(notes, 2);
        var close = new Button { Text = T("关闭", "Close"), AutoSize = true, Anchor = AnchorStyles.Right };
        close.Click += (_, _) => Close();
        layout.Controls.Add(close, 1, 7);
        Controls.Add(layout);
        _mode.SelectedIndexChanged += (_, _) => { if (_loading) return; Settings.FollowMode = (FloatingSessionMode)_mode.SelectedIndex; Apply(); };
        _session.SelectedIndexChanged += (_, _) =>
        {
            if (_loading || _session.SelectedItem is not SessionChoice choice) return;
            Settings.PinnedSessionPath = choice.Path;
            _mode.SelectedIndex = (int)FloatingSessionMode.Pinned;
            Apply();
        };
        _loading = false;
        UpdatePreview();
        AppTheme.Apply(this);
    }

    private void PopulateSessions()
    {
        bool previousLoading = _loading; _loading = true;
        _session.Items.Clear();
        foreach (SessionSnapshot s in _getSessions().Where(s => !s.IsSubagent))
        {
            string id = s.SessionId.Length > 8 ? s.SessionId[..8] : s.SessionId;
            int index = _session.Items.Add(new SessionChoice(s.FilePath, $"{s.Provider} · {s.ProjectDirectory} · {id}"));
            if (s.FilePath == Settings.PinnedSessionPath) _session.SelectedIndex = index;
        }
        _loading = previousLoading;
    }

    private void MoveField(int delta)
    {
        int index = _fields.SelectedIndex, target = index + delta;
        if (index < 0 || target < 0 || target >= _fields.Items.Count) return;
        _loading = true;
        object item = _fields.Items[index]; bool isChecked = _fields.GetItemChecked(index);
        _fields.Items.RemoveAt(index); _fields.Items.Insert(target, item); _fields.SetItemChecked(target, isChecked); _fields.SelectedIndex = target;
        _loading = false;
        Settings.Fields = _fields.CheckedItems.Cast<FieldChoice>().Select(item => item.Field).ToList();
        Apply();
    }

    private void Apply()
    {
        if (_loading) return;
        _changed(); UpdatePreview();
    }

    private void UpdatePreview() => _preview.Text = T("显示顺序：", "Field order: ") +
        (Settings.VisibleFields.Count == 0 ? T("仅会话名称", "Session name only") : string.Join("  ·  ", Settings.VisibleFields.Select(f => FloatingMetricText.Title(f, English))));

    private sealed record FieldChoice(FloatingMetric Field, string Title) { public override string ToString() => Title; }
    private sealed record SessionChoice(string Path, string Title) { public override string ToString() => Title; }
}
