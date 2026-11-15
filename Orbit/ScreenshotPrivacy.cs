namespace Orbit;

public static class ScreenshotPrivacy
{
    public static void Redact(Bitmap image, Rectangle requested)
    {
        Rectangle bounds = Rectangle.Intersect(new Rectangle(Point.Empty, image.Size), requested);
        if (bounds.IsEmpty) return;
        using var graphics = Graphics.FromImage(image);
        graphics.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy;
        graphics.FillRectangle(Brushes.Black, bounds);
    }
}
