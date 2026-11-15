using System.Drawing.Imaging;

namespace Orbit;

/// <summary>
/// 截屏助手
/// </summary>
public static class ScreenshotHelper
{
    /// <summary>
    /// 截取整个屏幕并复制到剪贴板
    /// </summary>
    public static bool CaptureScreenToClipboard()
    {
        try
        {
            // 获取屏幕尺寸
            int minX = Screen.AllScreens.Min(s => s.Bounds.X);
            int minY = Screen.AllScreens.Min(s => s.Bounds.Y);
            int maxX = Screen.AllScreens.Max(s => s.Bounds.X + s.Bounds.Width);
            int maxY = Screen.AllScreens.Max(s => s.Bounds.Y + s.Bounds.Height);

            Rectangle bounds = new Rectangle(minX, minY, maxX - minX, maxY - minY);

            using (Bitmap bitmap = new Bitmap(bounds.Width, bounds.Height, PixelFormat.Format32bppArgb))
            {
                using (Graphics graphics = Graphics.FromImage(bitmap))
                {
                    graphics.CopyFromScreen(bounds.X, bounds.Y, 0, 0, bounds.Size, CopyPixelOperation.SourceCopy);
                }
                bool copied = SetClipboardImageWithRetry(bitmap);
                if (copied) RecordOptionalHistory(bitmap);
                return copied;
            }
        }
        catch (Exception ex)
        {
            AppDialog.Show($"截屏失败: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
        }
    }

    /// <summary>
    /// 区域截图 - 显示选择界面
    /// </summary>
    public static bool CaptureRegionToClipboard()
    {
        try
        {
            using (var selectForm = new RegionSelectForm())
            {
                if (selectForm.ShowDialog() == DialogResult.OK)
                {
                    Rectangle region = selectForm.SelectedRegion;
                    if (region.Width > 0 && region.Height > 0)
                    {
                        using (Bitmap bitmap = new Bitmap(region.Width, region.Height, PixelFormat.Format32bppArgb))
                        {
                            using (Graphics graphics = Graphics.FromImage(bitmap))
                            {
                                graphics.CopyFromScreen(region.X, region.Y, 0, 0, region.Size, CopyPixelOperation.SourceCopy);
                            }

                            Bitmap output = bitmap;
                            Bitmap? edited = null;
                            if (ScreenshotHistoryManager.CurrentConfig.OpenAnnotationAfterRegionCapture)
                            {
                                using var editor = new ScreenshotEditorForm(bitmap);
                                if (editor.ShowDialog() != DialogResult.OK || editor.Result is null) return false;
                                edited = editor.Result;
                                output = edited;
                            }
                            bool copied = SetClipboardImageWithRetry(output);
                            if (copied) RecordOptionalHistory(output);
                            edited?.Dispose();
                            return copied;
                        }
                    }
                }
            }
            return false;
        }
        catch (Exception ex)
        {
            AppDialog.Show($"区域截屏失败: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
        }
    }

    /// <summary>
    /// 截取指定区域并复制到剪贴板
    /// </summary>
    public static bool CaptureRegionToClipboard(Rectangle region)
    {
        try
        {
            using (Bitmap bitmap = new Bitmap(region.Width, region.Height, PixelFormat.Format32bppArgb))
            {
                using (Graphics graphics = Graphics.FromImage(bitmap))
                {
                    graphics.CopyFromScreen(region.X, region.Y, 0, 0, region.Size, CopyPixelOperation.SourceCopy);
                }

                bool copied = SetClipboardImageWithRetry(bitmap);
                if (copied) RecordOptionalHistory(bitmap);
                return copied;
            }
        }
        catch (Exception ex)
        {
            AppDialog.Show($"截屏失败: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
        }
    }

    private static void RecordOptionalHistory(Image image)
    {
        try { ScreenshotHistoryManager.Record(image); }
        catch (Exception e) { AppLogger.Error("Screenshot storage", e); }
    }

    private static bool SetClipboardImageWithRetry(Image image)
    {
        for (int attempt = 0; attempt < 4; attempt++)
        {
            try
            {
                using var clipboardCopy = new Bitmap(image);
                Clipboard.SetDataObject(clipboardCopy, true);
                return true;
            }
            catch
            {
                if (attempt < 3) Thread.Sleep(75);
            }
        }

        return false;
    }
}
