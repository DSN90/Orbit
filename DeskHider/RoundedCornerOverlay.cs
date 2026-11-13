using System.Drawing.Drawing2D;

namespace DeskHider;

public sealed class RoundedCornerOverlay : Form
{
    private readonly System.Windows.Forms.Timer _colorTimer;
    private readonly Dictionary<string, Color[]> _sampledColors = new();
    private int _cornerRadius;
    private bool _useFixedColor;
    private Color _fixedColor;

    public RoundedCornerOverlay(int cornerRadius, bool useFixedColor, Color fixedColor)
    {
        _cornerRadius = cornerRadius;
        _useFixedColor = useFixedColor;
        _fixedColor = fixedColor;

        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        Bounds = SystemInformation.VirtualScreen;
        BackColor = Color.Magenta;
        TransparencyKey = Color.Magenta;
        DoubleBuffered = true;

        _colorTimer = new System.Windows.Forms.Timer { Interval = 250 };
        _colorTimer.Tick += (_, _) =>
        {
            if (!_useFixedColor)
            {
                SampleDesktopColors();
                Invalidate();
            }
        };
        _colorTimer.Start();
        SampleDesktopColors();
    }

    public void UpdateSettings(int radius, bool useFixedColor, Color fixedColor)
    {
        _cornerRadius = radius;
        _useFixedColor = useFixedColor;
        _fixedColor = fixedColor;
        if (!useFixedColor) SampleDesktopColors();
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.SmoothingMode = SmoothingMode.None;
        e.Graphics.Clear(TransparencyKey);

        foreach (Screen screen in Screen.AllScreens)
        {
            Rectangle bounds = screen.Bounds;
            bounds.Offset(-SystemInformation.VirtualScreen.X, -SystemInformation.VirtualScreen.Y);
            DrawScreenCorners(e.Graphics, bounds, GetColors(screen));
        }
    }

    private void DrawScreenCorners(Graphics graphics, Rectangle bounds, Color[] colors)
    {
        int radius = Math.Min(_cornerRadius, Math.Min(bounds.Width, bounds.Height) / 2);
        int diameter = radius * 2;
        using var transparentBrush = new SolidBrush(TransparencyKey);

        using (var brush = new SolidBrush(colors[0]))
            graphics.FillRectangle(brush, bounds.Left, bounds.Top, radius, radius);
        graphics.FillEllipse(transparentBrush, bounds.Left, bounds.Top, diameter, diameter);
        using (var brush = new SolidBrush(colors[1]))
            graphics.FillRectangle(brush, bounds.Right - radius, bounds.Top, radius, radius);
        graphics.FillEllipse(transparentBrush, bounds.Right - diameter, bounds.Top, diameter, diameter);
        using (var brush = new SolidBrush(colors[2]))
            graphics.FillRectangle(brush, bounds.Left, bounds.Bottom - radius, radius, radius);
        graphics.FillEllipse(transparentBrush, bounds.Left, bounds.Bottom - diameter, diameter, diameter);
        using (var brush = new SolidBrush(colors[3]))
            graphics.FillRectangle(brush, bounds.Right - radius, bounds.Bottom - radius, radius, radius);
        graphics.FillEllipse(transparentBrush, bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter);
    }

    private Color[] GetColors(Screen screen)
    {
        if (_useFixedColor) return new[] { _fixedColor, _fixedColor, _fixedColor, _fixedColor };
        return _sampledColors.TryGetValue(screen.DeviceName, out Color[]? colors)
            ? colors
            : new[] { Color.Black, Color.Black, Color.Black, Color.Black };
    }

    private void SampleDesktopColors()
    {
        foreach (Screen screen in Screen.AllScreens)
        {
            try
            {
                int inset = Math.Max(_cornerRadius + 4, 8);
                var points = new[]
                {
                    new Point(screen.Bounds.Left + inset, screen.Bounds.Top + inset),
                    new Point(screen.Bounds.Right - inset - 1, screen.Bounds.Top + inset),
                    new Point(screen.Bounds.Left + inset, screen.Bounds.Bottom - inset - 1),
                    new Point(screen.Bounds.Right - inset - 1, screen.Bounds.Bottom - inset - 1)
                };

                using var bitmap = new Bitmap(4, 1);
                using (Graphics graphics = Graphics.FromImage(bitmap))
                {
                    for (int i = 0; i < points.Length; i++)
                    {
                        graphics.CopyFromScreen(points[i], new Point(i, 0), new Size(1, 1));
                    }
                }

                var colors = new Color[4];
                for (int i = 0; i < 4; i++)
                {
                    colors[i] = bitmap.GetPixel(i, 0);
                }
                _sampledColors[screen.DeviceName] = colors;
            }
            catch
            {
                if (!_sampledColors.ContainsKey(screen.DeviceName))
                {
                    _sampledColors[screen.DeviceName] = new[] { Color.Black, Color.Black, Color.Black, Color.Black };
                }
            }
        }
    }

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams cp = base.CreateParams;
            cp.ExStyle |= 0x80;
            cp.ExStyle |= 0x20;
            cp.ExStyle |= 0x08000000;
            return cp;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _colorTimer.Dispose();
        base.Dispose(disposing);
    }
}
