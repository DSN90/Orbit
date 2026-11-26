using System.Runtime.InteropServices;

namespace Orbit;

public sealed class DesktopVisibilityManager
{
    private bool _iconsHidden;
    private IntPtr _hiddenIconList;
    private readonly HashSet<IntPtr> _hiddenBars = new();

    private readonly Func<IntPtr> _findIconList;
    private readonly Func<IEnumerable<IntPtr>> _taskbars;
    private readonly Func<bool> _autoHide;
    private readonly Func<IntPtr, bool> _visible;
    private readonly Action<IntPtr, bool> _show;
    public DesktopVisibilityManager() : this(FindDesktopIconList, Taskbars, IsTaskbarAutoHideEnabled,
        NativeMethods.IsWindowVisible, (h, show) => NativeMethods.ShowWindow(h, show ? 8 : NativeMethods.SW_HIDE)) { }
    internal DesktopVisibilityManager(Func<IntPtr> findIconList, Func<IEnumerable<IntPtr>> taskbars,
        Func<bool> autoHide, Func<IntPtr, bool> visible, Action<IntPtr, bool> show)
    { _findIconList = findIconList; _taskbars = taskbars; _autoHide = autoHide; _visible = visible; _show = show; }

    public bool IconsHidden => _iconsHidden;

    public static bool IsTaskbarAutoHideEnabled()
    {
        var data = new NativeMethods.APPBARDATA
        {
            cbSize = (uint)Marshal.SizeOf<NativeMethods.APPBARDATA>()
        };
        uint state = NativeMethods.SHAppBarMessage(NativeMethods.ABM_GETSTATE, ref data).ToUInt32();
        return (state & NativeMethods.ABS_AUTOHIDE) != 0;
    }

    internal bool IsDesktopPoint(NativeMethods.POINT point)
    {
        IntPtr window = NativeMethods.WindowFromPoint(point);
        while (window != IntPtr.Zero)
        {
            var className = new System.Text.StringBuilder(128);
            NativeMethods.GetClassName(window, className, className.Capacity);
            string value = className.ToString();
            if (value is "Progman" or "WorkerW")
            {
                return true;
            }

            IntPtr parent = NativeMethods.GetParent(window);
            if (parent == window) break;
            window = parent;
        }

        return false;
    }

    public bool Toggle(bool hideTaskbar)
        => SetHidden(!_iconsHidden, hideTaskbar);

    public bool SetHidden(bool hidden, bool hideTaskbar)
    {
        if (!hidden) { Restore(); return true; }
        IntPtr icons = _findIconList();
        if (icons == IntPtr.Zero) return false;
        if (!_iconsHidden && _visible(icons))
        { _show(icons, false); _hiddenIconList = icons; }
        _iconsHidden = true;
        SyncTaskbarPreference(hideTaskbar);
        return true;
    }

    public void Restore()
    {
        if (_hiddenIconList != IntPtr.Zero && _findIconList() == _hiddenIconList) _show(_hiddenIconList, true);
        _hiddenIconList = IntPtr.Zero;
        RestoreTaskbars();
        _iconsHidden = false;
    }

    public void SyncTaskbarPreference(bool hideTaskbar)
    {
        if (!_iconsHidden) return;
        if (!hideTaskbar || _autoHide()) { RestoreTaskbars(); return; }
        foreach (var bar in _taskbars())
            if (_visible(bar)) { _show(bar, false); _hiddenBars.Add(bar); }
    }

    private void RestoreTaskbars()
    {
        if (_hiddenBars.Count == 0) return;
        foreach (var bar in _taskbars()) if (_hiddenBars.Contains(bar)) _show(bar, true);
        _hiddenBars.Clear();
    }

    internal static IntPtr FindDesktopIconList()
    {
        IntPtr progman = NativeMethods.FindWindow("Progman", null);
        IntPtr icons = FindIconListInHost(progman, FindChild);
        if (icons != IntPtr.Zero) return icons;

        IntPtr found = IntPtr.Zero;
        NativeMethods.EnumWindows((window, _) =>
        {
            var ownerClass = new System.Text.StringBuilder(32);
            NativeMethods.GetClassName(window, ownerClass, ownerClass.Capacity);
            if (ownerClass.ToString() != "WorkerW") return true;
            IntPtr candidate = FindIconListInHost(window, FindChild);
            if (candidate == IntPtr.Zero) return true;
            found = candidate;
            return false;
        }, IntPtr.Zero);
        return found;
    }

    private static IntPtr FindChild(IntPtr parent, IntPtr after, string className)
        => NativeMethods.FindWindowEx(parent, after, className, null);

    internal static IntPtr FindIconListInHost(IntPtr host,
        Func<IntPtr, IntPtr, string, IntPtr> findChild, int depth = 0)
    {
        if (host == IntPtr.Zero || depth > 4) return IntPtr.Zero;
        IntPtr view = findChild(host, IntPtr.Zero, "SHELLDLL_DefView");
        if (view != IntPtr.Zero)
        {
            // Hide only icons. Hiding DefView or its host also affects embedded dynamic
            // wallpapers. Never fall back to a parent when the icon control is absent.
            IntPtr icons = findChild(view, IntPtr.Zero, "SysListView32");
            if (icons != IntPtr.Zero) return icons;
        }

        // Explorer can place WorkerW beneath Progman instead of at the top level.
        IntPtr worker = IntPtr.Zero;
        while ((worker = findChild(host, worker, "WorkerW")) != IntPtr.Zero)
        {
            IntPtr icons = FindIconListInHost(worker, findChild, depth + 1);
            if (icons != IntPtr.Zero) return icons;
        }
        return IntPtr.Zero;
    }

    private static IEnumerable<IntPtr> Taskbars()
    {
        IntPtr primary = NativeMethods.FindWindow("Shell_TrayWnd", null);
        if (primary != IntPtr.Zero) yield return primary;
        IntPtr next = IntPtr.Zero;
        while ((next = NativeMethods.FindWindowEx(IntPtr.Zero, next, "Shell_SecondaryTrayWnd", null)) != IntPtr.Zero) yield return next;
    }
}
