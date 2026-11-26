using System.Reflection;
using System.Runtime.InteropServices;
using Orbit;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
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
        nint icons = 1, primary = 2, secondary = 3, desktopHost = 10, desktopView = 11, wallpaper = 12;
        var visible = new HashSet<nint> { icons, primary, desktopHost, desktopView, wallpaper }; // second monitor already hidden
        var hidden = new List<nint>();
        bool autoHide = false;
        var desktop = new DesktopVisibilityManager(() => icons, () => [primary, secondary], () => autoHide,
            visible.Contains, (h, show) => { if (show) visible.Add(h); else { hidden.Add(h); visible.Remove(h); } });
        desktop.SetHidden(true, true);
        Check(visible.SetEquals([desktopHost, desktopView, wallpaper]), "Hide icons and selected taskbars without hiding the desktop or dynamic wallpaper.");
        desktop.SetHidden(true, true);
        Check(hidden.SequenceEqual([icons, primary]), "Repeated hiding does not affect wallpaper or replace the saved icon state.");
        desktop.Restore();
        Check(visible.SetEquals([icons, primary, desktopHost, desktopView, wallpaper]), "Restore icons without resurrecting an already hidden secondary taskbar.");
        visible.Remove(icons); autoHide = true;
        desktop.SetHidden(true, true); desktop.Restore();
        Check(visible.SetEquals([primary, desktopHost, desktopView, wallpaper]), "Preserve user-hidden icons and Windows automatic taskbar behavior.");
        visible.Add(icons);
        desktop.SetHidden(true, false); icons = 4; desktop.Restore();
        Check(!visible.Contains(icons), "Do not reveal a replacement Explorer icon list.");
        icons = IntPtr.Zero;
        int previousHidden = hidden.Count;
        Check(!desktop.SetHidden(true, true) && !desktop.IconsHidden && hidden.Count == previousHidden,
            "Missing icon list must not fall back to hiding the desktop, wallpaper or taskbar.");
        var windows = new List<(nint Parent, nint Handle, string Class)>
        {
            (10, 11, "SHELLDLL_DefView"), (11, 12, "WallpaperWindow"), (11, 13, "SysListView32"),
            (20, 21, "SHELLDLL_DefView"), (21, 22, "SysListView32") // unrelated folder
        };
        nint FindChild(nint parent, nint after, string className)
        {
            var children = windows.Where(w => w.Parent == parent).ToList();
            int index = after == 0 ? 0 : children.FindIndex(w => w.Handle == after) + 1;
            return children.Skip(index).FirstOrDefault(w => w.Class == className).Handle;
        }
        Check(DesktopVisibilityManager.FindIconListInHost(10, FindChild) == 13,
            "Resolve icon list rather than its desktop view, wallpaper sibling or unrelated folder.");
        windows.RemoveAll(w => w.Handle == 13);
        Check(DesktopVisibilityManager.FindIconListInHost(10, FindChild) == 0,
            "A desktop view without an icon list is never returned as a fallback.");
        windows.AddRange([(10, 14, "WorkerW"), (14, 15, "SHELLDLL_DefView"), (15, 16, "SysListView32")]);
        Check(DesktopVisibilityManager.FindIconListInHost(10, FindChild) == 16,
            "Resolve icons under a WorkerW nested within the desktop host.");
        windows.Insert(0, (0, 99, "SHELLDLL_DefView"));
        Check(DesktopVisibilityManager.FindIconListInHost(0, FindChild) == 0,
            "A missing shell host cannot accidentally start a global window search.");
        if (args.Contains("--check-desktop"))
        {
            // Read-only integration check against the actual Explorer hierarchy.
            // Do not toggle visibility on the user's live desktop.
            static string ClassName(nint handle)
            {
                var name = new System.Text.StringBuilder(128);
                NativeMethods.GetClassName(handle, name, name.Capacity);
                return name.ToString();
            }
            nint actualIcons = DesktopVisibilityManager.FindDesktopIconList();
            bool hasShell = NativeMethods.FindWindow("Progman", null) != IntPtr.Zero ||
                NativeMethods.FindWindow("WorkerW", null) != IntPtr.Zero;
            if (!hasShell) Console.WriteLine("SKIP: the test process cannot access an Explorer desktop; live desktop visibility was not changed.");
            else
            {
                Check(actualIcons != IntPtr.Zero && ClassName(actualIcons) == "SysListView32",
                    "Live desktop discovery resolves only the icon list control.");
                nint actualView = NativeMethods.GetParent(actualIcons);
                Check(ClassName(actualView) == "SHELLDLL_DefView", "Icon control belongs to the Explorer desktop view.");
                Check(ClassName(NativeMethods.GetParent(actualView)) is "Progman" or "WorkerW",
                    "Discovery does not select a File Explorer folder or a wallpaper window.");
                Console.WriteLine("Live desktop: shell host -> SHELLDLL_DefView -> SysListView32 verified; no visibility changed.");
            }
        }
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
        checks += RefreshChecks.Run();
        checks += LayoutChecks.Run();
        Console.WriteLine($"PASS: {checks} Windows startup, branding, layout, input/refresh, native library and screenshot privacy checks.");
    }
}
