using System.Diagnostics;
using System.Text;

namespace DeskHider;

/// <summary>
/// 窗口管理器
/// </summary>
public class WindowManager
{
    private System.Threading.Timer? _minimizeTimer;
    private readonly HashSet<string> _processNamesToMinimize = new();
    private readonly HashSet<IntPtr> _topMostWindows = new();

    /// <summary>
    /// 启动自动最小化
    /// </summary>
    public void StartAutoMinimize(int delaySeconds, string processNames)
    {
        StopAutoMinimize();

        _processNamesToMinimize.Clear();
        if (!string.IsNullOrWhiteSpace(processNames))
        {
            var names = processNames.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var name in names)
            {
                _processNamesToMinimize.Add(name.Trim().ToLowerInvariant());
            }
        }

        if (_processNamesToMinimize.Count > 0)
        {
            _minimizeTimer = new System.Threading.Timer(MinimizeWindows, null,
                TimeSpan.FromSeconds(delaySeconds),
                Timeout.InfiniteTimeSpan);
        }
    }

    /// <summary>
    /// 停止自动最小化
    /// </summary>
    public void StopAutoMinimize()
    {
        _minimizeTimer?.Dispose();
        _minimizeTimer = null;
    }

    /// <summary>
    /// 最小化指定进程的窗口
    /// </summary>
    private void MinimizeWindows(object? state)
    {
        try
        {
            var processes = Process.GetProcesses();
            foreach (var process in processes)
            {
                try
                {
                    if (_processNamesToMinimize.Contains(process.ProcessName.ToLowerInvariant()))
                    {
                        if (process.MainWindowHandle != IntPtr.Zero)
                        {
                            NativeMethods.ShowWindow(process.MainWindowHandle, NativeMethods.SW_MINIMIZE);
                        }
                    }
                }
                catch
                {
                    // 忽略单个进程的错误
                }
            }
        }
        catch
        {
            // 忽略错误
        }
    }

    /// <summary>
    /// 切换窗口置顶状态
    /// </summary>
    public void ToggleWindowTopMost(IntPtr hWnd)
    {
        hWnd = GetRootWindow(hWnd);
        if (hWnd == IntPtr.Zero) return;

        try
        {
            bool isTopMost = IsActuallyTopMost(hWnd);

            IntPtr flag = isTopMost ?
                new IntPtr(NativeMethods.HWND_NOTOPMOST) :
                new IntPtr(NativeMethods.HWND_TOPMOST);

            if (!NativeMethods.SetWindowPos(hWnd, flag, 0, 0, 0, 0,
                NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE))
            {
                return;
            }

            if (isTopMost)
                _topMostWindows.Remove(hWnd);
            else
                _topMostWindows.Add(hWnd);
        }
        catch
        {
            // 忽略错误
        }
    }

    /// <summary>
    /// 检查窗口是否已置顶
    /// </summary>
    public bool IsWindowTopMost(IntPtr hWnd)
    {
        hWnd = GetRootWindow(hWnd);
        return hWnd != IntPtr.Zero && IsActuallyTopMost(hWnd);
    }

    private static bool IsActuallyTopMost(IntPtr hWnd)
    {
        long style = NativeMethods.GetWindowLongPtr(hWnd, NativeMethods.GWL_EXSTYLE).ToInt64();
        return (style & NativeMethods.WS_EX_TOPMOST) != 0;
    }

    public static IntPtr GetRootWindow(IntPtr hWnd)
    {
        if (hWnd == IntPtr.Zero || !NativeMethods.IsWindow(hWnd)) return IntPtr.Zero;
        return NativeMethods.GetAncestor(hWnd, NativeMethods.GA_ROOT);
    }

    /// <summary>
    /// 获取鼠标下的窗口句柄
    /// </summary>
    public static IntPtr GetWindowUnderCursor()
    {
        if (NativeMethods.GetCursorPos(out NativeMethods.POINT point))
        {
            return NativeMethods.WindowFromPoint(point);
        }
        return IntPtr.Zero;
    }

    /// <summary>
    /// 检查窗口是否是桌面
    /// </summary>
    public static bool IsDesktopWindow(IntPtr hWnd)
    {
        if (hWnd == IntPtr.Zero) return false;

        try
        {
            StringBuilder className = new StringBuilder(256);
            NativeMethods.GetClassName(hWnd, className, className.Capacity);
            string cls = className.ToString();

            // 桌面或工作区
            return cls == "Progman" || cls == "WorkerW" || cls == "Shell_TrayWnd";
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// 检查鼠标是否在窗口顶部区域
    /// </summary>
    public static bool IsMouseOnWindowTopArea(IntPtr hWnd, int topAreaHeight = 40)
    {
        if (hWnd == IntPtr.Zero) return false;

        try
        {
            if (NativeMethods.GetWindowRect(hWnd, out NativeMethods.RECT rect) &&
                NativeMethods.GetCursorPos(out NativeMethods.POINT point))
            {
                // 检查鼠标是否在窗口顶部区域
                return point.Y >= rect.Top && point.Y <= rect.Top + topAreaHeight &&
                       point.X >= rect.Left && point.X <= rect.Right;
            }
        }
        catch
        {
            // 忽略错误
        }

        return false;
    }

    public static IReadOnlyList<WindowInfo> GetVisibleWindows()
    {
        var windows = new List<WindowInfo>();
        NativeMethods.EnumWindows((handle, _) =>
        {
            if (!NativeMethods.IsWindowVisible(handle)) return true;
            var title = new StringBuilder(512);
            NativeMethods.GetWindowText(handle, title, title.Capacity);
            if (string.IsNullOrWhiteSpace(title.ToString())) return true;
            NativeMethods.GetWindowThreadProcessId(handle, out uint processId);
            string processName = "";
            try { processName = Process.GetProcessById((int)processId).ProcessName; } catch { }
            windows.Add(new WindowInfo(handle, title.ToString(), processName));
            return true;
        }, IntPtr.Zero);
        return windows.OrderBy(window => window.ProcessName).ThenBy(window => window.Title).ToList();
    }

    public static void CenterWindow(IntPtr handle)
    {
        if (!NativeMethods.GetWindowRect(handle, out NativeMethods.RECT rect)) return;
        Screen screen = Screen.FromHandle(handle);
        int width = rect.Right - rect.Left;
        int height = rect.Bottom - rect.Top;
        int x = screen.WorkingArea.Left + (screen.WorkingArea.Width - width) / 2;
        int y = screen.WorkingArea.Top + (screen.WorkingArea.Height - height) / 2;
        NativeMethods.SetWindowPos(handle, IntPtr.Zero, x, y, 0, 0, NativeMethods.SWP_NOSIZE);
    }

    public static void MoveToNextMonitor(IntPtr handle)
    {
        Screen[] screens = Screen.AllScreens;
        if (screens.Length < 2 || !NativeMethods.GetWindowRect(handle, out NativeMethods.RECT rect)) return;
        Screen current = Screen.FromHandle(handle);
        int index = Array.IndexOf(screens, current);
        Screen next = screens[(index + 1) % screens.Length];
        int width = rect.Right - rect.Left;
        int height = rect.Bottom - rect.Top;
        double relativeX = (rect.Left - current.WorkingArea.Left) / (double)Math.Max(1, current.WorkingArea.Width);
        double relativeY = (rect.Top - current.WorkingArea.Top) / (double)Math.Max(1, current.WorkingArea.Height);
        int x = next.WorkingArea.Left + (int)(relativeX * next.WorkingArea.Width);
        int y = next.WorkingArea.Top + (int)(relativeY * next.WorkingArea.Height);
        NativeMethods.SetWindowPos(handle, IntPtr.Zero, x, y, Math.Min(width, next.WorkingArea.Width), Math.Min(height, next.WorkingArea.Height), 0);
    }

    public static void SetOpacity(IntPtr handle, byte alpha)
    {
        long style = NativeMethods.GetWindowLongPtr(handle, NativeMethods.GWL_EXSTYLE).ToInt64();
        NativeMethods.SetWindowLongPtr(handle, NativeMethods.GWL_EXSTYLE, new IntPtr(style | NativeMethods.WS_EX_LAYERED));
        NativeMethods.SetLayeredWindowAttributes(handle, 0, alpha, NativeMethods.LWA_ALPHA);
    }

    public static void SetMousePassthrough(IntPtr handle, bool enabled)
    {
        long style = NativeMethods.GetWindowLongPtr(handle, NativeMethods.GWL_EXSTYLE).ToInt64();
        style = enabled ? style | NativeMethods.WS_EX_TRANSPARENT : style & ~NativeMethods.WS_EX_TRANSPARENT;
        NativeMethods.SetWindowLongPtr(handle, NativeMethods.GWL_EXSTYLE, new IntPtr(style));
    }

    public static void ClearAllTopmost()
    {
        foreach (WindowInfo window in GetVisibleWindows())
        {
            if (IsActuallyTopMost(window.Handle))
                NativeMethods.SetWindowPos(window.Handle, new IntPtr(NativeMethods.HWND_NOTOPMOST), 0, 0, 0, 0,
                    NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE);
        }
    }

    public static void HideWindow(IntPtr handle) => NativeMethods.ShowWindow(handle, NativeMethods.SW_HIDE);
    public static void ShowWindow(IntPtr handle) => NativeMethods.ShowWindow(handle, NativeMethods.SW_SHOW);
}

public sealed record WindowInfo(IntPtr Handle, string Title, string ProcessName);
