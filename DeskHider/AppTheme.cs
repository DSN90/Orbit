using System.Drawing.Drawing2D;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace DeskHider;

/// <summary>Shared blue-grey palette for application chrome, without touching image pixels.</summary>
internal static class AppTheme
{
    public static readonly Color Canvas = Color.FromArgb(24, 30, 43);
    public static readonly Color Surface = Color.FromArgb(31, 40, 57);
    public static readonly Color Raised = Color.FromArgb(43, 54, 76);
    public static readonly Color Input = Color.FromArgb(27, 35, 50);
    public static readonly Color Text = Color.FromArgb(230, 237, 247);
    public static readonly Color Muted = Color.FromArgb(151, 170, 196);
    public static readonly Color Accent = Color.FromArgb(126, 170, 239);
    public static readonly Color Border = Color.FromArgb(66, 79, 100);
    public static readonly Color Green = Color.FromArgb(68, 203, 145);
    public static readonly Color Yellow = Color.FromArgb(238, 187, 80);
    public static readonly Color Red = Color.FromArgb(249, 119, 133);
    private static readonly ConditionalWeakTable<Control, ThemeState> States = new();
    private sealed class ThemeState { public bool Light; public bool Hooked; }

    public static void Apply(Control root, bool light = false)
    {
        if (root.IsDisposed) return;
        if (root.Tag is string marker && marker is "ThemeStatus" or "ThemeColorPreview") return;
        var state = States.GetOrCreateValue(root);
        state.Light = light;
        Color canvas = light ? Color.FromArgb(245, 248, 252) : Canvas;
        Color surface = light ? Color.White : Surface;
        Color raised = light ? Color.FromArgb(231, 238, 248) : Raised;
        Color text = light ? Color.FromArgb(30, 41, 59) : Text;
        Color muted = light ? Color.FromArgb(100, 116, 139) : Muted;
        Color input = light ? Color.FromArgb(248, 250, 252) : Input;
        Color border = light ? Color.FromArgb(203, 213, 225) : Border;
        if (root is Form form)
        {
            form.Icon = AppBrand.Icon;
            form.BackColor = canvas; form.ForeColor = text;
            if (!state.Hooked) form.HandleCreated += (_, _) => SetCaption(form, States.GetOrCreateValue(form).Light);
            if (form.IsHandleCreated) SetCaption(form, light);
        }
        else if (root is GroupBox or TabPage) { root.BackColor = root is GroupBox ? surface : canvas; root.ForeColor = text; }
        else if (root is TextBoxBase box) { box.BackColor = input; box.ForeColor = text; }
        else if (root is NumericUpDown numeric) { numeric.BackColor = input; numeric.ForeColor = text; numeric.BorderStyle = BorderStyle.FixedSingle; }
        else if (root is ComboBox combo) { combo.BackColor = raised; combo.ForeColor = text; combo.FlatStyle = FlatStyle.Flat; }
        else if (root is Button button)
        {
            button.FlatStyle = FlatStyle.Flat; button.UseVisualStyleBackColor = false;
            button.BackColor = raised; button.ForeColor = text;
            button.FlatAppearance.BorderSize = 1; button.FlatAppearance.BorderColor = border;
            button.FlatAppearance.MouseOverBackColor = light ? Color.FromArgb(215, 229, 249) : Color.FromArgb(56, 73, 101);
            button.FlatAppearance.MouseDownBackColor = light ? Color.FromArgb(200, 218, 245) : Color.FromArgb(64, 85, 119);
            button.Cursor = Cursors.Hand;
        }
        else if (root is CheckBox check) { check.FlatStyle = FlatStyle.Flat; check.BackColor = check.Parent?.BackColor ?? canvas; check.ForeColor = text; check.UseVisualStyleBackColor = false; }
        else if (root is DataGridView grid)
        {
            grid.BackgroundColor = surface; grid.GridColor = border;
            grid.EnableHeadersVisualStyles = false; grid.BorderStyle = BorderStyle.None;
            grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            grid.ColumnHeadersDefaultCellStyle.BackColor = raised;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = muted;
            grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = raised;
            grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = text;
            grid.DefaultCellStyle.BackColor = surface; grid.DefaultCellStyle.ForeColor = text;
            grid.DefaultCellStyle.SelectionBackColor = light ? Color.FromArgb(207, 224, 249) : Color.FromArgb(53, 76, 109);
            grid.DefaultCellStyle.SelectionForeColor = text;
            grid.AlternatingRowsDefaultCellStyle.BackColor = input;
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
        }
        else if (root is ListView list)
        {
            list.BackColor = input; list.ForeColor = text; list.BorderStyle = BorderStyle.None;
            list.OwnerDraw = true;
            if (!state.Hooked)
            {
                list.DrawColumnHeader += (_, e) =>
                {
                    bool isLight = States.GetOrCreateValue(list).Light;
                    using var fill = new SolidBrush(isLight ? Color.FromArgb(231, 238, 248) : Raised);
                    e.Graphics.FillRectangle(fill, e.Bounds);
                    TextRenderer.DrawText(e.Graphics, e.Header?.Text ?? "", list.Font, Rectangle.Inflate(e.Bounds, -7, 0), isLight ? Color.FromArgb(100, 116, 139) : Muted, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                };
                list.DrawItem += (_, e) => { if (list.View != View.Details) e.DrawDefault = true; };
                list.DrawSubItem += (_, e) =>
                {
                    bool isLight = States.GetOrCreateValue(list).Light;
                    Color fill = e.Item?.Selected == true ? isLight ? Color.FromArgb(207, 224, 249) : Color.FromArgb(53, 76, 109) : list.BackColor;
                    using var brush = new SolidBrush(fill); e.Graphics.FillRectangle(brush, e.Bounds);
                    TextRenderer.DrawText(e.Graphics, e.SubItem?.Text ?? "", list.Font, Rectangle.Inflate(e.Bounds, -6, 0), list.ForeColor, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                };
            }
        }
        else if (root is ListBox listBox) { listBox.BackColor = input; listBox.ForeColor = text; listBox.BorderStyle = BorderStyle.None; }
        else if (root is PictureBox) { root.BackColor = canvas; }
        else
        {
            root.BackColor = root.Parent?.BackColor ?? canvas;
            root.ForeColor = root is Label label && !label.Font.Bold ? muted : text;
        }
        if (root is ToolStrip strip)
        {
            strip.Renderer = new PaletteMenuRenderer(light);
            strip.BackColor = surface; strip.ForeColor = text;
        }
        if (root.ContextMenuStrip != null && root.ContextMenuStrip != root) Apply(root.ContextMenuStrip, light);
        foreach (Control child in root.Controls) Apply(child, light);
        if (!state.Hooked)
        {
            root.ControlAdded += (_, e) => { if (e.Control != null) Apply(e.Control, States.GetOrCreateValue(root).Light); };
            state.Hooked = true;
        }
    }

    public static void SetCaption(Form form, bool light = false)
    {
        if (!form.IsHandleCreated) return;
        try
        {
            int dark = light ? 0 : 1;
            DwmSetWindowAttribute(form.Handle, 20, ref dark, sizeof(int));
            int caption = ColorTranslator.ToWin32(light ? Color.FromArgb(231, 238, 248) : Canvas);
            DwmSetWindowAttribute(form.Handle, 35, ref caption, sizeof(int));
            int text = ColorTranslator.ToWin32(light ? Color.FromArgb(30, 41, 59) : Text);
            DwmSetWindowAttribute(form.Handle, 36, ref text, sizeof(int));
        }
        catch (DllNotFoundException) { }
        catch (EntryPointNotFoundException) { }
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

    private sealed class PaletteMenuRenderer(bool light) : ToolStripProfessionalRenderer(new PaletteColors(light))
    {
        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled ? light ? Color.FromArgb(30, 41, 59) : Text : light ? Color.Gray : Muted;
            base.OnRenderItemText(e);
        }
    }
    private sealed class PaletteColors(bool light) : ProfessionalColorTable
    {
        private Color Background => light ? Color.FromArgb(245, 248, 252) : Surface;
        private Color Hover => light ? Color.FromArgb(215, 229, 249) : Raised;
        public override Color ToolStripDropDownBackground => Background;
        public override Color ImageMarginGradientBegin => Background;
        public override Color ImageMarginGradientMiddle => Background;
        public override Color ImageMarginGradientEnd => Background;
        public override Color MenuItemSelected => Hover;
        public override Color MenuItemSelectedGradientBegin => Hover;
        public override Color MenuItemSelectedGradientEnd => Hover;
        public override Color MenuItemPressedGradientBegin => Hover;
        public override Color MenuItemPressedGradientEnd => Hover;
        public override Color MenuBorder => light ? Color.LightGray : Border;
        public override Color MenuItemBorder => Hover;
        public override Color SeparatorDark => light ? Color.LightGray : Border;
        public override Color SeparatorLight => Background;
        public override Color CheckBackground => Hover;
        public override Color CheckSelectedBackground => Hover;
    }
}

/// <summary>Paint the complete tab strip, including otherwise-white unused native chrome.</summary>
internal sealed class ThemeTabControl : TabControl
{
    public ThemeTabControl()
    {
        DrawMode = TabDrawMode.OwnerDrawFixed;
        Padding = new Point(12, 7);
    }
    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        if (e.Index < 0 || e.Index >= TabPages.Count) return;
        DrawTab(e.Graphics, e.Bounds, e.Index);
    }
    private void DrawTab(Graphics graphics, Rectangle bounds, int index)
    {
        bool selected = index == SelectedIndex;
        bounds.Inflate(-1, -1);
        using var brush = new SolidBrush(selected ? AppTheme.Raised : AppTheme.Canvas);
        graphics.FillRectangle(brush, bounds);
        TextRenderer.DrawText(graphics, TabPages[index].Text, Font, bounds, selected ? AppTheme.Text : AppTheme.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        if (selected)
        {
            using var pen = new Pen(AppTheme.Accent, 2);
            graphics.DrawLine(pen, bounds.Left + 9, bounds.Bottom - 2, bounds.Right - 9, bounds.Bottom - 2);
        }
    }
    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (m.Msg != 0x000F || !IsHandleCreated || TabCount == 0) return;
        using Graphics graphics = Graphics.FromHwnd(Handle);
        using var fill = new SolidBrush(AppTheme.Canvas);
        graphics.FillRectangle(fill, 0, 0, Width, Math.Max(0, DisplayRectangle.Top - 2));
        for (int i = 0; i < TabCount; i++) DrawTab(graphics, GetTabRect(i), i);
        using var border = new Pen(AppTheme.Canvas, 4);
        graphics.DrawRectangle(border, 1, DisplayRectangle.Top - 2, Math.Max(0, Width - 3), Math.Max(0, Height - DisplayRectangle.Top));
    }
}

internal sealed class ThemeGroupBox : GroupBox
{
    public ThemeGroupBox()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(BackColor);
        Size title = TextRenderer.MeasureText(Text, Font);
        int top = Math.Max(1, title.Height / 2);
        using var pen = new Pen(AppTheme.Border);
        e.Graphics.DrawRectangle(pen, 0, top, Math.Max(0, Width - 1), Math.Max(0, Height - top - 1));
        var bounds = new Rectangle(9, 0, Math.Min(title.Width + 6, Math.Max(0, Width - 18)), title.Height);
        using var fill = new SolidBrush(BackColor);
        e.Graphics.FillRectangle(fill, bounds);
        TextRenderer.DrawText(e.Graphics, Text, Font, bounds, ForeColor, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }
}
