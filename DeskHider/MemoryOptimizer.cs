namespace DeskHider;

/// <summary>
/// 内存优化器
/// </summary>
public class MemoryOptimizer
{
    private System.Threading.Timer? _timer;
    private readonly int _intervalSeconds;

    public MemoryOptimizer(int intervalSeconds)
    {
        _intervalSeconds = intervalSeconds;
    }

    /// <summary>
    /// 启动内存优化
    /// </summary>
    public void Start()
    {
        Stop();
        _timer = new System.Threading.Timer(OptimizeMemory, null,
            TimeSpan.FromSeconds(_intervalSeconds),
            TimeSpan.FromSeconds(_intervalSeconds));
    }

    /// <summary>
    /// 停止内存优化
    /// </summary>
    public void Stop()
    {
        _timer?.Dispose();
        _timer = null;
    }

    /// <summary>
    /// 执行内存优化
    /// </summary>
    private void OptimizeMemory(object? state)
    {
        try
        {
            // 清理当前进程的工作集
            IntPtr currentProcess = NativeMethods.GetCurrentProcess();
            NativeMethods.EmptyWorkingSet(currentProcess);

            // 仅修剪工作集。周期性强制 GC 会造成可感知停顿，反而影响常驻工具体验。
        }
        catch
        {
            // 忽略错误
        }
    }

    /// <summary>
    /// 立即执行一次内存优化
    /// </summary>
    public void OptimizeNow()
    {
        OptimizeMemory(null);
    }
}
