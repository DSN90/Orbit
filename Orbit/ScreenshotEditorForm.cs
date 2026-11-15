using System.Drawing.Drawing2D;

namespace Orbit;

public sealed class ScreenshotEditorForm : Form
{
    private enum Tool { Arrow, Rectangle, Mosaic, Text, Redact }
    private sealed record Mark(Tool Tool, Rectangle Bounds, Color Color, string Text);

    private readonly Bitmap _source;
    private readonly PictureBox _canvas;
    private readonly List<Mark> _marks = new();
    private Point _start;
    private Point _current;
    private bool _drawing;
    private Color _color = Color.Red;
    private Tool _tool = Tool.Arrow;

    public Bitmap? Result { get; private set; }

    public ScreenshotEditorForm(Bitmap source)
    {
        _source = new Bitmap(source);
        Text = "截图标注 / Screenshot Annotation";
        Width = Math.Min(1200, source.Width + 40);
        Height = Math.Min(850, source.Height + 110);
        StartPosition = FormStartPosition.CenterScreen;
        KeyPreview = true;

        _canvas = new PictureBox { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, Image = _source, BackColor = Color.FromArgb(30, 30, 30) };
        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 48, Padding = new Padding(8), WrapContents = false };
        var tools = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 120 };
        tools.Items.AddRange(new object[] { "箭头 / Arrow", "矩形 / Rectangle", "马赛克 / Mosaic", "文字 / Text", "隐私遮盖 / Redact" });
        tools.SelectedIndex = 0;
        tools.SelectedIndexChanged += (_, _) => _tool = (Tool)tools.SelectedIndex;
        var color = NewButton("颜色 / Color");
        var undo = NewButton("撤销 / Undo");
        var copy = NewButton("完成并复制 / Done");
        var cancel = NewButton("取消 / Cancel");
        color.Click += (_, _) => { using var d = new ColorDialog { Color = _color }; if (d.ShowDialog(this) == DialogResult.OK) _color = d.Color; };
        undo.Click += (_, _) => { if (_marks.Count > 0) _marks.RemoveAt(_marks.Count - 1); _canvas.Invalidate(); };
        copy.Click += (_, _) => { Result = RenderResult(); DialogResult = DialogResult.OK; Close(); };
        cancel.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };
        toolbar.Controls.AddRange(new Control[] { tools, color, undo, copy, cancel });

        _canvas.Paint += CanvasPaint;
        _canvas.MouseDown += CanvasMouseDown;
        _canvas.MouseMove += (_, e) => { if (_drawing) { _current = ToImagePoint(e.Location); _canvas.Invalidate(); } };
        _canvas.MouseUp += CanvasMouseUp;
        KeyDown += (_, e) => { if (e.KeyCode == Keys.Escape) { DialogResult = DialogResult.Cancel; Close(); } };
        Controls.Add(_canvas);
        Controls.Add(toolbar);
        AppTheme.Apply(this);
    }

    private static Button NewButton(string text) => new() { Text = text, AutoSize = true };

    private void CanvasMouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        _start = _current = ToImagePoint(e.Location);
        if (_tool == Tool.Text)
        {
            using var prompt = new TextPromptForm();
            if (prompt.ShowDialog(this) == DialogResult.OK && prompt.Value.Length > 0)
                _marks.Add(new Mark(Tool.Text, new Rectangle(_start, Size.Empty), _color, prompt.Value));
            _canvas.Invalidate();
            return;
        }
        _drawing = true;
    }

    private void CanvasMouseUp(object? sender, MouseEventArgs e)
    {
        if (!_drawing) return;
        _drawing = false;
        _current = ToImagePoint(e.Location);
        _marks.Add(new Mark(_tool, Normalize(_start, _current), _color, ""));
        _canvas.Invalidate();
    }

    private void CanvasPaint(object? sender, PaintEventArgs e)
    {
        Rectangle display = GetDisplayRectangle();
        float sx = display.Width / (float)_source.Width;
        float sy = display.Height / (float)_source.Height;
        foreach (Mark mark in _marks) DrawMark(e.Graphics, mark, display, sx, sy, true);
        if (_drawing) DrawMark(e.Graphics, new Mark(_tool, Normalize(_start, _current), _color, ""), display, sx, sy, true);
    }

    private void DrawMark(Graphics graphics, Mark mark, Rectangle display, float sx, float sy, bool preview)
    {
        RectangleF bounds = new(display.Left + mark.Bounds.X * sx, display.Top + mark.Bounds.Y * sy,
            Math.Max(1, mark.Bounds.Width * sx), Math.Max(1, mark.Bounds.Height * sy));
        using var pen = new Pen(mark.Color, Math.Max(2, 3 * sx)) { EndCap = LineCap.ArrowAnchor };
        switch (mark.Tool)
        {
            case Tool.Arrow:
                graphics.DrawLine(pen, bounds.Left, bounds.Top, bounds.Right, bounds.Bottom);
                break;
            case Tool.Rectangle:
                pen.EndCap = LineCap.Flat;
                graphics.DrawRectangle(pen, bounds.X, bounds.Y, bounds.Width, bounds.Height);
                break;
            case Tool.Mosaic:
                if (preview)
                {
                    using var brush = new HatchBrush(HatchStyle.LargeCheckerBoard, Color.FromArgb(150, Color.Gray), Color.Transparent);
                    graphics.FillRectangle(brush, bounds);
                }
                break;
            case Tool.Text:
                using (var font = new Font("Microsoft YaHei UI", Math.Max(12, 20 * sx), FontStyle.Bold))
                using (var brush = new SolidBrush(mark.Color))
                    graphics.DrawString(mark.Text, font, brush, bounds.Location);
                break;
            case Tool.Redact:
                graphics.FillRectangle(Brushes.Black, bounds);
                break;
        }
    }

    private Bitmap RenderResult()
    {
        var result = new Bitmap(_source);
        foreach (Mark mark in _marks)
        {
            if (mark.Tool == Tool.Mosaic)
            {
                ApplyMosaic(result, mark.Bounds);
            }
            else if (mark.Tool == Tool.Redact) ScreenshotPrivacy.Redact(result, mark.Bounds);
            else
            {
                using Graphics graphics = Graphics.FromImage(result);
                DrawMark(graphics, mark, Rectangle.Empty, 1, 1, false);
            }
        }
        return result;
    }

    private static void ApplyMosaic(Bitmap bitmap, Rectangle requested)
    {
        Rectangle bounds = Rectangle.Intersect(new Rectangle(Point.Empty, bitmap.Size), requested);
        const int block = 12;
        using var sample = new Bitmap(bitmap);
        using var graphics = Graphics.FromImage(bitmap);
        for (int y = bounds.Top; y < bounds.Bottom; y += block)
        for (int x = bounds.Left; x < bounds.Right; x += block)
        {
            Color color = sample.GetPixel(Math.Min(x + block / 2, bounds.Right - 1), Math.Min(y + block / 2, bounds.Bottom - 1));
            using var brush = new SolidBrush(color);
            graphics.FillRectangle(brush, x, y, Math.Min(block, bounds.Right - x), Math.Min(block, bounds.Bottom - y));
        }
    }

    private Point ToImagePoint(Point point)
    {
        Rectangle rect = GetDisplayRectangle();
        return new Point(
            Math.Clamp((int)((point.X - rect.Left) * _source.Width / (float)Math.Max(1, rect.Width)), 0, _source.Width - 1),
            Math.Clamp((int)((point.Y - rect.Top) * _source.Height / (float)Math.Max(1, rect.Height)), 0, _source.Height - 1));
    }

    private Rectangle GetDisplayRectangle()
    {
        float scale = Math.Min(_canvas.ClientSize.Width / (float)_source.Width, _canvas.ClientSize.Height / (float)_source.Height);
        int width = (int)(_source.Width * scale);
        int height = (int)(_source.Height * scale);
        return new Rectangle((_canvas.ClientSize.Width - width) / 2, (_canvas.ClientSize.Height - height) / 2, width, height);
    }

    private static Rectangle Normalize(Point first, Point second) => Rectangle.FromLTRB(
        Math.Min(first.X, second.X), Math.Min(first.Y, second.Y), Math.Max(first.X, second.X), Math.Max(first.Y, second.Y));

    protected override void Dispose(bool disposing)
    {
        if (disposing) _source.Dispose();
        base.Dispose(disposing);
    }
}

internal sealed class TextPromptForm : Form
{
    private readonly TextBox _input = new() { Dock = DockStyle.Top };
    public string Value => _input.Text;
    public TextPromptForm()
    {
        Text = "文字 / Text";
        Size = new Size(420, 140);
        StartPosition = FormStartPosition.CenterParent;
        var ok = new Button { Text = "确定 / OK", Dock = DockStyle.Bottom, DialogResult = DialogResult.OK };
        Controls.Add(_input);
        Controls.Add(ok);
        AcceptButton = ok;
        AppTheme.Apply(this);
    }
}
