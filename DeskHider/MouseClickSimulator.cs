namespace DeskHider;

/// <summary>
/// 鼠标连点模拟器
/// </summary>
public class MouseClickSimulator
{
    private System.Threading.Timer? _timer;
    private readonly int _intervalMs;
    private bool _isRunning;

    public bool IsRunning => _isRunning;

    public MouseClickSimulator(int intervalMs)
    {
        _intervalMs = intervalMs;
    }

    /// <summary>
    /// 启动连点
    /// </summary>
    public void Start()
    {
        if (_isRunning) return;

        _isRunning = true;
        _timer = new System.Threading.Timer(SimulateClick, null, 0, _intervalMs);
    }

    /// <summary>
    /// 停止连点
    /// </summary>
    public void Stop()
    {
        if (!_isRunning) return;

        _isRunning = false;
        _timer?.Dispose();
        _timer = null;
    }

    /// <summary>
    /// 切换连点状态
    /// </summary>
    public void Toggle()
    {
        if (_isRunning)
            Stop();
        else
            Start();
    }

    /// <summary>
    /// 模拟鼠标点击
    /// </summary>
    private void SimulateClick(object? state)
    {
        try
        {
            // 获取当前鼠标位置
            if (NativeMethods.GetCursorPos(out NativeMethods.POINT point))
            {
                // 模拟左键按下和释放
                NativeMethods.mouse_event(0x0002, 0, 0, 0, UIntPtr.Zero); // MOUSEEVENTF_LEFTDOWN
                NativeMethods.mouse_event(0x0004, 0, 0, 0, UIntPtr.Zero); // MOUSEEVENTF_LEFTUP
            }
        }
        catch
        {
            // 忽略错误
        }
    }
}
