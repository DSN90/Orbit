namespace DeskHider;

public sealed class HotkeyRecorderForm : Form
{
    private readonly Label _result;
    public string RecordedCombination { get; private set; } = "";

    public HotkeyRecorderForm()
    {
        Text = "快捷键录制 / Hotkey Recorder";
        Size = new Size(500, 220);
        StartPosition = FormStartPosition.CenterParent;
        KeyPreview = true;
        _result = new Label
        {
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Microsoft YaHei UI", 13F),
            Text = "按下键盘组合或鼠标侧键\nPress a combination or side mouse button"
        };
        var accept = new Button { Dock = DockStyle.Bottom, Height = 42, Text = "使用此组合 / Use Combination" };
        accept.Click += (_, _) => { if (RecordedCombination.Length > 0) { DialogResult = DialogResult.OK; Close(); } };
        Controls.Add(_result);
        Controls.Add(accept);
        AppTheme.Apply(this);
        KeyDown += (_, e) =>
        {
            var parts = new List<string>();
            if (e.Control) parts.Add("Ctrl");
            if (e.Alt) parts.Add("Alt");
            if (e.Shift) parts.Add("Shift");
            if (e.KeyCode is Keys.LWin or Keys.RWin) parts.Add("Win");
            if (e.KeyCode is not (Keys.ControlKey or Keys.LControlKey or Keys.RControlKey or Keys.Menu or Keys.LMenu or Keys.RMenu or Keys.ShiftKey or Keys.LShiftKey or Keys.RShiftKey or Keys.LWin or Keys.RWin))
                parts.Add(e.KeyCode.ToString());
            RecordedCombination = string.Join(" + ", parts);
            _result.Text = RecordedCombination;
            e.SuppressKeyPress = true;
        };
        MouseDown += (_, e) =>
        {
            string mouse = e.Button switch { MouseButtons.XButton1 => "Side 1", MouseButtons.XButton2 => "Side 2", MouseButtons.Middle => "Middle", _ => "" };
            if (mouse.Length == 0) return;
            var modifiers = ModifierKeys.ToString().Replace(", ", " + ");
            RecordedCombination = string.IsNullOrWhiteSpace(modifiers) || modifiers == "None" ? mouse : modifiers + " + " + mouse;
            _result.Text = RecordedCombination;
        };
    }
}
