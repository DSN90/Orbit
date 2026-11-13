namespace DeskHider;

/// <summary>
/// 区域截图选择窗体
/// </summary>
public class RegionSelectForm : Form
{
    private readonly Rectangle _virtualBounds = SystemInformation.VirtualScreen;
    private Point _startPoint;
    private Point _endPoint;
    private bool _isSelecting;
    private Bitmap? _screenshot;
    private Rectangle _selectedRegion;

    public Rectangle SelectedRegion => _selectedRegion;

    public RegionSelectForm()
    {
        InitializeForm();
        CaptureScreen();
    }

    private void InitializeForm()
    {
        // 全屏无边框窗口
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        Bounds = _virtualBounds;
        TopMost = true;
        Cursor = Cursors.Cross;
        DoubleBuffered = true;
        KeyPreview = true;
        ShowInTaskbar = false;
        BackColor = Color.Black;
        Opacity = 1.0;

        // 事件
        MouseDown += RegionSelectForm_MouseDown;
        MouseMove += RegionSelectForm_MouseMove;
        MouseUp += RegionSelectForm_MouseUp;
        Paint += RegionSelectForm_Paint;
        KeyDown += RegionSelectForm_KeyDown;
    }

    private void CaptureScreen()
    {
        // 获取所有屏幕的边界
        _screenshot = new Bitmap(_virtualBounds.Width, _virtualBounds.Height);
        using (Graphics g = Graphics.FromImage(_screenshot))
        {
            g.CopyFromScreen(_virtualBounds.Location, Point.Empty, _virtualBounds.Size);
        }
    }

    private void RegionSelectForm_MouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            _isSelecting = true;
            _startPoint = e.Location;
            _endPoint = e.Location;
        }
        else if (e.Button == MouseButtons.Right)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }
    }

    private void RegionSelectForm_MouseMove(object? sender, MouseEventArgs e)
    {
        if (_isSelecting)
        {
            _endPoint = e.Location;
            if ((ModifierKeys & Keys.Shift) != 0)
            {
                int size = Math.Max(Math.Abs(_endPoint.X - _startPoint.X), Math.Abs(_endPoint.Y - _startPoint.Y));
                _endPoint = new Point(_startPoint.X + Math.Sign(_endPoint.X - _startPoint.X) * size,
                    _startPoint.Y + Math.Sign(_endPoint.Y - _startPoint.Y) * size);
            }
            Invalidate();
        }
        else
        {
            Invalidate();
        }
    }

    private void RegionSelectForm_MouseUp(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && _isSelecting)
        {
            _isSelecting = false;
            _endPoint = e.Location;

            // 计算选择区域
            int x = Math.Min(_startPoint.X, _endPoint.X);
            int y = Math.Min(_startPoint.Y, _endPoint.Y);
            int width = Math.Abs(_endPoint.X - _startPoint.X);
            int height = Math.Abs(_endPoint.Y - _startPoint.Y);

            if (width > 5 && height > 5)
            {
                _selectedRegion = new Rectangle(
                    x + _virtualBounds.X,
                    y + _virtualBounds.Y,
                    width,
                    height);
                DialogResult = DialogResult.OK;
            }
            else
            {
                DialogResult = DialogResult.Cancel;
            }

            Close();
        }
    }

    private void RegionSelectForm_Paint(object? sender, PaintEventArgs e)
    {
        if (_screenshot != null)
        {
            e.Graphics.DrawImage(_screenshot, 0, 0);
            using var dimBrush = new SolidBrush(Color.FromArgb(115, 0, 0, 0));
            e.Graphics.FillRectangle(dimBrush, ClientRectangle);
        }

        if (_isSelecting)
        {
            int x = Math.Min(_startPoint.X, _endPoint.X);
            int y = Math.Min(_startPoint.Y, _endPoint.Y);
            int width = Math.Abs(_endPoint.X - _startPoint.X);
            int height = Math.Abs(_endPoint.Y - _startPoint.Y);

            Rectangle selection = new Rectangle(x, y, width, height);
            if (_screenshot != null && width > 0 && height > 0)
            {
                e.Graphics.DrawImage(_screenshot, selection, selection, GraphicsUnit.Pixel);
            }

            using (Pen pen = new Pen(AppTheme.Accent, 2))
            {
                e.Graphics.DrawRectangle(pen, selection);
            }

            // 显示尺寸信息
            string info = $"{width} x {height}";
            using (Font font = new Font("Arial", 12))
            using (Brush brush = new SolidBrush(AppTheme.Text))
            using (Brush bgBrush = new SolidBrush(Color.FromArgb(235, AppTheme.Canvas)))
            {
                SizeF textSize = e.Graphics.MeasureString(info, font);
                PointF textPoint = new PointF(x + 5, y + 5);
                e.Graphics.FillRectangle(bgBrush, textPoint.X - 3, textPoint.Y - 3, textSize.Width + 6, textSize.Height + 6);
                e.Graphics.DrawString(info, font, brush, textPoint);
            }
        }

        DrawMagnifier(e.Graphics);
    }

    private void RegionSelectForm_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }
        else if (_isSelecting && e.KeyCode is Keys.Left or Keys.Right or Keys.Up or Keys.Down)
        {
            int step = e.Shift ? 10 : 1;
            _endPoint.Offset(e.KeyCode == Keys.Left ? -step : e.KeyCode == Keys.Right ? step : 0,
                e.KeyCode == Keys.Up ? -step : e.KeyCode == Keys.Down ? step : 0);
            Invalidate();
            e.Handled = true;
        }
        else if (e.KeyCode == Keys.Space && NativeMethods.GetCursorPos(out NativeMethods.POINT point))
        {
            IntPtr window = WindowManager.GetRootWindow(NativeMethods.WindowFromPoint(point));
            if (window != IntPtr.Zero && NativeMethods.GetWindowRect(window, out NativeMethods.RECT rect))
            {
                _selectedRegion = Rectangle.Intersect(_virtualBounds,
                    Rectangle.FromLTRB(rect.Left, rect.Top, rect.Right, rect.Bottom));
                DialogResult = _selectedRegion.Width > 0 && _selectedRegion.Height > 0 ? DialogResult.OK : DialogResult.Cancel;
                Close();
            }
        }
    }

    private void DrawMagnifier(Graphics graphics)
    {
        if (_screenshot is null) return;
        Point cursor = PointToClient(Cursor.Position);
        int sourceSize = 18;
        Rectangle source = new Rectangle(
            Math.Clamp(cursor.X - sourceSize / 2, 0, Math.Max(0, _screenshot.Width - sourceSize)),
            Math.Clamp(cursor.Y - sourceSize / 2, 0, Math.Max(0, _screenshot.Height - sourceSize)),
            sourceSize, sourceSize);
        int boxSize = 126;
        int x = cursor.X + 24 + boxSize > ClientSize.Width ? cursor.X - boxSize - 24 : cursor.X + 24;
        int y = cursor.Y + 24 + boxSize > ClientSize.Height ? cursor.Y - boxSize - 24 : cursor.Y + 24;
        Rectangle destination = new Rectangle(x, y, boxSize, boxSize);
        graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
        graphics.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
        graphics.DrawImage(_screenshot, destination, source, GraphicsUnit.Pixel);
        using var border = new Pen(AppTheme.Accent, 2);
        graphics.DrawRectangle(border, destination);
        using var cross = new Pen(Color.Red, 1);
        graphics.DrawLine(cross, destination.Left + boxSize / 2, destination.Top, destination.Left + boxSize / 2, destination.Bottom);
        graphics.DrawLine(cross, destination.Left, destination.Top + boxSize / 2, destination.Right, destination.Top + boxSize / 2);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _screenshot?.Dispose();
        }
        base.Dispose(disposing);
    }
}
