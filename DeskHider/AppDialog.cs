namespace DeskHider;

internal static class AppDialog
{
    public static DialogResult Show(string text, string caption = AppBrand.DisplayName, MessageBoxButtons buttons = MessageBoxButtons.OK, MessageBoxIcon icon = MessageBoxIcon.None)
    {
        bool english = ConfigManager.Load().Language == "English";
        using var form = new Form { Text = caption.Length > 0 ? caption : AppBrand.DisplayName, StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, ShowInTaskbar = false,
            Font = new Font("Microsoft YaHei UI", 9F), ClientSize = new Size(460, 210) };
        var content = new TextBox { Text = text, ReadOnly = true, Multiline = true, ScrollBars = ScrollBars.Vertical,
            BorderStyle = BorderStyle.None, Dock = DockStyle.Fill };
        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(22) };
        body.Controls.Add(content);
        var footer = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 56, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(10) };
        DialogResult[] results = buttons == MessageBoxButtons.YesNo ? new[] { DialogResult.No, DialogResult.Yes } : new[] { DialogResult.OK };
        foreach (DialogResult result in results)
        {
            string label = result switch { DialogResult.Yes => english ? "Yes" : "确定", DialogResult.No => english ? "No" : "取消", _ => english ? "OK" : "确定" };
            var button = new Button { Text = label, AutoSize = true, DialogResult = result, Padding = new Padding(9, 2, 9, 2) };
            footer.Controls.Add(button);
            if (result is DialogResult.Yes or DialogResult.OK) form.AcceptButton = button;
            if (result == DialogResult.No || results.Length == 1) form.CancelButton = button;
        }
        form.Controls.Add(body); form.Controls.Add(footer);
        AppTheme.Apply(form);
        IWin32Window? owner = Form.ActiveForm;
        return owner == null ? form.ShowDialog() : form.ShowDialog(owner);
    }
}
