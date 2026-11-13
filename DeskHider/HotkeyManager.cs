namespace DeskHider;

/// <summary>
/// 全局热键管理器
/// </summary>
public class HotkeyManager : IDisposable
{
    private readonly Dictionary<int, Action> _hotkeys = new();
    private readonly Form _form;
    private int _nextHotkeyId = 1;
    private bool _disposed;

    public HotkeyManager(Form form)
    {
        _form = form;
    }

    /// <summary>
    /// 注册热键
    /// </summary>
    public int RegisterHotkey(uint modifiers, uint key, Action callback)
    {
        int id = _nextHotkeyId++;

        if (NativeMethods.RegisterHotKey(_form.Handle, id, modifiers, key))
        {
            _hotkeys[id] = callback;
            return id;
        }

        return -1;
    }

    /// <summary>
    /// 注销热键
    /// </summary>
    public void UnregisterHotkey(int id)
    {
        if (_hotkeys.ContainsKey(id))
        {
            NativeMethods.UnregisterHotKey(_form.Handle, id);
            _hotkeys.Remove(id);
        }
    }

    /// <summary>
    /// 处理热键消息
    /// </summary>
    public void ProcessHotkey(int id)
    {
        if (_hotkeys.TryGetValue(id, out var callback))
        {
            callback?.Invoke();
        }
    }

    /// <summary>
    /// 注销所有热键
    /// </summary>
    public void UnregisterAll()
    {
        foreach (var id in _hotkeys.Keys.ToList())
        {
            NativeMethods.UnregisterHotKey(_form.Handle, id);
        }
        _hotkeys.Clear();
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            UnregisterAll();
            _disposed = true;
        }
    }
}
