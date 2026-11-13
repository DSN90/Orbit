using System.Drawing.Imaging;

namespace DeskHider;

public sealed class ScreenshotHistoryItem
{
    public required string FilePath { get; init; }
    public required DateTime CreatedAt { get; init; }
    public required Size Size { get; init; }
}

public static class ScreenshotHistoryManager
{
    private static readonly object Sync = new();
    private static readonly string HistoryDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DeskHider", "Screenshots");

    public static Config CurrentConfig { get; set; } = new();

    public static void Record(Image image)
    {
        Config config = CurrentConfig;
        if (!config.EnableScreenshotHistory && !config.AutoSaveScreenshots) return;

        lock (Sync)
        {
            Directory.CreateDirectory(HistoryDirectory);
            if (config.EnableScreenshotHistory)
            {
                string historyPath = Path.Combine(HistoryDirectory, $"{DateTime.Now:yyyyMMdd-HHmmss-fff}.png");
                image.Save(historyPath, ImageFormat.Png);
                TrimHistory(Math.Clamp(config.ScreenshotHistoryLimit, 1, 200));
            }

            if (config.AutoSaveScreenshots)
            {
                string directory = string.IsNullOrWhiteSpace(config.ScreenshotSaveDirectory)
                    ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "DeskHider")
                    : config.ScreenshotSaveDirectory;
                Directory.CreateDirectory(directory);
                string extension = config.ScreenshotFormat.Equals("JPEG", StringComparison.OrdinalIgnoreCase) ? "jpg" : "png";
                string path = Path.Combine(directory, $"Orbit-{DateTime.Now:yyyyMMdd-HHmmss-fff}.{extension}");
                image.Save(path, extension == "jpg" ? ImageFormat.Jpeg : ImageFormat.Png);
            }
        }
    }

    public static IReadOnlyList<ScreenshotHistoryItem> GetItems()
    {
        if (!Directory.Exists(HistoryDirectory)) return Array.Empty<ScreenshotHistoryItem>();
        return Directory.EnumerateFiles(HistoryDirectory, "*.png")
            .Select(path =>
            {
                using var image = Image.FromFile(path);
                return new ScreenshotHistoryItem
                {
                    FilePath = path,
                    CreatedAt = File.GetCreationTime(path),
                    Size = image.Size
                };
            })
            .OrderByDescending(item => item.CreatedAt)
            .ToList();
    }

    public static void Clear()
    {
        if (!Directory.Exists(HistoryDirectory)) return;
        foreach (string file in Directory.EnumerateFiles(HistoryDirectory, "*.png"))
        {
            try { File.Delete(file); } catch { }
        }
    }

    public static string DirectoryPath => HistoryDirectory;

    private static void TrimHistory(int limit)
    {
        foreach (string file in Directory.EnumerateFiles(HistoryDirectory, "*.png")
                     .OrderByDescending(File.GetCreationTime).Skip(limit))
        {
            try { File.Delete(file); } catch { }
        }
    }
}
