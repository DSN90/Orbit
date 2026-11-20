using System.Reflection;
using System.Runtime.InteropServices;
using Orbit;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        try { RunChecks(args); }
        catch (Exception e) { Console.Error.WriteLine(e.ToString()); Environment.ExitCode = 1; }
    }

    private static void RunChecks(string[] args)
    {
        int checks = 0;
        void Check(bool condition, string description)
        { if (!condition) throw new InvalidOperationException(description); checks++; }
        Check(Path.GetFileName(AppPaths.ConfigurationDirectory) == "Orbit" && Path.GetFileName(AppPaths.LocalDirectory) == "Orbit", "All application data directories use Orbit.");
        Check(Path.GetFileName(Path.GetDirectoryName(AppPaths.ScreenshotHistoryDirectory)) == "Orbit" && Path.GetFileName(AppLogger.LogPath) == "Orbit.log", "Screenshot history and log paths use Orbit.");
        if (args.Contains("--check-user-config"))
        {
            _ = ConfigStore.Read(ConfigManager.FilePath);
            Console.WriteLine("Migrated user configuration validated without modifying it.");
        }
        nint view = 1, primary = 2, secondary = 3;
        var visible = new HashSet<nint> { view, primary }; // second monitor already hidden
        bool autoHide = false;
        var desktop = new DesktopVisibilityManager(() => view, () => [primary, secondary], () => autoHide,
            visible.Contains, (h, show) => { if (show) visible.Add(h); else visible.Remove(h); });
        desktop.SetHidden(true, true);
        Check(visible.Count == 0, "Wallpaper hides visible desktop and taskbars.");
        desktop.Restore();
        Check(visible.SetEquals([view, primary]), "Do not resurrect an already hidden secondary taskbar.");
        visible.Remove(view); autoHide = true;
        desktop.SetHidden(true, true); desktop.Restore();
        Check(visible.SetEquals([primary]), "Preserve user-hidden icons and Windows automatic taskbar behavior.");
        desktop.SetHidden(true, false); view = 4; desktop.Restore();
        Check(!visible.Contains(view), "Do not reveal a replacement Explorer window.");
        var search = typeof(ConfigManager).Assembly.GetCustomAttribute<DefaultDllImportSearchPathsAttribute>();
        Check(search?.Paths == DllImportSearchPath.System32, "Native library loading is restricted to System32.");
        string folder = Path.Combine(Path.GetTempPath(), "Orbit-WindowsChecks-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            string shortcut = Path.Combine(folder, "Orbit.lnk");
            string executable = Path.Combine(folder, "a & b's 应用.exe");
            var shortcutType = typeof(ConfigManager).Assembly.GetType("Orbit.StartupShortcut", throwOnError: true)!;
            shortcutType.GetMethod("Create", BindingFlags.Static | BindingFlags.Public)!.Invoke(null, new object[] { shortcut, executable });
            object shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell", throwOnError: true)!)!;
            object? link = null;
            try
            {
                link = ((dynamic)shell).CreateShortcut(shortcut);
                Check(string.Equals((string)((dynamic)link).TargetPath, executable, StringComparison.OrdinalIgnoreCase), "Native startup shortcut preserves special characters without shell interpretation.");
                Check((string)((dynamic)link).Arguments == "--startup" && (string)((dynamic)link).WorkingDirectory == folder, "Startup uses only the fixed quiet-launch argument and uses the application directory.");
            }
            finally
            {
                if (link != null) Marshal.FinalReleaseComObject(link);
                Marshal.FinalReleaseComObject(shell);
            }
            Check(Directory.GetFiles(folder).Length == 1 && File.Exists(shortcut), "Startup creation produces only the shortcut, no scripts.");
            using var image = new Bitmap(12, 12);
            using (var graphics = Graphics.FromImage(image)) graphics.Clear(Color.FromArgb(80, 244, 33, 88));
            int originalPixel = image.GetPixel(8, 8).ToArgb();
            ScreenshotPrivacy.Redact(image, new Rectangle(-2, 2, 8, 7));
            bool opaque = true;
            for (int y = 2; y < 9; y++) for (int x = 0; x < 6; x++) opaque &= image.GetPixel(x, y).ToArgb() == Color.Black.ToArgb();
            Check(opaque && image.GetPixel(8, 8).ToArgb() == originalPixel, "Privacy redaction overwrites every selected pixel with opaque black and leaves other pixels intact.");
            string png = Path.Combine(folder, "redacted.png");
            image.Save(png, System.Drawing.Imaging.ImageFormat.Png);
            using var restored = new Bitmap(png);
            Check(restored.GetPixel(2, 4).ToArgb() == Color.Black.ToArgb(), "Saved redaction remains opaque and contains no source pixels in the masked region.");
        }
        finally { Directory.Delete(folder, recursive: true); }
        Console.WriteLine($"PASS: {checks} Windows startup, branding, native library and screenshot privacy checks.");
    }
}
