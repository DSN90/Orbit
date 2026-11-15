namespace Orbit;

public static class ConfigManager
{
    private static readonly ConfigStore Store = new(AppPaths.ConfigurationDirectory);
    public static string FilePath => Store.FilePath;
    public static Config Load() => Store.Load();
    public static bool Save(Config config) => Store.Save(config);

    public static bool Export(string destination)
    {
        try
        {
            if (!File.Exists(FilePath) && !Save(new Config())) return false;
            File.Copy(FilePath, destination, true);
            return true;
        }
        catch { return false; }
    }

    public static Config? Import(string source)
    {
        try
        {
            Config config = ConfigStore.Read(source);
            Backup();
            return Save(config) ? config : null;
        }
        catch { return null; }
    }

    public static string? Backup()
    {
        try
        {
            _ = ConfigStore.Read(FilePath);
            string backup = FilePath + "." + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + ".bak";
            if (!LocalPathPolicy.IsUnlinkedLocalPath(backup)) return null;
            File.Copy(FilePath, backup, overwrite: false);
            return backup;
        }
        catch { return null; }
    }

    public static bool SetAutoStart(bool enable)
    {
        try
        {
            string shortcut = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "Orbit.lnk");
            if (enable) StartupShortcut.Create(shortcut, Application.ExecutablePath);
            else File.Delete(shortcut);
            return true;
        }
        catch { return false; }
    }
}
