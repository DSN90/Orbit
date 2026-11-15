namespace Orbit;

public static class AppPaths
{
    public static string ConfigurationDirectory => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Orbit");
    public static string LocalDirectory => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Orbit");
    public static string ScreenshotHistoryDirectory => Path.Combine(LocalDirectory, "Screenshots");
    public static string PicturesDirectory
    {
        get
        {
            string pictures = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
            return string.IsNullOrWhiteSpace(pictures) ? Path.Combine(LocalDirectory, "Exports") : Path.Combine(pictures, "Orbit");
        }
    }
}
