namespace Orbit;

public static class AppLogger
{
    private static readonly object Sync = new();
    public static readonly string LogPath = Path.Combine(AppPaths.LocalDirectory, "Orbit.log");

    // Exception messages may contain user paths or excerpts from malformed input.
    public static void Error(string area, Exception exception) => Write("ERROR", $"{area}: {exception.GetType().Name} (0x{exception.HResult:X8})");
    public static void Info(string message) => Write("INFO", message);

    public static string ReadRecent(int maxLines = 30)
    {
        try { return string.Join(Environment.NewLine, File.ReadLines(LogPath).TakeLast(maxLines)); }
        catch { return ""; }
    }

    private static void Write(string level, string message)
    {
        try
        {
            lock (Sync)
            {
                if (!LocalPathPolicy.IsUnlinkedLocalPath(LogPath) || !LocalPathPolicy.IsUnlinkedLocalPath(LogPath + ".previous")) return;
                Directory.CreateDirectory(Path.GetDirectoryName(LogPath)!);
                if (File.Exists(LogPath) && new FileInfo(LogPath).Length >= 1024 * 1024)
                    File.Move(LogPath, LogPath + ".previous", overwrite: true);
                File.AppendAllText(LogPath, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} [{level}] {message}{Environment.NewLine}");
            }
        }
        catch { }
    }
}
