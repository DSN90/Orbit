using System.Runtime.InteropServices;

namespace DeskHider;

public sealed class DesktopVisibilityManager
{
    private bool _iconsHidden;
    private bool _taskbarHiddenByApp;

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
            if (value is "Progman" or "WorkerW" or "SHELLDLL_DefView" or "SysListView32")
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
    {
        IntPtr desktopView = FindDesktopView();
        if (desktopView == IntPtr.Zero) return false;

        _iconsHidden = !_iconsHidden;
        NativeMethods.ShowWindow(desktopView, _iconsHidden ? NativeMethods.SW_HIDE : NativeMethods.SW_SHOW);

        if (hideTaskbar)
        {
            SetTaskbarsVisible(!_iconsHidden);
            _taskbarHiddenByApp = _iconsHidden;
        }
        else if (_taskbarHiddenByApp)
        {
            SetTaskbarsVisible(true);
            _taskbarHiddenByApp = false;
        }

        return true;
    }

    public bool SetHidden(bool hidden, bool hideTaskbar)
    {
        if (_iconsHidden == hidden)
        {
            SyncTaskbarPreference(hideTaskbar);
            return true;
        }
        return Toggle(hideTaskbar);
    }

    public void Restore()
    {
        IntPtr desktopView = FindDesktopView();
        if (desktopView != IntPtr.Zero) NativeMethods.ShowWindow(desktopView, NativeMethods.SW_SHOW);
        if (_taskbarHiddenByApp) SetTaskbarsVisible(true);
        _iconsHidden = false;
        _taskbarHiddenByApp = false;
    }

    public void SyncTaskbarPreference(bool hideTaskbar)
    {
        if (!_iconsHidden) return;
        SetTaskbarsVisible(!hideTaskbar);
        _taskbarHiddenByApp = hideTaskbar;
    }

    private static IntPtr FindDesktopView()
    {
        IntPtr progman = NativeMethods.FindWindow("Progman", null);
        IntPtr view = NativeMethods.FindWindowEx(progman, IntPtr.Zero, "SHELLDLL_DefView", null);
        if (view != IntPtr.Zero) return view;

        IntPtr found = IntPtr.Zero;
        NativeMethods.EnumWindows((window, _) =>
        {
            IntPtr candidate = NativeMethods.FindWindowEx(window, IntPtr.Zero, "SHELLDLL_DefView", null);
            if (candidate == IntPtr.Zero) return true;
            found = candidate;
            return false;
        }, IntPtr.Zero);
        return found;
    }

    private static void SetTaskbarsVisible(bool visible)
    {
        int command = visible ? NativeMethods.SW_SHOW : NativeMethods.SW_HIDE;
        IntPtr primary = NativeMethods.FindWindow("Shell_TrayWnd", null);
        if (primary != IntPtr.Zero) NativeMethods.ShowWindow(primary, command);

        IntPtr next = IntPtr.Zero;
        while ((next = NativeMethods.FindWindowEx(IntPtr.Zero, next, "Shell_SecondaryTrayWnd", null)) != IntPtr.Zero)
        {
            NativeMethods.ShowWindow(next, command);
        }
    }
}
