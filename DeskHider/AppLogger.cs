namespace DeskHider;

public static class AppLogger
{
    private static readonly object Sync = new();
    public static readonly string LogPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DeskHider", "DeskHider.log");

    public static void Error(string area, Exception exception) => Write("ERROR", area + ": " + exception);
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
                Directory.CreateDirectory(Path.GetDirectoryName(LogPath)!);
                File.AppendAllText(LogPath, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} [{level}] {message}{Environment.NewLine}");
            }
        }
        catch { }
    }
}
