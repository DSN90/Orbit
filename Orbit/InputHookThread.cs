namespace Orbit;

// Low-level hooks are delivered to the installing thread. Never share their
// message pump with painting, log rendering, clipboard work or modal dialogs.
internal sealed class InputHookThread : IDisposable
{
    private readonly Thread _thread;
    private readonly Action _install, _uninstall;
    private readonly TaskCompletionSource<bool> _ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private volatile Control? _dispatcher;
    private int _stopping;

    internal Task<bool> Ready => _ready.Task;

    internal InputHookThread(Action install, Action uninstall)
    {
        _install = install;
        _uninstall = uninstall;
        _thread = new Thread(Run) { IsBackground = true, Name = "Orbit input hooks" };
        _thread.SetApartmentState(ApartmentState.STA);
        _thread.Start();
    }

    private void Run()
    {
        try
        {
            using var dispatcher = new Control();
            using var context = new ApplicationContext();
            _ = dispatcher.Handle;
            _dispatcher = dispatcher;
            if (Volatile.Read(ref _stopping) != 0) return;
            _install();
            _ready.TrySetResult(true);
            if (Volatile.Read(ref _stopping) == 0) Application.Run(context);
        }
        catch (Exception error) { AppLogger.Error("Input listener failed", error); }
        finally
        {
            _dispatcher = null;
            _uninstall();
            _ready.TrySetResult(false);
        }
    }

    internal bool Post(Action action)
    {
        Control? dispatcher = _dispatcher;
        if (dispatcher == null || Volatile.Read(ref _stopping) != 0) return false;
        try
        {
            dispatcher.BeginInvoke((MethodInvoker)(() =>
            {
                if (Volatile.Read(ref _stopping) == 0) action();
            }));
            return true;
        }
        catch (InvalidOperationException) { return false; }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _stopping, 1) != 0) return;
        try { _dispatcher?.BeginInvoke((MethodInvoker)(() => Application.ExitThread())); }
        catch (InvalidOperationException) { }
        // Hooks never synchronously invoke the UI, so shutdown cannot deadlock it.
        if (Thread.CurrentThread != _thread) _thread.Join(1000);
    }
}
