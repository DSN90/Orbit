using System.Runtime.InteropServices;

namespace Orbit;

public sealed class DesktopVisibilityManager
{
    private bool _iconsHidden;
    private IntPtr _hiddenView;
    private readonly HashSet<IntPtr> _hiddenBars = new();

    private readonly Func<IntPtr> _findView;
    private readonly Func<IEnumerable<IntPtr>> _taskbars;
    private readonly Func<bool> _autoHide;
    private readonly Func<IntPtr, bool> _visible;
    private readonly Action<IntPtr, bool> _show;
    public DesktopVisibilityManager() : this(FindDesktopView, Taskbars, IsTaskbarAutoHideEnabled,
        NativeMethods.IsWindowVisible, (h, show) => NativeMethods.ShowWindow(h, show ? 8 : NativeMethods.SW_HIDE)) { }
    internal DesktopVisibilityManager(Func<IntPtr> findView, Func<IEnumerable<IntPtr>> taskbars,
        Func<bool> autoHide, Func<IntPtr, bool> visible, Action<IntPtr, bool> show)
    { _findView = findView; _taskbars = taskbars; _autoHide = autoHide; _visible = visible; _show = show; }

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
        IntPtr view = _findView();
        if (view == IntPtr.Zero) return false;
        if (!_iconsHidden && _visible(view))
        { _show(view, false); _hiddenView = view; }
        _iconsHidden = true;
        SyncTaskbarPreference(hideTaskbar);
        return true;
    }

    public void Restore()
    {
        if (_hiddenView != IntPtr.Zero && _findView() == _hiddenView) _show(_hiddenView, true);
        _hiddenView = IntPtr.Zero;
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

    private static IntPtr FindDesktopView()
    {
        IntPtr progman = NativeMethods.FindWindow("Progman", null);
        IntPtr view = NativeMethods.FindWindowEx(progman, IntPtr.Zero, "SHELLDLL_DefView", null);
        if (view != IntPtr.Zero) return view;

        IntPtr found = IntPtr.Zero;
        NativeMethods.EnumWindows((window, _) =>
        {
            var ownerClass = new System.Text.StringBuilder(32);
            NativeMethods.GetClassName(window, ownerClass, ownerClass.Capacity);
            if (ownerClass.ToString() != "WorkerW") return true;
            IntPtr candidate = NativeMethods.FindWindowEx(window, IntPtr.Zero, "SHELLDLL_DefView", null);
            if (candidate == IntPtr.Zero) return true;
            found = candidate;
            return false;
        }, IntPtr.Zero);
        return found;
    }

    private static IEnumerable<IntPtr> Taskbars()
    {
        IntPtr primary = NativeMethods.FindWindow("Shell_TrayWnd", null);
        if (primary != IntPtr.Zero) yield return primary;
        IntPtr next = IntPtr.Zero;
        while ((next = NativeMethods.FindWindowEx(IntPtr.Zero, next, "Shell_SecondaryTrayWnd", null)) != IntPtr.Zero) yield return next;
    }
}
