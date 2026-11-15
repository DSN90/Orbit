using System.Drawing.Imaging;

namespace Orbit;

public sealed class ScreenshotHistoryItem
{
    public required string FilePath { get; init; }
    public required DateTime CreatedAt { get; init; }
    public required Size Size { get; init; }
}

public static class ScreenshotHistoryManager
{
    private static readonly object Sync = new();
    private static string HistoryDirectory => AppPaths.ScreenshotHistoryDirectory;

    public static Config CurrentConfig { get; set; } = new();

    public static void Record(Image image)
    {
        Config config = CurrentConfig;
        if (!config.EnableScreenshotHistory && !config.AutoSaveScreenshots) return;

        lock (Sync)
        {
            if (config.EnableScreenshotHistory)
            {
                EnsureLocalDirectory(HistoryDirectory);
                string historyPath = Path.Combine(HistoryDirectory, $"{DateTime.Now:yyyyMMdd-HHmmss-fff}.png");
                image.Save(historyPath, ImageFormat.Png);
                TrimHistory(Math.Clamp(config.ScreenshotHistoryLimit, 1, 200));
            }

            if (config.AutoSaveScreenshots)
            {
                string directory = string.IsNullOrWhiteSpace(config.ScreenshotSaveDirectory)
                    ? AppPaths.PicturesDirectory
                    : config.ScreenshotSaveDirectory;
                EnsureLocalDirectory(directory);
                string extension = config.ScreenshotFormat.Equals("JPEG", StringComparison.OrdinalIgnoreCase) ? "jpg" : "png";
                string path = Path.Combine(directory, $"Orbit-{DateTime.Now:yyyyMMdd-HHmmss-fff}.{extension}");
                image.Save(path, extension == "jpg" ? ImageFormat.Jpeg : ImageFormat.Png);
            }
        }
    }

    public static IReadOnlyList<ScreenshotHistoryItem> GetItems()
    {
        if (!LocalPathPolicy.IsUnlinkedLocalPath(HistoryDirectory) || !Directory.Exists(HistoryDirectory)) return Array.Empty<ScreenshotHistoryItem>();
        var items = new List<ScreenshotHistoryItem>();
        foreach (string path in Directory.EnumerateFiles(HistoryDirectory, "*.png").Where(LocalPathPolicy.IsUnlinkedLocalPath))
        {
            try
            {
                using var image = Image.FromFile(path);
                items.Add(new ScreenshotHistoryItem { FilePath = path, CreatedAt = File.GetCreationTime(path), Size = image.Size });
            }
            catch (Exception e) when (e is ArgumentException or IOException or OutOfMemoryException or UnauthorizedAccessException) { }
        }
        return items.OrderByDescending(item => item.CreatedAt).ToList();
    }

    public static void Clear()
    {
        if (!LocalPathPolicy.IsUnlinkedLocalPath(HistoryDirectory) || !Directory.Exists(HistoryDirectory)) return;
        foreach (string file in Directory.EnumerateFiles(HistoryDirectory, "*.png"))
        {
            try { if (LocalPathPolicy.IsUnlinkedLocalPath(file)) File.Delete(file); } catch { }
        }
    }

    public static string DirectoryPath => HistoryDirectory;

    private static void TrimHistory(int limit)
    {
        foreach (string file in Directory.EnumerateFiles(HistoryDirectory, "*.png")
                     .OrderByDescending(File.GetCreationTime).Skip(limit))
        {
            try { if (LocalPathPolicy.IsUnlinkedLocalPath(file)) File.Delete(file); } catch { }
        }
    }

    private static void EnsureLocalDirectory(string path)
    {
        if (!LocalPathPolicy.IsUnlinkedLocalPath(path)) throw new IOException("截图只能保存在普通本地目录中 / Use an ordinary local folder for screenshots.");
        Directory.CreateDirectory(path);
    }
}
